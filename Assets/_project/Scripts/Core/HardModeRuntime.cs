using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    /// <summary>Pure hard-mode phase, countdown, blind and undo-lock state.</summary>
    public sealed class HardModeRuntime
    {
        private RuntimeHardModeConfig config;
        private int gridSize;
        private float previewRemaining;
        private float blindCountdown;
        private float rotationCountdown;
        private float rotationAnimationRemaining;
        private HardGamePhase phaseBeforePause;
        private HardGamePhase phaseBeforeSpecial;
        private Random random;
        private readonly HashSet<int> blindValues = new HashSet<int>();
        private readonly Dictionary<int, float> temporaryRevealRemaining =
            new Dictionary<int, float>();
        private readonly List<int> revealKeys = new List<int>();
        private int lastNormalMovedTileValue;

        public HardGamePhase Phase { get; private set; } = HardGamePhase.Inactive;
        public HardStartPerk SelectedStartPerk { get; private set; } = HardStartPerk.None;
        public HardRuleModifier SelectedRules { get; private set; } = HardRuleModifier.None;
        public float InitialTimeLimit { get; private set; }
        public float RemainingTime { get; private set; }
        public float ActiveElapsedTime => Math.Max(0f, InitialTimeLimit - RemainingTime);
        public float BlindCountdown => blindCountdown;
        public float RotationCountdown => rotationCountdown;
        public int BlindRevision { get; private set; }
        public int PresentationRevision { get; private set; }
        public int VisualQuarterTurns { get; private set; }
        public bool NextRotationReturnsToOrigin => VisualQuarterTurns != 0;
        public int JumpUses { get; private set; }
        public int ExchangeUses { get; private set; }
        public int RewardTileValue { get; private set; }
        public bool RewardGranted { get; private set; }
        public bool NumberExchangeUsed { get; private set; }
        public bool JumpUsed { get; private set; }
        public bool HasSelectedStartPerk { get; private set; }
        public bool IsFullBoardRevealActive => Phase == HardGamePhase.Memorizing;
        public bool IsPlaying => Phase == HardGamePhase.Playing
                                 || Phase == HardGamePhase.RotationWarning;
        public bool BlindEnabled => HasRule(HardRuleModifier.Blind);
        public bool FogEnabled => HasRule(HardRuleModifier.Fog);
        public int VisibleRadius => config.VisibleRadius;
        public bool ImmediateUndoBlocked => HasRule(HardRuleModifier.ImmediateUndoLock);
        public bool RotationEnabled => HasRule(HardRuleModifier.Rotation);
        public int ImmediateUndoBlockedTileValue => lastNormalMovedTileValue;

        public void Initialize(
            RuntimeHardModeConfig runtimeConfig,
            int requestedGridSize,
            int randomSeed = 0,
            HardRuleModifier selectedRules = HardRuleModifier.None)
        {
            if (!StageConfig.IsSupportedGridSize(requestedGridSize))
            {
                throw new ArgumentOutOfRangeException(nameof(requestedGridSize));
            }

            config = runtimeConfig;
            gridSize = requestedGridSize;
            SelectedRules = config.FilterAvailableRules(selectedRules);
            previewRemaining = 0f;
            blindCountdown = config.BlindChangeInterval;
            rotationCountdown = config.RotationInterval;
            rotationAnimationRemaining = 0f;
            phaseBeforePause = HardGamePhase.Inactive;
            phaseBeforeSpecial = HardGamePhase.Inactive;
            random = new Random(randomSeed);
            blindValues.Clear();
            temporaryRevealRemaining.Clear();
            lastNormalMovedTileValue = 0;
            SelectedStartPerk = HardStartPerk.None;
            HasSelectedStartPerk = false;
            InitialTimeLimit = 0f;
            RemainingTime = 0f;
            JumpUses = 0;
            ExchangeUses = 0;
            RewardTileValue = 0;
            RewardGranted = false;
            NumberExchangeUsed = false;
            JumpUsed = false;
            VisualQuarterTurns = 0;
            BlindRevision = 0;
            PresentationRevision = 0;
            Phase = HardGamePhase.SelectingStartPerk;
        }

        public bool SelectStartPerk(HardStartPerk perk)
        {
            if (Phase != HardGamePhase.SelectingStartPerk
                || !Enum.IsDefined(typeof(HardStartPerk), perk))
            {
                return false;
            }

            SelectedStartPerk = perk;
            HasSelectedStartPerk = true;
            InitialTimeLimit = config.CalculateTimeLimit(gridSize, perk, SelectedRules);
            RemainingTime = InitialTimeLimit;
            JumpUses = perk == HardStartPerk.JumpCharge ? config.StartJumpUses : 0;
            previewRemaining = config.FullBoardPreviewDuration;
            blindCountdown = config.BlindChangeInterval;
            rotationCountdown = config.RotationInterval;
            RotateBlindTargets();
            Phase = previewRemaining > 0f
                ? HardGamePhase.Memorizing
                : HardGamePhase.Playing;
            return true;
        }

        public void Tick(float deltaTime)
        {
            float safeDelta = Math.Max(0f, deltaTime);
            if (Phase == HardGamePhase.Memorizing)
            {
                previewRemaining = Math.Max(0f, previewRemaining - safeDelta);
                if (previewRemaining <= 0f)
                {
                    Phase = HardGamePhase.Playing;
                }
                return;
            }

            if (Phase == HardGamePhase.Rotating)
            {
                rotationAnimationRemaining = Math.Max(
                    0f, rotationAnimationRemaining - safeDelta);
                if (rotationAnimationRemaining <= 0f)
                {
                    CompleteVisualRotation();
                }
                return;
            }

            if (!IsPlaying)
            {
                return;
            }

            RemainingTime = Math.Max(0f, RemainingTime - safeDelta);
            TickBlindState(safeDelta);
            if (RemainingTime <= 0f)
            {
                Phase = HardGamePhase.Failed;
                return;
            }

            if (!RotationEnabled)
            {
                return;
            }

            rotationCountdown = Math.Max(0f, rotationCountdown - safeDelta);
            if (rotationCountdown <= 0f)
            {
                Phase = HardGamePhase.Rotating;
                rotationAnimationRemaining = config.RotationAnimationDuration;
                if (rotationAnimationRemaining <= 0f)
                {
                    CompleteVisualRotation();
                }
            }
            else if (rotationCountdown <= config.RotationWarningDuration)
            {
                Phase = HardGamePhase.RotationWarning;
            }
        }

        public bool IsBlindValue(int tileValue)
        {
            return tileValue != 0 && blindValues.Contains(tileValue);
        }

        public bool IsBlindValueTemporarilyRevealed(int tileValue)
        {
            return temporaryRevealRemaining.TryGetValue(tileValue, out float remaining)
                   && remaining > 0f;
        }

        public bool CanMakeNormalMove(int tileValue)
        {
            return tileValue != 0
                   && (!ImmediateUndoBlocked
                       || tileValue != lastNormalMovedTileValue);
        }

        public void NotifyNormalMove(int tileValue)
        {
            NotifyNormalMove(tileValue, -1);
        }

        public bool NotifyNormalMove(int tileValue, int destinationLogicalIndex)
        {
            if (tileValue <= 0)
            {
                return false;
            }

            lastNormalMovedTileValue = tileValue;
            PresentationRevision++;
            if (blindValues.Contains(tileValue)
                && config.MovedBlindTileRevealDuration > 0f)
            {
                temporaryRevealRemaining[tileValue] =
                    config.MovedBlindTileRevealDuration;
            }

            if (!RewardGranted
                && tileValue == RewardTileValue
                && destinationLogicalIndex == tileValue - 1)
            {
                RewardGranted = true;
                ExchangeUses++;
                // A claimed reward becomes an ordinary tile immediately.
                // Do not leave the just-completed tile in the red undo-lock state.
                lastNormalMovedTileValue = 0;
                PresentationRevision++;
                return true;
            }
            return false;
        }

        public void ClearImmediateUndoLock()
        {
            if (lastNormalMovedTileValue != 0)
            {
                PresentationRevision++;
            }
            lastNormalMovedTileValue = 0;
        }

        public void ConfigureRewardTile(IReadOnlyList<int> board)
        {
            RewardTileValue = 0;
            RewardGranted = false;
            if (board == null) return;

            var candidates = new List<int>();
            for (int index = 0; index < board.Count; index++)
            {
                int value = board[index];
                if (value > 0 && index != value - 1)
                {
                    candidates.Add(value);
                }
            }
            if (candidates.Count > 0)
            {
                candidates.Sort();
                RewardTileValue = candidates[random.Next(candidates.Count)];
            }
        }

        public bool BeginNumberExchange()
        {
            if (!IsPlaying || ExchangeUses <= 0) return false;
            phaseBeforeSpecial = Phase;
            Phase = HardGamePhase.SelectingExchange;
            return true;
        }

        public bool BeginJump()
        {
            if (!IsPlaying || JumpUses <= 0) return false;
            phaseBeforeSpecial = Phase;
            Phase = HardGamePhase.SelectingJump;
            return true;
        }

        public bool CompleteNumberExchange()
        {
            if (Phase != HardGamePhase.SelectingExchange || ExchangeUses <= 0)
            {
                return false;
            }
            ExchangeUses--;
            NumberExchangeUsed = true;
            ClearImmediateUndoLock();
            RestorePhaseAfterSpecial();
            return true;
        }

        public bool CompleteJump()
        {
            if (Phase != HardGamePhase.SelectingJump || JumpUses <= 0)
            {
                return false;
            }
            JumpUses--;
            JumpUsed = true;
            ClearImmediateUndoLock();
            RestorePhaseAfterSpecial();
            return true;
        }

        public bool CancelSpecialSelection()
        {
            if (Phase != HardGamePhase.SelectingExchange
                && Phase != HardGamePhase.SelectingJump)
            {
                return false;
            }
            RestorePhaseAfterSpecial();
            return true;
        }

        public void Pause()
        {
            if (Phase == HardGamePhase.Paused
                || Phase == HardGamePhase.Cleared
                || Phase == HardGamePhase.Failed
                || Phase == HardGamePhase.Inactive)
            {
                return;
            }

            phaseBeforePause = Phase;
            Phase = HardGamePhase.Paused;
        }

        public void Resume()
        {
            if (Phase != HardGamePhase.Paused)
            {
                return;
            }

            Phase = phaseBeforePause == HardGamePhase.Inactive
                ? HardGamePhase.Playing
                : phaseBeforePause;
            phaseBeforePause = HardGamePhase.Inactive;
        }

        public void MarkCleared()
        {
            if (Phase != HardGamePhase.Failed)
            {
                Phase = HardGamePhase.Cleared;
            }
        }

        private void TickBlindState(float deltaTime)
        {
            if (!BlindEnabled)
            {
                return;
            }

            revealKeys.Clear();
            revealKeys.AddRange(temporaryRevealRemaining.Keys);
            bool revealExpired = false;
            for (int index = 0; index < revealKeys.Count; index++)
            {
                int value = revealKeys[index];
                float remaining = temporaryRevealRemaining[value] - deltaTime;
                if (remaining <= 0f)
                {
                    temporaryRevealRemaining.Remove(value);
                    revealExpired = true;
                }
                else
                {
                    temporaryRevealRemaining[value] = remaining;
                }
            }
            if (revealExpired)
            {
                PresentationRevision++;
            }

            blindCountdown -= deltaTime;
            if (blindCountdown > 0f)
            {
                return;
            }

            RotateBlindTargets();
            blindCountdown += config.BlindChangeInterval;
            if (blindCountdown <= 0f)
            {
                blindCountdown = config.BlindChangeInterval;
            }
        }

        private void RotateBlindTargets()
        {
            var previousBlindValues = new HashSet<int>(blindValues);
            blindValues.Clear();
            temporaryRevealRemaining.Clear();
            if (!BlindEnabled)
            {
                return;
            }

            int nonEmptyCount = gridSize * gridSize - 1;
            int targetCount = Math.Min(config.BlindTileCount, nonEmptyCount);
            int[] values = new int[nonEmptyCount];
            for (int index = 0; index < values.Length; index++)
            {
                values[index] = index + 1;
            }

            for (int index = values.Length - 1; index > 0; index--)
            {
                int swapIndex = random.Next(index + 1);
                int value = values[index];
                values[index] = values[swapIndex];
                values[swapIndex] = value;
            }

            for (int index = 0; index < targetCount; index++)
            {
                blindValues.Add(values[index]);
            }

            if (targetCount < nonEmptyCount
                && previousBlindValues.Count == targetCount
                && blindValues.SetEquals(previousBlindValues))
            {
                blindValues.Remove(values[0]);
                blindValues.Add(values[targetCount]);
            }
            BlindRevision++;
            PresentationRevision++;
        }

        private void CompleteVisualRotation()
        {
            VisualQuarterTurns = VisualQuarterTurns == 0 ? 1 : 0;
            rotationCountdown = config.RotationInterval;
            rotationAnimationRemaining = 0f;
            Phase = HardGamePhase.Playing;
        }

        private void RestorePhaseAfterSpecial()
        {
            Phase = phaseBeforeSpecial == HardGamePhase.RotationWarning
                ? HardGamePhase.RotationWarning
                : HardGamePhase.Playing;
            phaseBeforeSpecial = HardGamePhase.Inactive;
        }

        private bool HasRule(HardRuleModifier rule)
        {
            return (SelectedRules & rule) != 0;
        }
    }
}

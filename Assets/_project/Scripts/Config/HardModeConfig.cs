using System;
using UnityEngine;

namespace TilePuzzle
{
    [Serializable]
    public sealed class HardModeConfig
    {
        [Header("Base Time")]
        [SerializeField, Min(1f)] private float baseTime3x3 = 180f;
        [SerializeField, Min(1f)] private float baseTime4x4 = 300f;
        [SerializeField, Min(1f)] private float baseTime5x5 = 600f;

        [Header("Feature Time Bonuses")]
        [SerializeField, Min(0f)] private float blindTimeBonus = 15f;
        [SerializeField, Min(0f)] private float fogTimeBonus = 20f;
        [SerializeField, Min(0f)] private float undoLockTimeBonus = 5f;
        [SerializeField, Min(0f)] private float rotationTimeBonus = 15f;

        [Header("Blind")]
        [SerializeField] private bool blindEnabled = true;
        [SerializeField, Min(1)] private int blindTileCount = 3;
        [SerializeField, Min(1f)] private float blindChangeInterval = 10f;
        [SerializeField, Min(0f)] private float movedBlindTileRevealDuration = 1f;

        [Header("Fog")]
        [SerializeField] private bool fogEnabled = true;
        [SerializeField, Min(0)] private int visibleRadius = 1;

        [Header("Undo Lock")]
        [SerializeField] private bool immediateUndoBlocked = true;

        [Header("Rotation")]
        [SerializeField] private bool rotationEnabled = true;
        [SerializeField, Min(1f)] private float rotationInterval = 30f;
        [SerializeField, Min(0f)] private float rotationWarningDuration = 2f;
        [SerializeField, Min(0f)] private float rotationAnimationDuration = 0.4f;

        [Header("Start Perks")]
        [SerializeField, Min(0f)] private float fullBoardPreviewDuration = 5f;
        [SerializeField, Min(0f)] private float startTimeBonus = 15f;
        [SerializeField, Min(0)] private int startJumpUses = 1;

        [Header("Rule Version")]
        [SerializeField, Min(1)] private int ruleSetVersion = 1;

        public RuntimeHardModeConfig CreateRuntimeSnapshot()
        {
            return new RuntimeHardModeConfig(
                baseTime3x3, baseTime4x4, baseTime5x5,
                blindTimeBonus, fogTimeBonus, undoLockTimeBonus, rotationTimeBonus,
                blindEnabled, blindTileCount, blindChangeInterval,
                movedBlindTileRevealDuration, fogEnabled, visibleRadius,
                immediateUndoBlocked, rotationEnabled, rotationInterval,
                rotationWarningDuration, rotationAnimationDuration,
                fullBoardPreviewDuration, startTimeBonus, startJumpUses, ruleSetVersion);
        }
    }

    public readonly struct RuntimeHardModeConfig
    {
        public RuntimeHardModeConfig(
            float baseTime3x3,
            float baseTime4x4,
            float baseTime5x5,
            float blindTimeBonus,
            float fogTimeBonus,
            float undoLockTimeBonus,
            float rotationTimeBonus,
            bool blindEnabled,
            int blindTileCount,
            float blindChangeInterval,
            float movedBlindTileRevealDuration,
            bool fogEnabled,
            int visibleRadius,
            bool immediateUndoBlocked,
            bool rotationEnabled,
            float rotationInterval,
            float rotationWarningDuration,
            float rotationAnimationDuration,
            float fullBoardPreviewDuration,
            float startTimeBonus,
            int startJumpUses,
            int ruleSetVersion)
        {
            BaseTime3x3 = Mathf.Max(1f, baseTime3x3);
            BaseTime4x4 = Mathf.Max(1f, baseTime4x4);
            BaseTime5x5 = Mathf.Max(1f, baseTime5x5);
            BlindTimeBonus = Mathf.Max(0f, blindTimeBonus);
            FogTimeBonus = Mathf.Max(0f, fogTimeBonus);
            UndoLockTimeBonus = Mathf.Max(0f, undoLockTimeBonus);
            RotationTimeBonus = Mathf.Max(0f, rotationTimeBonus);
            BlindEnabled = blindEnabled;
            BlindTileCount = Mathf.Max(1, blindTileCount);
            BlindChangeInterval = Mathf.Max(1f, blindChangeInterval);
            MovedBlindTileRevealDuration = Mathf.Max(0f, movedBlindTileRevealDuration);
            FogEnabled = fogEnabled;
            VisibleRadius = Mathf.Max(0, visibleRadius);
            ImmediateUndoBlocked = immediateUndoBlocked;
            RotationEnabled = rotationEnabled;
            RotationInterval = Mathf.Max(1f, rotationInterval);
            RotationWarningDuration = Mathf.Clamp(
                rotationWarningDuration, 0f, RotationInterval);
            RotationAnimationDuration = Mathf.Max(0f, rotationAnimationDuration);
            FullBoardPreviewDuration = Mathf.Max(0f, fullBoardPreviewDuration);
            StartTimeBonus = Mathf.Max(0f, startTimeBonus);
            StartJumpUses = Mathf.Max(0, startJumpUses);
            RuleSetVersion = Mathf.Max(1, ruleSetVersion);
        }

        public float BaseTime3x3 { get; }
        public float BaseTime4x4 { get; }
        public float BaseTime5x5 { get; }
        public float BlindTimeBonus { get; }
        public float FogTimeBonus { get; }
        public float UndoLockTimeBonus { get; }
        public float RotationTimeBonus { get; }
        public bool BlindEnabled { get; }
        public int BlindTileCount { get; }
        public float BlindChangeInterval { get; }
        public float MovedBlindTileRevealDuration { get; }
        public bool FogEnabled { get; }
        public int VisibleRadius { get; }
        public bool ImmediateUndoBlocked { get; }
        public bool RotationEnabled { get; }
        public float RotationInterval { get; }
        public float RotationWarningDuration { get; }
        public float RotationAnimationDuration { get; }
        public float FullBoardPreviewDuration { get; }
        public float StartTimeBonus { get; }
        public int StartJumpUses { get; }
        public int RuleSetVersion { get; }

        public float GetBaseTime(int gridSize)
        {
            switch (gridSize)
            {
                case 3: return BaseTime3x3;
                case 4: return BaseTime4x4;
                case 5: return BaseTime5x5;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(gridSize), gridSize, "Hard mode supports 3x3 to 5x5.");
            }
        }

        public float CalculateTimeLimit(int gridSize, HardStartPerk startPerk)
        {
            return CalculateTimeLimit(gridSize, startPerk, AvailableRules);
        }

        public float CalculateTimeLimit(
            int gridSize,
            HardStartPerk startPerk,
            HardRuleModifier selectedRules)
        {
            float value = GetBaseTime(gridSize);
            HardRuleModifier rules = FilterAvailableRules(selectedRules);
            if ((rules & HardRuleModifier.Blind) != 0) value += BlindTimeBonus;
            if ((rules & HardRuleModifier.Fog) != 0) value += FogTimeBonus;
            if ((rules & HardRuleModifier.ImmediateUndoLock) != 0) value += UndoLockTimeBonus;
            if ((rules & HardRuleModifier.Rotation) != 0) value += RotationTimeBonus;
            if (startPerk == HardStartPerk.ExtraTime) value += StartTimeBonus;
            return value;
        }

        public HardRuleModifier AvailableRules
        {
            get
            {
                HardRuleModifier rules = HardRuleModifier.None;
                if (BlindEnabled) rules |= HardRuleModifier.Blind;
                if (FogEnabled) rules |= HardRuleModifier.Fog;
                if (ImmediateUndoBlocked) rules |= HardRuleModifier.ImmediateUndoLock;
                if (RotationEnabled) rules |= HardRuleModifier.Rotation;
                return rules;
            }
        }

        public HardRuleModifier FilterAvailableRules(HardRuleModifier requestedRules)
        {
            return requestedRules & AvailableRules & HardRuleModifier.All;
        }
    }
}

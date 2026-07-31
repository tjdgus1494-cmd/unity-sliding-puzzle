#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace TilePuzzle.Editor
{
    /// <summary>Deterministic, side-effect-free regression checks for hard-mode rules.</summary>
    public static class HardModeImplementationValidator
    {
        public static void ValidateFromCommandLine()
        {
            ValidateAutomaticJumpStartBonus();
            ValidateOfficialDifficultyPresets();
            ValidateStageOneAndNormalRegression();
            ValidateStageTwoPresentationRules();
            ValidateStageThreeVisualRotation();
            ValidateStageFourSpecialActions();
            Debug.Log("[HardModeImplementationValidator] PASS: stages 1-4 and Normal regression.");
        }

        private static void ValidateAutomaticJumpStartBonus()
        {
            FieldInfo bonusField = typeof(GameFlowController).GetField(
                "HardStartBonus",
                BindingFlags.NonPublic | BindingFlags.Static);
            Require(bonusField != null
                    && bonusField.IsLiteral
                    && Convert.ToInt32(bonusField.GetRawConstantValue())
                    == (int)HardStartPerk.JumpCharge,
                "Every Hard run must automatically grant one jump charge.");

            RuntimeHardModeConfig config =
                new HardModeConfig().CreateRuntimeSnapshot();
            var runtime = new HardModeRuntime();
            runtime.Initialize(config, 4, 20260723, HardRuleModifier.Blind);
            Require(runtime.SelectStartPerk(HardStartPerk.JumpCharge)
                    && config.StartJumpUses == 1
                    && runtime.JumpUses == 1,
                "The Hard setup must grant exactly one jump use.");
        }

        private static void ValidateOfficialDifficultyPresets()
        {
            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            GameDifficulty[] hardDifficulties =
            {
                GameDifficulty.Difficulty2,
                GameDifficulty.Difficulty3,
                GameDifficulty.Difficulty4
            };
            HardRuleModifier[] expectedRules =
            {
                HardRuleModifier.Blind,
                HardRuleModifier.Blind | HardRuleModifier.Fog
                                           | HardRuleModifier.ImmediateUndoLock,
                HardRuleModifier.All
            };
            float[] expectedBonuses = { 15f, 40f, 55f };

            Require(GameDifficultyCatalog.GetOfficialHardRules(
                        GameDifficulty.Difficulty1) == HardRuleModifier.None
                    && GameDifficultyCatalog.GetGameMode(
                        GameDifficulty.Difficulty1) == GameMode.Normal,
                "Difficulty 1 must remain the unchanged Normal preset.");
            bool undefinedRejected = false;
            try
            {
                GameDifficultyCatalog.GetGameMode((GameDifficulty)99);
            }
            catch (ArgumentOutOfRangeException)
            {
                undefinedRejected = true;
            }
            Require(undefinedRejected
                    && !GameDifficultyCatalog.IsImplemented((GameDifficulty)99),
                "Undefined difficulty values must be rejected by the catalog.");

            for (int difficultyIndex = 0;
                 difficultyIndex < hardDifficulties.Length;
                 difficultyIndex++)
            {
                GameDifficulty difficulty = hardDifficulties[difficultyIndex];
                HardRuleModifier rules = GameDifficultyCatalog.GetOfficialHardRules(difficulty);
                Require(rules == expectedRules[difficultyIndex]
                        && GameDifficultyCatalog.GetGameMode(difficulty) == GameMode.Hard,
                    $"Official mapping is incorrect for {difficulty}.");

                foreach (int gridSize in new[] { 3, 4, 5 })
                {
                    float expected = config.GetBaseTime(gridSize)
                                     + expectedBonuses[difficultyIndex];
                    Require(Approximately(config.CalculateTimeLimit(
                                gridSize, HardStartPerk.None, rules), expected)
                            && Approximately(config.CalculateTimeLimit(
                                gridSize, HardStartPerk.ExtraTime, rules), expected + 15f),
                        $"Time calculation is incorrect for {difficulty} {gridSize}x{gridSize}.");
                }

                var runtime = new HardModeRuntime();
                runtime.Initialize(config, 3, 100 + difficultyIndex, rules);
                Require(runtime.SelectedRules == rules
                        && runtime.BlindEnabled
                        && runtime.FogEnabled
                           == (difficulty != GameDifficulty.Difficulty2)
                        && runtime.ImmediateUndoBlocked
                           == (difficulty != GameDifficulty.Difficulty2)
                        && runtime.RotationEnabled
                           == (difficulty == GameDifficulty.Difficulty4),
                    $"Runtime effects are incorrect for {difficulty}.");

                runtime.SelectStartPerk(HardStartPerk.None);
                runtime.Tick(config.FullBoardPreviewDuration);
                runtime.NotifyNormalMove(1, -1);
                int[] solvedBoard = { 1, 2, 3, 4, 5, 6, 7, 8, 0 };
                TilePresentationState[] presentation =
                    HardModePresentationBuilder.Build(
                        solvedBoard, 3, 8, runtime, true);
                bool shouldShowUndoLock =
                    difficulty >= GameDifficulty.Difficulty3;
                Require(
                    presentation[0].ImmediateUndoBlocked
                    == shouldShowUndoLock,
                    $"Undo-lock visuals are incorrect for {difficulty}.");
            }

            StageSelectionSession.Clear();
            Require(StageSelectionSession.TrySelectGridSize(3)
                    && StageSelectionSession.TrySelectDifficulty(
                        GameDifficulty.Difficulty3),
                "Could not prepare the difficulty-preservation test.");
            RuntimeGameStartConfig beforeProgression =
                GameFlowController.ResolveGameStartSnapshot(null);
            Require(StageSelectionSession.TrySelectGridSize(4),
                "Could not select the next stage for the preservation test.");
            RuntimeGameStartConfig afterProgression =
                GameFlowController.ResolveGameStartSnapshot(null);
            Require(beforeProgression.Difficulty == GameDifficulty.Difficulty3
                    && afterProgression.Difficulty == GameDifficulty.Difficulty3
                    && afterProgression.GameMode == GameMode.Hard
                    && afterProgression.Stage.GridSize == 4,
                "Stage progression must preserve the selected difficulty snapshot.");
            StageSelectionSession.Clear();
            RuntimeGameStartConfig directFallback =
                GameFlowController.ResolveGameStartSnapshot(null);
            Require(directFallback.Difficulty == GameDifficulty.Difficulty1
                    && directFallback.GameMode == GameMode.Normal,
                "Direct GameScene fallback must use Difficulty 1.");
        }

        private static void ValidateStageOneAndNormalRegression()
        {
            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            Require(Approximately(config.CalculateTimeLimit(
                        3, HardStartPerk.None, HardRuleModifier.None), 180f),
                "3x3 with no optional hard rules must use only the base time.");
            Require(Approximately(config.CalculateTimeLimit(
                        3, HardStartPerk.None, HardRuleModifier.All), 235f),
                "3x3 with all selected hard rules must include four bonuses.");
            Require(Approximately(config.CalculateTimeLimit(
                        4, HardStartPerk.ExtraTime, HardRuleModifier.All), 370f),
                "4x4 extra-time perk limit is incorrect.");
            Require(Approximately(config.CalculateTimeLimit(
                        5, HardStartPerk.JumpCharge, HardRuleModifier.All), 655f),
                "5x5 jump perk limit is incorrect.");
            Require(Approximately(config.BlindChangeInterval, 10f),
                "Blind targets must rotate every ten seconds.");
            Require(!GameScreenController.IsBalanceTestUiAllowed(false, true, true)
                    && !GameScreenController.IsBalanceTestUiAllowed(true, false, false)
                    && GameScreenController.IsBalanceTestUiAllowed(true, true, false)
                    && GameScreenController.IsBalanceTestUiAllowed(true, false, true),
                "Balance UI must require its Inspector flag plus Editor or Development Build.");
            Require(Approximately(config.CalculateTimeLimit(
                        3, HardStartPerk.None, HardRuleModifier.Blind), 195f)
                    && Approximately(config.CalculateTimeLimit(
                        3, HardStartPerk.None, HardRuleModifier.Fog), 200f)
                    && Approximately(config.CalculateTimeLimit(
                        3, HardStartPerk.None,
                        HardRuleModifier.ImmediateUndoLock), 185f)
                    && Approximately(config.CalculateTimeLimit(
                        3, HardStartPerk.None, HardRuleModifier.Rotation), 195f),
                "Each selected disadvantage must add only its own time bonus.");

            var runtime = new HardModeRuntime();
            runtime.Initialize(config, 3, 1234, HardRuleModifier.None);
            runtime.Tick(30f);
            Require(runtime.Phase == HardGamePhase.SelectingStartPerk
                    && Approximately(runtime.RemainingTime, 0f),
                "Countdown must not start before perk selection.");
            Require(runtime.SelectStartPerk(HardStartPerk.ExtraTime),
                "A valid start perk could not be selected.");
            float initial = runtime.RemainingTime;
            runtime.Tick(1f);
            Require(runtime.Phase == HardGamePhase.Memorizing
                    && Approximately(runtime.RemainingTime, initial),
                "Every hard run must begin with a paused five-second full-board reveal.");
            runtime.Tick(4f);
            Require(runtime.Phase == HardGamePhase.Playing
                    && Approximately(runtime.RemainingTime, initial),
                "The full-board reveal did not finish after five seconds.");
            runtime.Tick(1f);
            Require(Approximately(runtime.RemainingTime, initial - 1f),
                "Hard countdown did not advance after the opening reveal.");
            Require(!runtime.BlindEnabled && !runtime.FogEnabled
                    && !runtime.ImmediateUndoBlocked && !runtime.RotationEnabled,
                "Unselected hard rules must remain disabled.");
            runtime.Pause();
            float paused = runtime.RemainingTime;
            runtime.Tick(10f);
            Require(Approximately(runtime.RemainingTime, paused),
                "Hard countdown advanced while paused.");
            runtime.Resume();

            var failureRuntime = new HardModeRuntime();
            failureRuntime.Initialize(
                config, 3, 55, HardRuleModifier.ImmediateUndoLock);
            failureRuntime.SelectStartPerk(HardStartPerk.None);
            failureRuntime.Tick(config.FullBoardPreviewDuration);
            failureRuntime.Tick(failureRuntime.InitialTimeLimit + 1f);
            Require(failureRuntime.Phase == HardGamePhase.Failed
                    && Approximately(failureRuntime.RemainingTime, 0f),
                "Hard countdown did not enter Failed at zero.");

            StageSelectionSession.Clear();
            Require(StageSelectionSession.TrySelectGridSize(4), "4x4 selection failed.");
            Require(StageSelectionSession.TrySelectGameMode(GameMode.Hard),
                "Hard mode selection failed.");
            RuntimeGameStartConfig start = GameFlowController.ResolveGameStartSnapshot(null);
            Require(start.Stage.GridSize == 4 && start.GameMode == GameMode.Hard
                    && start.Difficulty == GameDifficulty.Difficulty4,
                "Scene transition snapshot did not preserve stage and difficulty.");
            Require(StageSelectionSession.CurrentDifficulty == GameDifficulty.Difficulty4,
                "Legacy Hard selection must map to difficulty 4.");
            Require(StageSelectionSession.TrySelectDifficulty(GameDifficulty.Difficulty3)
                    && StageSelectionSession.CurrentDifficulty == GameDifficulty.Difficulty3
                    && StageSelectionSession.CurrentGameMode == GameMode.Hard,
                "Difficulty 3 must map directly to Hard even from a clean selection.");
            Require(StageSelectionSession.TrySelectDifficulty(GameDifficulty.Difficulty1)
                    && StageSelectionSession.CurrentDifficulty == GameDifficulty.Difficulty1
                    && StageSelectionSession.CurrentGameMode == GameMode.Normal,
                "Implemented difficulty 1 must map to Normal mode.");
            Require(!StageSelectionSession.TrySelectDifficulty((GameDifficulty)99),
                "Undefined difficulty values must be rejected.");
            Require(GameDifficultyCatalog.IsImplemented(GameDifficulty.Difficulty1)
                    && GameDifficultyCatalog.IsImplemented(GameDifficulty.Difficulty2)
                    && GameDifficultyCatalog.IsImplemented(GameDifficulty.Difficulty3)
                    && GameDifficultyCatalog.IsImplemented(GameDifficulty.Difficulty4),
                "All four official difficulties must be implemented.");
            Require(GameDifficultyCatalog.GetGameMode(GameDifficulty.Difficulty1)
                    == GameMode.Normal
                    && GameDifficultyCatalog.GetOfficialHardRules(
                        GameDifficulty.Difficulty1) == HardRuleModifier.None,
                "Difficulty 1 mapping is incorrect.");
            Require(GameDifficultyCatalog.GetGameMode(GameDifficulty.Difficulty2)
                    == GameMode.Hard
                    && GameDifficultyCatalog.GetOfficialHardRules(
                        GameDifficulty.Difficulty2) == HardRuleModifier.Blind,
                "Difficulty 2 mapping is incorrect.");
            Require(GameDifficultyCatalog.GetOfficialHardRules(
                        GameDifficulty.Difficulty3)
                    == (HardRuleModifier.Blind | HardRuleModifier.Fog
                        | HardRuleModifier.ImmediateUndoLock),
                "Difficulty 3 mapping is incorrect.");
            Require(GameDifficultyCatalog.GetOfficialHardRules(
                        GameDifficulty.Difficulty4) == HardRuleModifier.All
                    && GameDifficultyCatalog.FromLegacyGameMode(GameMode.Hard)
                    == GameDifficulty.Difficulty4,
                "Difficulty 4 or legacy Hard mapping is incorrect.");

            var records = new List<GameRecord>
            {
                new GameRecord { playerId = "A", stageNumber = 1, gridSize = 3,
                    gameMode = GameMode.Normal,
                    gameDifficulty = GameDifficulty.Difficulty1,
                    moveCount = 20, clearTime = 20f },
                new GameRecord { playerId = "A", stageNumber = 1, gridSize = 3,
                    gameMode = GameMode.Hard,
                    gameDifficulty = GameDifficulty.Difficulty2,
                    selectedHardRules = HardRuleModifier.Blind,
                    moveCount = 10, clearTime = 10f },
                new GameRecord { playerId = "B", stageNumber = 1, gridSize = 3,
                    gameMode = GameMode.Hard,
                    gameDifficulty = GameDifficulty.Difficulty3,
                    selectedHardRules = HardRuleModifier.Blind | HardRuleModifier.Fog
                                        | HardRuleModifier.ImmediateUndoLock,
                    moveCount = 9, clearTime = 9f },
                new GameRecord { playerId = "C", stageNumber = 1, gridSize = 3,
                    gameMode = GameMode.Hard,
                    gameDifficulty = GameDifficulty.Difficulty4,
                    selectedHardRules = HardRuleModifier.All,
                    moveCount = 8, clearTime = 8f },
                new GameRecord { playerId = "D", stageNumber = 1, gridSize = 3,
                    gameMode = GameMode.Hard,
                    gameDifficulty = GameDifficulty.Difficulty4,
                    selectedHardRules = HardRuleModifier.Blind,
                    isCustomHardSetup = true,
                    moveCount = 1, clearTime = 1f }
            };
            Require(RankingScreenController.SelectBestRecordsForStage(
                        records, 1, 3, GameMode.Normal, false).Count == 1,
                "Normal ranking filter is incorrect.");
            Require(RankingScreenController.SelectBestRecordsForStage(
                        records, 1, 3, GameDifficulty.Difficulty2, false).Count == 1
                    && RankingScreenController.SelectBestRecordsForStage(
                        records, 1, 3, GameDifficulty.Difficulty3, false).Count == 1
                    && RankingScreenController.SelectBestRecordsForStage(
                        records, 1, 3, GameDifficulty.Difficulty4, false).Count == 1,
                "Difficulty rankings must be separated and custom records excluded.");

            var legacyHardRecord = new GameRecord
            {
                schemaVersion = 3,
                gameMode = GameMode.Hard,
                selectedHardRules = HardRuleModifier.None
            };
            Require(GameRecordRepository.NormalizeRecordForCurrentSchema(legacyHardRecord)
                    && legacyHardRecord.schemaVersion == GameRecord.CurrentSchemaVersion
                    && legacyHardRecord.selectedHardRules == HardRuleModifier.All
                    && legacyHardRecord.gameDifficulty == GameDifficulty.Difficulty4
                    && !legacyHardRecord.isCustomHardSetup
                    && !GameRecordRepository.NormalizeRecordForCurrentSchema(
                        legacyHardRecord),
                "Legacy hard records must preserve the previously forced all-rules setup.");

            RequireMigratedDifficulty(
                HardRuleModifier.Blind, GameDifficulty.Difficulty2, false);
            RequireMigratedDifficulty(
                HardRuleModifier.Blind | HardRuleModifier.Fog
                | HardRuleModifier.ImmediateUndoLock,
                GameDifficulty.Difficulty3, false);
            RequireMigratedDifficulty(
                HardRuleModifier.All, GameDifficulty.Difficulty4, false);
            RequireMigratedDifficulty(
                HardRuleModifier.Fog, GameDifficulty.Difficulty4, true);

            var normalBoard = new PuzzleBoardModel();
            normalBoard.Load(3, new[] { 1, 2, 3, 4, 5, 6, 7, 0, 8 });
            Require(normalBoard.TryMove(8) && normalBoard.IsSolved(),
                "Normal-mode board move/clear regression failed.");
            StageSelectionSession.Clear();
        }

        private static void RequireMigratedDifficulty(
            HardRuleModifier rules,
            GameDifficulty expectedDifficulty,
            bool expectedCustom)
        {
            var record = new GameRecord
            {
                schemaVersion = 4,
                gameMode = GameMode.Hard,
                selectedHardRules = rules
            };
            Require(GameRecordRepository.NormalizeRecordForCurrentSchema(record)
                    && record.gameDifficulty == expectedDifficulty
                    && record.isCustomHardSetup == expectedCustom
                    && !GameRecordRepository.NormalizeRecordForCurrentSchema(record),
                $"Record migration failed for rules {rules}.");
        }

        private static void ValidateStageTwoPresentationRules()
        {
            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            var runtime = new HardModeRuntime();
            runtime.Initialize(config, 5, 777,
                HardRuleModifier.Blind
                | HardRuleModifier.Fog
                | HardRuleModifier.ImmediateUndoLock);
            Require(runtime.SelectStartPerk(HardStartPerk.ExtraTime),
                "Stage-two runtime could not begin.");
            runtime.Tick(config.FullBoardPreviewDuration);

            int blindCount = 0;
            int blindValue = 0;
            var firstBlindSet = new HashSet<int>();
            for (int value = 1; value < 25; value++)
            {
                if (!runtime.IsBlindValue(value)) continue;
                blindCount++;
                blindValue = value;
                firstBlindSet.Add(value);
            }
            Require(blindCount == 3, "Exactly three non-empty tile values must be blinded.");
            runtime.NotifyNormalMove(blindValue);
            Require(runtime.IsBlindValueTemporarilyRevealed(blindValue),
                "A moved blind tile was not temporarily revealed.");
            Require(!runtime.CanMakeNormalMove(blindValue),
                "Immediate reverse move was not blocked.");
            Require(runtime.CanMakeNormalMove(blindValue == 1 ? 2 : 1),
                "A different tile should remain movable.");
            runtime.Tick(1.1f);
            Require(!runtime.IsBlindValueTemporarilyRevealed(blindValue),
                "Temporary blind reveal did not expire.");
            runtime.Tick(9f);
            var nextBlindSet = new HashSet<int>();
            for (int value = 1; value < 25; value++)
            {
                if (runtime.IsBlindValue(value)) nextBlindSet.Add(value);
            }
            Require(nextBlindSet.Count == 3 && !nextBlindSet.SetEquals(firstBlindSet),
                "Blind targets did not change to a different three-value set.");

            int[] board =
            {
                1, 2, 3, 4, 5,
                6, 7, 8, 9, 10,
                11, 12, 13, 14, 15,
                16, 17, 18, 19, 20,
                21, 22, 23, 24, 0
            };
            TilePresentationState[] state = HardModePresentationBuilder.Build(
                board, 5, 24, runtime, true);
            Require(state[0].Dimmed && !state[0].ShowNumber,
                "Fog must hide tiles outside the logical radius-one area.");
            Require(!state[23].Dimmed,
                "Fog hid a tile adjacent to the empty logical cell.");
        }

        private static void ValidateStageThreeVisualRotation()
        {
            foreach (int gridSize in new[] { 3, 4, 5 })
            {
                int count = gridSize * gridSize;
                for (int turns = 0; turns < 4; turns++)
                {
                    var used = new HashSet<int>();
                    for (int logical = 0; logical < count; logical++)
                    {
                        int display = BoardDisplayMapper.LogicalToDisplay(
                            logical, gridSize, turns);
                        Require(used.Add(display),
                            "Rotation mapping produced a duplicate display slot.");
                        Require(BoardDisplayMapper.DisplayToLogical(
                                    display, gridSize, turns) == logical,
                            "Rotation mapping inverse is incorrect.");
                    }
                }
            }
            Require(BoardDisplayMapper.LogicalToDisplay(0, 3, 1) == 2
                    && BoardDisplayMapper.LogicalToDisplay(8, 3, 1) == 6,
                "Clockwise quarter-turn orientation is incorrect.");

            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            var runtime = new HardModeRuntime();
            runtime.Initialize(config, 3, 42, HardRuleModifier.Rotation);
            runtime.SelectStartPerk(HardStartPerk.ExtraTime);
            runtime.Tick(config.FullBoardPreviewDuration);
            runtime.Tick(28f);
            Require(runtime.Phase == HardGamePhase.RotationWarning,
                "Rotation warning did not begin two seconds before rotation.");
            runtime.Tick(2f);
            Require(runtime.Phase == HardGamePhase.Rotating,
                "Rotation phase did not begin at the interval boundary.");
            float pausedTime = runtime.RemainingTime;
            runtime.Tick(0.2f);
            Require(Approximately(runtime.RemainingTime, pausedTime),
                "Main countdown advanced during visual rotation.");
            runtime.Tick(0.2f);
            Require(runtime.Phase == HardGamePhase.Playing
                    && runtime.VisualQuarterTurns == 1
                    && runtime.NextRotationReturnsToOrigin,
                "Visual rotation did not complete as one clockwise quarter turn.");

            runtime.Tick(config.RotationInterval);
            Require(runtime.Phase == HardGamePhase.Rotating
                    && runtime.NextRotationReturnsToOrigin,
                "The second rotation must begin as a return-to-origin turn.");
            runtime.Tick(config.RotationAnimationDuration + 0.01f);
            Require(runtime.Phase == HardGamePhase.Playing
                    && runtime.VisualQuarterTurns == 0
                    && !runtime.NextRotationReturnsToOrigin,
                "The second rotation must return to the original orientation "
                + "instead of accumulating to 180 degrees.");
        }

        private static void ValidateStageFourSpecialActions()
        {
            int[][] solvedBoards =
            {
                new[] { 1, 2, 3, 4, 5, 6, 7, 8, 0 },
                new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 0 },
                new[]
                {
                    1, 2, 3, 4, 5, 6, 7, 8, 9, 10,
                    11, 12, 13, 14, 15, 16, 17, 18, 19, 20,
                    21, 22, 23, 24, 0
                }
            };
            for (int index = 0; index < solvedBoards.Length; index++)
            {
                int gridSize = index + 3;
                Require(PuzzleSolvability.IsSolvable(solvedBoards[index], gridSize),
                    $"Solved {gridSize}x{gridSize} board was rejected.");
                int[] impossible = (int[])solvedBoards[index].Clone();
                int value = impossible[0];
                impossible[0] = impossible[1];
                impossible[1] = value;
                Require(!PuzzleSolvability.IsSolvable(impossible, gridSize),
                    $"Impossible {gridSize}x{gridSize} board was accepted.");
            }
            Require(!PuzzleSolvability.IsValidBoard(
                        new[] { 1, 1, 2, 3, 4, 5, 6, 7, 0 }, 3),
                "Duplicate board values were accepted as valid.");

            int[] board = { 2, 1, 4, 3, 5, 6, 7, 8, 0 };
            int[] original = (int[])board.Clone();
            Require(HardModeSpecialActions.TryExchangeValues(
                        board, 3, 1, 2, 0, out NumberExchangeResult exchange),
                "Number exchange with parity correction failed.");
            Require(PuzzleSolvability.IsSolvable(exchange.Board, 3)
                    && exchange.UsedCorrection
                    && ArraysEqual(exchange.Board, solvedBoards[0]),
                "Number exchange did not apply a solvable, progress-improving correction pair.");
            Require(ArraysEqual(board, original),
                "Number exchange mutated source data before atomic commit.");

            int[] oneMoveFromSolved = { 1, 2, 3, 4, 5, 6, 7, 0, 8 };
            int[] oneMoveSnapshot = (int[])oneMoveFromSolved.Clone();
            for (int first = 1; first <= 8; first++)
            {
                for (int second = first + 1; second <= 8; second++)
                {
                    Require(!HardModeSpecialActions.TryExchangeValues(
                                oneMoveFromSolved, 3, first, second, 0, out _),
                        "A one-move-from-solved board must reject progress-regressing exchange.");
                }
            }
            Require(ArraysEqual(oneMoveFromSolved, oneMoveSnapshot),
                "Rejected exchange mutated the one-move-from-solved board.");

            List<int> candidates = HardModeSpecialActions.GetSolvableJumpCandidates(
                oneMoveFromSolved, 3);
            Require(candidates.Count == 1 && candidates[0] == 8,
                "A one-move-from-solved board must offer only the finishing tile as jump candidate.");
            Require(HardModeSpecialActions.TryApplyJump(
                        oneMoveFromSolved, 3, 8, out int[] jumped)
                    && PuzzleSolvability.IsSolvable(jumped, 3)
                    && ArraysEqual(jumped, solvedBoards[0]),
                "Jumping the adjacent finishing tile must solve the board.");

            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            var runtime = new HardModeRuntime();
            runtime.Initialize(config, 3, 99, HardRuleModifier.All);
            runtime.ConfigureRewardTile(board);
            Require(runtime.RewardTileValue > 0
                    && Array.IndexOf(board, runtime.RewardTileValue)
                    != runtime.RewardTileValue - 1,
                "Reward tile must begin as an incorrect non-empty tile.");
            runtime.SelectStartPerk(HardStartPerk.JumpCharge);
            runtime.Tick(config.FullBoardPreviewDuration);
            int rewardValue = runtime.RewardTileValue;
            int rewardIndex = Array.IndexOf(board, rewardValue);
            int wrongDestination = rewardValue == 1 ? 1 : 0;
            Require(!runtime.NotifyNormalMove(rewardValue, wrongDestination),
                "Moving the reward tile before its answer slot must not grant the reward.");
            TilePresentationState[] pendingRewardPresentation =
                HardModePresentationBuilder.Build(
                    board, 3, Array.IndexOf(board, 0), runtime, true);
            Require(pendingRewardPresentation[rewardIndex].RewardHighlighted
                    && pendingRewardPresentation[rewardIndex].ImmediateUndoBlocked,
                "A moved, unclaimed reward must keep its gift marker while showing "
                + "the red immediate-undo state.");
            int otherValue = board[0] != rewardValue ? board[0] : board[1];
            runtime.NotifyNormalMove(otherValue, -1);
            Require(runtime.NotifyNormalMove(
                        rewardValue, rewardValue - 1)
                    && runtime.ExchangeUses == 1,
                "Reward tile did not grant exactly one exchange use.");
            TilePresentationState[] claimedRewardPresentation =
                HardModePresentationBuilder.Build(
                    board, 3, Array.IndexOf(board, 0), runtime, true);
            Require(!claimedRewardPresentation[rewardIndex].RewardHighlighted
                    && !claimedRewardPresentation[rewardIndex].ImmediateUndoBlocked
                    && runtime.ImmediateUndoBlockedTileValue == 0,
                "A claimed reward must lose the gift marker and return to a normal tile.");
            Require(!runtime.NotifyNormalMove(
                        rewardValue, rewardValue - 1)
                    && runtime.ExchangeUses == 1,
                "Reward tile granted more than one exchange use.");
            Require(runtime.BeginJump() && runtime.CompleteJump()
                    && runtime.JumpUses == 0 && runtime.JumpUsed,
                "Jump charge consumption is incorrect.");
        }

        private static bool ArraysEqual(int[] first, int[] second)
        {
            if (first == null || second == null || first.Length != second.Length) return false;
            for (int index = 0; index < first.Length; index++)
            {
                if (first[index] != second[index]) return false;
            }
            return true;
        }

        private static bool Approximately(float first, float second)
        {
            return Math.Abs(first - second) < 0.001f;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif

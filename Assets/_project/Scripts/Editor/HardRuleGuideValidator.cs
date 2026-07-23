#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>Deterministic validation for hard-rule descriptions and onboarding state.</summary>
    public static class HardRuleGuideValidator
    {
        public static void ValidateFromCommandLine()
        {
            ValidateCatalog();
            ValidateInteractiveDemoPages();
            ValidateProgressAndVersioning();
            ValidateGuidePolicyAndPause();
            ValidateSituationQueue();
            Debug.Log(
                "[HardRuleGuideValidator] PASS: compact 4x4 tutorial, repeatable "
                + "reward/exchange and jump, onboarding, pause, and toast rules.");
        }

        public static void ValidateCompleteProjectFromCommandLine()
        {
            HardModeImplementationValidator.ValidateFromCommandLine();
            ValidateFromCommandLine();
            PuzzleInputPerformanceValidator.ValidateFromCommandLine();
            ProjectStructureValidator.ValidateFromCommandLine();
            Debug.Log("[HardRuleGuideValidator] COMPLETE PASS: all project validators.");
        }

        private static void ValidateCatalog()
        {
            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            IReadOnlyList<HardRuleGuideEntry> entries =
                HardRuleGuideCatalog.GetEntries(HardRuleModifier.All, config);
            Require(entries.Count == 4, "All rules must create four guide entries.");
            for (int index = 0; index < entries.Count; index++)
            {
                HardRuleGuideEntry entry = entries[index];
                Require(entry.DisplayOrder == index,
                    "Guide display order must be deterministic.");
                Require(!string.IsNullOrWhiteSpace(entry.Title)
                        && !string.IsNullOrWhiteSpace(entry.Summary)
                        && !string.IsNullOrWhiteSpace(entry.Details)
                        && !string.IsNullOrWhiteSpace(entry.Example)
                        && !string.IsNullOrWhiteSpace(entry.TriggerMessage),
                    $"{entry.Rule} guide content is incomplete.");
            }

            Require(HardRuleGuideCatalog.GetEntries(
                        HardRuleModifier.Blind, config).Count == 1,
                "Blind-only mask must create only the Blind guide.");
            Require(HardRuleGuideCatalog.GetEntries(
                        HardRuleModifier.Blind | HardRuleModifier.Fog
                        | HardRuleModifier.ImmediateUndoLock, config).Count == 3,
                "Exploration preset mask must create exactly three guides.");
            Require(HardRuleGuideCatalog.GetEntries(
                        HardRuleModifier.None, config).Count == 0,
                "Normal rules must not create hard guides.");

            var changed = new HardModeConfig();
            JsonUtility.FromJsonOverwrite(
                "{\"blindTileCount\":4,\"blindChangeInterval\":12.5,"
                + "\"movedBlindTileRevealDuration\":2.5,\"rotationInterval\":45}",
                changed);
            RuntimeHardModeConfig changedConfig = changed.CreateRuntimeSnapshot();
            string blindDetails = HardRuleGuideCatalog.GetEntry(
                HardRuleModifier.Blind, changedConfig).Details;
            string rotationDetails = HardRuleGuideCatalog.GetEntry(
                HardRuleModifier.Rotation, changedConfig).Details;
            Require(blindDetails.Contains("4개")
                    && blindDetails.Contains("12.5초")
                    && blindDetails.Contains("2.5초"),
                "Blind guide must use the supplied runtime values.");
            Require(rotationDetails.Contains("45초"),
                "Rotation guide must use the supplied runtime interval.");
            Require(rotationDetails.Contains("클리어 기준")
                    && rotationDetails.Contains("1 → 2 → … → 빈칸"),
                "Rotation guide must explain that visual rotation does not change "
                + "the logical clear order.");
            Require(rotationDetails.Contains("원상 복귀")
                    && rotationDetails.Contains("180도와 270도로 누적 회전하지 않습니다"),
                "Rotation guide must explain the 0/90-degree toggle behavior.");

            string panelBody = HardRuleGuideCatalog.BuildPanelBody(
                HardRuleModifier.All, config);
            Require(panelBody.Contains("[퍼즐 예시]")
                    && panelBody.Contains("→")
                    && panelBody.Contains("[ 1 ][ ? ][ 3 ]"),
                "The guide body must include compact puzzle examples.");
            Require(HardRuleGuideDemoController.SupportsRule(HardRuleModifier.Blind)
                    && HardRuleGuideDemoController.SupportsRule(HardRuleModifier.Fog)
                    && HardRuleGuideDemoController.SupportsRule(
                        HardRuleModifier.ImmediateUndoLock)
                    && HardRuleGuideDemoController.SupportsRule(HardRuleModifier.Rotation)
                    && !HardRuleGuideDemoController.SupportsRule(HardRuleModifier.None),
                "Interactive guide must support exactly the four known hard rules.");
        }

        private static void ValidateProgressAndVersioning()
        {
            string prefix = "tilepuzzle.tests.hard-guide." + Guid.NewGuid().ToString("N");
            var progress = new HardRuleGuideProgress(prefix);
            HardRuleModifier all = HardRuleModifier.All;
            try
            {
                Require(progress.GetUnacknowledgedRules(all) == all,
                    "Fresh test progress must leave every rule unseen.");
                Require(!progress.IsAcknowledged(HardRuleModifier.Blind),
                    "Reading progress must not acknowledge a rule.");

                progress.Acknowledge(HardRuleModifier.Blind);
                HardRuleModifier exploration = HardRuleModifier.Blind
                                               | HardRuleModifier.Fog
                                               | HardRuleModifier.ImmediateUndoLock;
                Require(progress.GetUnacknowledgedRules(exploration)
                        == (HardRuleModifier.Fog | HardRuleModifier.ImmediateUndoLock),
                    "After Difficulty2, Difficulty3 must show only its two new rules.");

                int currentVersion = HardRuleGuideCatalog.GetContentVersion(
                    HardRuleModifier.Blind);
                Require(progress.IsAcknowledged(HardRuleModifier.Blind, currentVersion),
                    "Acknowledgement must be saved for the current content version.");
                Require(!progress.IsAcknowledged(
                            HardRuleModifier.Blind, currentVersion + 1),
                    "A newer content version must be eligible for display again.");

                progress.AcknowledgeAll(all);
                Require(progress.GetUnacknowledgedRules(all) == HardRuleModifier.None,
                    "Acknowledge-all must persist every active rule.");
            }
            finally
            {
                foreach (HardRuleModifier rule in new[]
                         {
                             HardRuleModifier.Blind,
                             HardRuleModifier.Fog,
                             HardRuleModifier.ImmediateUndoLock,
                             HardRuleModifier.Rotation
                         })
                {
                    int version = HardRuleGuideCatalog.GetContentVersion(rule);
                    progress.DeleteVersionForTesting(rule, version);
                    progress.DeleteVersionForTesting(rule, version + 1);
                }
            }
        }

        private static void ValidateInteractiveDemoPages()
        {
            const string prefabPath =
                "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Require(prefab != null, "Interactive guide validation requires MainMenuScreen.prefab.");
            if (prefab == null) return;

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                HardRuleGuidePanelController panel =
                    instance.GetComponentInChildren<HardRuleGuidePanelController>(true);
                Require(panel != null,
                    "MainMenuScreen must contain the interactive hard-rule guide panel.");
                if (panel == null) return;

                var serialized = new SerializedObject(panel);
                HardRuleGuideDemoController demo = serialized.FindProperty("demoController")
                    ?.objectReferenceValue as HardRuleGuideDemoController;
                Require(demo != null, "Interactive guide demo controller is missing.");
                if (demo == null) return;

                RuntimeHardModeConfig config =
                    new HardModeConfig().CreateRuntimeSnapshot();
                ValidateInteractiveRule(
                    panel, serialized, demo, "blindRuleButton",
                    HardRuleModifier.Blind, 3, 9, config);
                ValidateInteractiveRule(
                    panel, serialized, demo, "fogRuleButton",
                    HardRuleModifier.Fog, 4, 16, config);
                ValidateInteractiveRule(
                    panel, serialized, demo, "undoRuleButton",
                    HardRuleModifier.ImmediateUndoLock, 5, 25, config);
                ValidateInteractiveRule(
                    panel, serialized, demo, "rotationRuleButton",
                    HardRuleModifier.Rotation, 3, 9, config);

                string[] selectorProperties =
                {
                    "tutorialBlindPracticeButton",
                    "tutorialFogPracticeButton",
                    "tutorialUndoPracticeButton",
                    "tutorialRotationPracticeButton",
                    "tutorialRewardExchangePracticeButton",
                    "tutorialJumpPracticeButton"
                };
                panel.ShowTutorial(GameDifficulty.Difficulty4, config, 3);
                Require(panel.IsFullTutorialVisible
                        && demo.GridSize == StageCatalog.StageTwoGridSize
                        && demo.ActiveTopic == PuzzleTutorialTopic.Blind,
                    "Full tutorial must open directly on a 4x4 Blind practice board.");
                for (int index = 0; index < selectorProperties.Length; index++)
                {
                    Button selector = serialized.FindProperty(selectorProperties[index])
                        ?.objectReferenceValue as Button;
                    Require(selector != null && selector.gameObject.activeInHierarchy,
                        $"{selectorProperties[index]} must be visible in the 4x4 tutorial.");
                }
                GameObject ruleListPage = serialized.FindProperty("ruleListPage")
                    ?.objectReferenceValue as GameObject;
                Require(ruleListPage != null && !ruleListPage.activeSelf,
                    "The old tab/list tutorial page must stay hidden.");
                var serializedDemo = new SerializedObject(demo);
                Text tutorialCaption = serializedDemo.FindProperty("captionText")
                    ?.objectReferenceValue as Text;
                int[] hiddenValues = demo.GetCurrentBlindValues();
                string hiddenSummary = string.Join(", ", hiddenValues);
                Require(tutorialCaption != null
                        && hiddenValues.Length == config.BlindTileCount
                        && Approximately(
                            demo.BlindChangeInterval,
                            config.BlindChangeInterval)
                        && tutorialCaption.text.Contains(
                            $"{config.BlindChangeInterval:0.#}초마다")
                        && tutorialCaption.text.Contains(
                            $"현재 숨김: {hiddenSummary}"),
                    "Blind practice must show its interval and current hidden values.");

                PuzzleTutorialTopic[] tutorialTopics =
                {
                    PuzzleTutorialTopic.Blind,
                    PuzzleTutorialTopic.Fog,
                    PuzzleTutorialTopic.ImmediateUndoLock,
                    PuzzleTutorialTopic.Rotation,
                    PuzzleTutorialTopic.RewardTile,
                    PuzzleTutorialTopic.Jump
                };
                for (int index = 0; index < tutorialTopics.Length; index++)
                {
                    Require(panel.TryShowTopic(tutorialTopics[index]),
                        $"Tutorial topic {tutorialTopics[index]} could not be opened.");
                    int activeTiles = 0;
                    foreach (TileView tile in demo.GetComponentsInChildren<TileView>(true))
                    {
                        if (tile.gameObject.activeInHierarchy) activeTiles++;
                    }
                    Require(demo.ActiveTopic == tutorialTopics[index]
                            && demo.GridSize == StageCatalog.StageTwoGridSize
                            && activeTiles == 16,
                        $"Tutorial topic {tutorialTopics[index]} must use an independent "
                        + "4x4 production-tile board.");
                }

                Require(panel.TryShowTopic(PuzzleTutorialTopic.RewardTile),
                    "Reward/exchange practice could not be opened.");
                int rewardIndex = demo.FindPracticeTileIndex(demo.RewardTileValue);
                Require(demo.RewardTileValue == 15 && rewardIndex == 15,
                    "Reward/exchange practice must start by moving yellow tile 15.");
                demo.SelectPracticeTile(rewardIndex);
                int[] firstRandomExchangeBoard = demo.CopyPracticeTiles();
                int[] exchangeCandidates = demo.GetPracticeCandidateIndices();
                Require(demo.RewardExchangeUnlocked
                        && exchangeCandidates.Length >= 4
                        && demo.ExchangeCandidateValueCount >= 4
                        && CountMisplacedTiles(firstRandomExchangeBoard) >= 6,
                    "Moving yellow tile 15 must open a shuffled board with several "
                    + "exchange choices.");
                demo.SelectPracticeTile(exchangeCandidates[0]);
                int[] firstPartners = demo.GetPracticeCandidateIndices();
                Require(firstPartners.Length > 0,
                    "Selecting one exchange tile must show compatible partners.");
                demo.SelectPracticeTile(firstPartners[0]);
                Require(demo.RepeatPracticeResetPending,
                    "Exchange practice must schedule a fresh unlimited practice board.");
                demo.CompletePendingPracticeResetForTesting();
                int[] secondRandomExchangeBoard = demo.CopyPracticeTiles();
                Require(demo.RewardExchangeUnlocked
                        && !demo.RepeatPracticeResetPending
                        && demo.ExchangeCandidateValueCount >= 4
                        && !ArraysEqual(
                            firstRandomExchangeBoard,
                            secondRandomExchangeBoard),
                    "After one reward, exchange practice must continue freely on new "
                    + "shuffled boards without returning to tile 15.");
                int[] continuedCandidates = demo.GetPracticeCandidateIndices();
                demo.SelectPracticeTile(continuedCandidates[0]);
                int[] continuedPartners = demo.GetPracticeCandidateIndices();
                Require(continuedPartners.Length > 0,
                    "Continued exchange practice must offer a compatible partner.");
                demo.SelectPracticeTile(continuedPartners[0]);
                Require(demo.RepeatPracticeResetPending,
                    "A second exchange must remain repeatable without another reward.");

                Require(panel.TryShowTopic(PuzzleTutorialTopic.Jump),
                    "Jump practice could not be opened.");
                int[] firstRandomJumpBoard = demo.CopyPracticeTiles();
                int[] jumpCandidates = demo.GetPracticeCandidateIndices();
                Require(jumpCandidates.Length > 0
                        && CountMisplacedTiles(firstRandomJumpBoard) >= 6,
                    "Jump practice must start on a shuffled board with a solvable candidate.");
                demo.SelectPracticeTile(jumpCandidates[0]);
                Require(demo.RepeatPracticeResetPending,
                    "Jump practice must schedule a fresh unlimited practice board.");
                Require(panel.TryShowTopic(PuzzleTutorialTopic.Jump),
                    "Repeat jump practice could not be opened.");
                Require(!ArraysEqual(firstRandomJumpBoard, demo.CopyPracticeTiles()),
                    "Each jump practice cycle must start with a different shuffled board.");
                panel.Hide();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void ValidateInteractiveRule(
            HardRuleGuidePanelController panel,
            SerializedObject serializedPanel,
            HardRuleGuideDemoController demo,
            string buttonProperty,
            HardRuleModifier expectedRule,
            int gridSize,
            int expectedTileCount,
            RuntimeHardModeConfig config)
        {
            panel.Show(
                GameDifficulty.Difficulty4,
                HardRuleModifier.All,
                config,
                false,
                "Interactive validator",
                gridSize);
            Button button = serializedPanel.FindProperty(buttonProperty)
                ?.objectReferenceValue as Button;
            Require(button != null && button.gameObject.activeSelf,
                $"{expectedRule} guide button must be visible for the all-rules mask.");
            Require(panel.TryShowRuleDetail(expectedRule),
                $"{expectedRule} guide button target page could not be opened.");
            Canvas.ForceUpdateCanvases();

            int activeTiles = 0;
            TileView[] tiles = demo.GetComponentsInChildren<TileView>(true);
            foreach (TileView tile in tiles)
            {
                if (tile.gameObject.activeInHierarchy) activeTiles++;
            }
            Require(demo.gameObject.activeSelf
                    && demo.ActiveRule == expectedRule
                    && demo.GridSize == gridSize
                    && activeTiles == expectedTileCount,
                $"{expectedRule} interactive page must open a {gridSize}x{gridSize} "
                + $"production-tile board; active tiles={activeTiles}.");
        }

        private static void ValidateGuidePolicyAndPause()
        {
            Require(!HardRuleGuidePolicy.ShouldShowInitial(
                        GameMode.Normal, false, HardRuleModifier.None),
                "Normal mode must never auto-open hard onboarding.");
            Require(HardRuleGuidePolicy.ShouldShowInitial(
                        GameMode.Hard, false, HardRuleModifier.Blind),
                "Official Hard with an unseen rule must auto-open onboarding.");
            Require(!HardRuleGuidePolicy.ShouldShowInitial(
                        GameMode.Hard, true, HardRuleModifier.Blind),
                "Balance-test mode must not mutate official onboarding automatically.");
            Require(HardRuleGuidePolicy.CanOpenManual(
                        GameMode.Hard, HardGamePhase.Playing, false, false, false)
                    && HardRuleGuidePolicy.CanOpenManual(
                        GameMode.Hard, HardGamePhase.RotationWarning, false, false, false),
                "Manual guide must be available only in safe active-play phases.");
            Require(!HardRuleGuidePolicy.CanOpenManual(
                        GameMode.Hard, HardGamePhase.Rotating, false, false, false)
                    && !HardRuleGuidePolicy.CanOpenManual(
                        GameMode.Hard, HardGamePhase.SelectingJump, true, false, false),
                "Manual guide must be blocked during rotation and special selection.");

            RuntimeHardModeConfig config = new HardModeConfig().CreateRuntimeSnapshot();
            var runtime = new HardModeRuntime();
            runtime.Initialize(config, 3, 1234, HardRuleModifier.All);
            Require(runtime.SelectStartPerk(HardStartPerk.None),
                "Pause validation could not start Hard mode.");
            runtime.Tick(config.FullBoardPreviewDuration);
            runtime.Tick(3f);
            float remaining = runtime.RemainingTime;
            float blind = runtime.BlindCountdown;
            float rotation = runtime.RotationCountdown;
            runtime.Pause();
            runtime.Tick(100f);
            Require(Approximately(runtime.RemainingTime, remaining)
                    && Approximately(runtime.BlindCountdown, blind)
                    && Approximately(runtime.RotationCountdown, rotation),
                "Paused guide time must not consume countdown or rule schedules.");
            runtime.Resume();
            Require(runtime.IsPlaying,
                "Closing a manual guide must restore the previous playable phase.");
        }

        private static void ValidateSituationQueue()
        {
            var tracker = new HardRuleSituationGuideTracker();
            Require(tracker.TryMarkFirst(HardRuleModifier.Blind)
                    && !tracker.TryMarkFirst(HardRuleModifier.Blind),
                "A situation guide must be shown only once per session.");
            tracker.Reset();
            Require(tracker.TryMarkFirst(HardRuleModifier.Blind),
                "A new game must reset situation-guide state.");

            var queue = new HardRuleGuideToastQueue();
            queue.Enqueue("시야", HardRuleToastPriority.BlindOrFog, 1f);
            queue.Enqueue("회전", HardRuleToastPriority.RotationWarning, 1f);
            Require(queue.CurrentMessage == "회전",
                "Higher-priority rotation guidance must appear first.");
            queue.Tick(1f);
            Require(queue.CurrentMessage == "시야",
                "Interrupted lower-priority guidance must remain queued.");
            queue.Tick(1f);
            Require(!queue.IsVisible,
                "Toast queue must clear completed messages without pausing play.");
        }

        private static bool Approximately(float left, float right)
        {
            return Math.Abs(left - right) < 0.001f;
        }

        private static int CountMisplacedTiles(IReadOnlyList<int> board)
        {
            int count = 0;
            for (int index = 0; index < board.Count; index++)
            {
                int value = board[index];
                if (value > 0 && value != index + 1)
                {
                    count++;
                }
            }
            return count;
        }

        private static bool ArraysEqual(
            IReadOnlyList<int> first,
            IReadOnlyList<int> second)
        {
            if (first == null || second == null || first.Count != second.Count)
            {
                return false;
            }
            for (int index = 0; index < first.Count; index++)
            {
                if (first[index] != second[index])
                {
                    return false;
                }
            }
            return true;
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

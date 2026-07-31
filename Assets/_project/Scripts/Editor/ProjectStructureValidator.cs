#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>Read-only checks for the two-scene Prefab structure.</summary>
    public static class ProjectStructureValidator
    {
        private const string Root = "Assets/_project";
        private const string MainMenuScenePath = Root + "/Scenes/MainMenuScene.unity";
        private const string GameScenePath = Root + "/Scenes/GameScene.unity";
        private const string MainMenuPrefabPath = Root + "/Prefabs/Screens/MainMenuScreen.prefab";
        private const string GameScreenPrefabPath = Root + "/Prefabs/Screens/GameScreen.prefab";
        private const string PlayerEntryPrefabPath = Root + "/Prefabs/Overlays/PlayerEntryPanel.prefab";
        private const string RankingPrefabPath = Root + "/Prefabs/Overlays/RankingScreen.prefab";
        private const string ResultPopupPrefabPath = Root + "/Prefabs/Popups/ResultPopup.prefab";
        private const string TilePrefabPath = Root + "/Prefabs/Components/Tile.prefab";
        private const string RankingRowPrefabPath = Root + "/Prefabs/Components/RankingRow.prefab";

        private static int errorCount;

        [MenuItem("Tools/Tile Puzzle/Validate Project Structure")]
        public static void ValidateFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                ValidateProject(true);
            }
        }

        public static void ValidateFromCommandLine()
        {
            ValidateProject(false);
            if (errorCount > 0)
            {
                throw new InvalidOperationException(
                    $"Project structure validation failed with {errorCount} error(s).");
            }
        }

        private static void ValidateProject(bool restorePreviousScene)
        {
            errorCount = 0;
            string previousScenePath = SceneManager.GetActiveScene().path;

            try
            {
                ValidateAssets();
                ValidateRemovedLegacyAssets();
                ValidateBuildSettings();
                ValidateMainMenuScene();
                ValidateGameScene();
                ValidateVariableBoardSizesAndDataMigration();
                ValidateStageSelectionAndSnapshot();
                ValidateBackNavigationSession();
            }
            finally
            {
                if (restorePreviousScene
                    && !string.IsNullOrWhiteSpace(previousScenePath)
                    && AssetDatabase.LoadAssetAtPath<SceneAsset>(previousScenePath) != null)
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                }
            }

            if (errorCount == 0)
            {
                Debug.Log("[ProjectStructureValidator] PASS: stage selection, runtime snapshot, "
                          + "2+ core logic, 3x3/4x4/5x5 product boards, responsive UI, "
                          + "Prefab instances, references, input blocking, and C# wiring are valid.");
            }
            else
            {
                Debug.LogError($"[ProjectStructureValidator] FAIL: {errorCount} error(s). "
                               + "See the preceding messages for object paths.");
            }
        }

        private static void ValidateBackNavigationSession()
        {
            BackNavigationSession.RequestMainMenu(MainMenuReturnTarget.GameSetup);
            MainMenuReturnTarget requested =
                BackNavigationSession.ConsumeMainMenuTarget();
            MainMenuReturnTarget consumedAgain =
                BackNavigationSession.ConsumeMainMenuTarget();
            Require(requested == MainMenuReturnTarget.GameSetup
                    && consumedAgain == MainMenuReturnTarget.Home,
                "BackNavigationSession/one-shot-return",
                "GameScene must return to game setup exactly once.");
        }

        private static void ValidateAssets()
        {
            foreach (string path in new[]
                     {
                         MainMenuScenePath, GameScenePath, MainMenuPrefabPath, GameScreenPrefabPath,
                         PlayerEntryPrefabPath, RankingPrefabPath, ResultPopupPrefabPath,
                         TilePrefabPath, RankingRowPrefabPath
                     })
            {
                Require(AssetDatabase.LoadMainAssetAtPath(path) != null, path, "Asset is missing.");
            }

            foreach (string path in new[]
                     {
                         MainMenuPrefabPath, GameScreenPrefabPath, PlayerEntryPrefabPath,
                         RankingPrefabPath, ResultPopupPrefabPath, TilePrefabPath,
                         RankingRowPrefabPath
                     })
            {
                ValidatePrefabAsset(path);
            }
        }

        private static void ValidateRemovedLegacyAssets()
        {
            Require(!AssetDatabase.IsValidFolder(Root + "/Legacy"), Root + "/Legacy",
                "Legacy must be backed up outside Assets and removed from the project.");

            string[] disabledFiles = Directory.GetFiles(
                Application.dataPath, "*.disabled", SearchOption.AllDirectories);
            Require(disabledFiles.Length == 0, "Assets",
                $"Found {disabledFiles.Length} disabled source file(s) under Assets.");
        }

        private static void ValidateBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Require(scenes.Length == 2, "Build Settings", "Exactly two scenes must be registered.");
            if (scenes.Length >= 2)
            {
                Require(scenes[0].enabled && scenes[0].path == MainMenuScenePath,
                    "Build Settings/0", "MainMenuScene must be enabled at index 0.");
                Require(scenes[1].enabled && scenes[1].path == GameScenePath,
                    "Build Settings/1", "GameScene must be enabled at index 1.");
            }
        }

        private static void ValidateMainMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            Canvas canvas = ValidateCommonScene(scene, MainMenuScenePath);
            if (canvas == null) return;

            Transform safeArea = RequireDirectChild(canvas.transform, "SafeArea", MainMenuScenePath);
            Transform overlayRoot = RequireDirectChild(canvas.transform, "OverlayRoot", MainMenuScenePath);
            RequireNoDirectChild(canvas.transform, "PopupRoot", MainMenuScenePath);
            RequireNoDescendant(canvas.transform, "ChangeIdButton", MainMenuScenePath);
            RequireDescendant(canvas.transform, "StageSelectionPanel", MainMenuScenePath);
            RequireDescendant(canvas.transform, "GameSetupPanel", MainMenuScenePath);

            MainMenuScreenController menu = RequireSingle<MainMenuScreenController>(scene, MainMenuScenePath);
            PlayerEntryPanelController entry = RequireSingle<PlayerEntryPanelController>(scene, MainMenuScenePath);
            RankingScreenController ranking = RequireSingle<RankingScreenController>(scene, MainMenuScenePath);
            MainMenuController controller = RequireSingle<MainMenuController>(scene, MainMenuScenePath);

            ValidatePrefabInstance(menu, MainMenuPrefabPath, MainMenuScenePath);
            ValidatePrefabInstance(entry, PlayerEntryPrefabPath, MainMenuScenePath);
            ValidatePrefabInstance(ranking, RankingPrefabPath, MainMenuScenePath);
            RequireParent(menu, safeArea, MainMenuScenePath);
            RequireParent(entry, overlayRoot, MainMenuScenePath);
            RequireParent(ranking, overlayRoot, MainMenuScenePath);
            Require(ranking != null && !ranking.gameObject.activeSelf,
                MainMenuScenePath + "/RankingScreen", "RankingScreen must start inactive.");

            ValidateReferences(controller, "mainMenuScreen", "playerEntryPanel", "rankingScreen");
            ValidateReferences(menu, "mainMenuContent", "playerIdText", "startButton",
                "tutorialButton", "rankingButton",
                "returnToLoginButton", "gameSetupPanel", "setupConfirmButton", "setupBackButton",
                "stage3Button", "stage4Button",
                "stage5Button", "selectedStageText", "difficulty1Button", "difficulty2Button",
                "difficulty3Button", "difficulty4Button", "selectedDifficultyText",
                "ruleDetailsButton", "hardRuleGuidePanel");
            RequireDescendant(menu.transform, "DifficultySelectionPanel", MainMenuScenePath);
            RequireDescendant(menu.transform, "HardRuleGuidePanel", MainMenuScenePath);
            RequireNoDescendant(menu.transform, "LogoutButton", MainMenuScenePath);
            ValidateReferences(entry, "savedIdText", "loginButton", "newIdButton",
                "logoutButton", "statusText");
            ValidateRankingReferences(ranking);
            ValidateInputBlocker(entry, MainMenuScenePath);
            ValidateInputBlocker(ranking, MainMenuScenePath);
            ValidateHardRuleGuidePanel(
                menu.GetComponentInChildren<HardRuleGuidePanelController>(true),
                MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "startButton", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "tutorialButton", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "rankingButton", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "setupConfirmButton", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "setupBackButton", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "stage3Button", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "stage4Button", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "stage5Button", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "difficulty1Button", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "difficulty2Button", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "difficulty3Button", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "difficulty4Button", MainMenuScenePath);
            ValidateNoInteractableOverride(entry, "logoutButton", MainMenuScenePath);
        }

        private static void ValidateGameScene()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            Canvas canvas = ValidateCommonScene(scene, GameScenePath);
            if (canvas == null) return;

            Transform safeArea = RequireDirectChild(canvas.transform, "SafeArea", GameScenePath);
            Transform overlayRoot = RequireDirectChild(canvas.transform, "OverlayRoot", GameScenePath);
            Transform popupRoot = RequireDirectChild(canvas.transform, "PopupRoot", GameScenePath);

            GameScreenController game = RequireSingle<GameScreenController>(scene, GameScenePath);
            RankingScreenController ranking = RequireSingle<RankingScreenController>(scene, GameScenePath);
            ResultPopupController result = RequireSingle<ResultPopupController>(scene, GameScenePath);
            GameFlowController flow = RequireSingle<GameFlowController>(scene, GameScenePath);
            RequireSingle<GameTimer>(scene, GameScenePath);
            RequireSingle<HintController>(scene, GameScenePath);

            ValidatePrefabInstance(game, GameScreenPrefabPath, GameScenePath);
            ValidatePrefabInstance(ranking, RankingPrefabPath, GameScenePath);
            ValidatePrefabInstance(result, ResultPopupPrefabPath, GameScenePath);
            RequireParent(game, safeArea, GameScenePath);
            RequireParent(ranking, overlayRoot, GameScenePath);
            RequireParent(result, popupRoot, GameScenePath);
            Require(ranking != null && !ranking.gameObject.activeSelf,
                GameScenePath + "/RankingScreen", "RankingScreen must start inactive.");
            Require(result != null && !result.gameObject.activeSelf,
                GameScenePath + "/ResultPopup", "ResultPopup must start inactive.");

            ValidateReferences(flow, "gameScreen", "rankingScreen", "resultPopup", "gameTimer", "hintController");
            if (flow != null)
            {
                var serializedFlow = new SerializedObject(flow);
                SerializedProperty hardConfig = serializedFlow.FindProperty("hardModeConfig");
                SerializedProperty blindInterval = hardConfig?.FindPropertyRelative(
                    "blindChangeInterval");
                SerializedProperty previewDuration = hardConfig?.FindPropertyRelative(
                    "fullBoardPreviewDuration");
                SerializedProperty baseTime3x3 = hardConfig?.FindPropertyRelative("baseTime3x3");
                SerializedProperty baseTime4x4 = hardConfig?.FindPropertyRelative("baseTime4x4");
                SerializedProperty baseTime5x5 = hardConfig?.FindPropertyRelative("baseTime5x5");
                Require(blindInterval != null
                        && Mathf.Approximately(blindInterval.floatValue, 10f),
                    GameScenePath + "/GameFlowController.hardModeConfig",
                    "Blind targets must rotate every 10 seconds.");
                Require(previewDuration != null
                        && Mathf.Approximately(previewDuration.floatValue, 5f),
                    GameScenePath + "/GameFlowController.hardModeConfig",
                    "Every hard run must begin with a 5-second full-board preview.");
                Require(baseTime3x3 != null && baseTime4x4 != null && baseTime5x5 != null
                        && Mathf.Approximately(baseTime3x3.floatValue, 180f)
                        && Mathf.Approximately(baseTime4x4.floatValue, 300f)
                        && Mathf.Approximately(baseTime5x5.floatValue, 600f),
                    GameScenePath + "/GameFlowController.hardModeConfig",
                    "Base hard limits must be 3x3=3m, 4x4=5m, and 5x5=10m.");
            }
            ValidateReferences(game, "playerIdText", "moveCountText", "elapsedTimeText", "guideText",
                "restartButton", "boardView", "hintStatusText",
                "contextActionButtonText", "contextActionButton", "shuffleButton",
                "mainMenuButton", "hardModeHud", "gameModeText",
                "remainingTimeText", "hardStatusText", "exchangeButton",
                "jumpButton", "specialCancelButton", "specialConfirmButton", "startPerkOverlay",
                "hardDifficultyText", "officialRulesText",
                "rewardBoxInfoPanel",
                "blindRuleButton", "fogRuleButton", "undoRuleButton", "rotationRuleButton",
                "balanceRuleTitleText", "hardSetupSummaryText", "hardSetupConfirmButton",
                "ruleToastText", "balanceGuidePreviewButton",
                "balanceGuideResetButton", "hardRuleGuidePanel",
                "backConfirmationPanel", "backConfirmButton", "backCancelButton");
            RequireDescendant(game.transform, "HardModeHud", GameScenePath);
            RequireDescendant(game.transform, "StartPerkOverlay", GameScenePath);
            RequireDescendant(game.transform, "RewardBoxInfoPanel", GameScenePath);
            RequireNoDescendant(game.transform, "StartBonusInfoButton", GameScenePath);
            RequireDescendant(game.transform, "HardRuleGuidePanel", GameScenePath);
            RequireDescendant(game.transform, "BackConfirmationPanel", GameScenePath);
            RequireNoDescendant(game.transform, "SelectedPerkText", GameScenePath);
            RequireNoDescendant(game.transform, "JumpUsesText", GameScenePath);
            RequireNoDescendant(game.transform, "BlindCountdownText", GameScenePath);
            RequireNoDescendant(game.transform, "RotationCountdownText", GameScenePath);
            RequireNoDescendant(game.transform, "FullBoardPreviewPerkButton", GameScenePath);
            RequireNoDescendant(game.transform, "ExtraTimePerkButton", GameScenePath);
            RequireNoDescendant(game.transform, "JumpChargePerkButton", GameScenePath);
            RequireNoDescendant(game.transform, "RuleGuideButton", GameScenePath);
            RequireNoDescendant(game.transform, "RankingButton", GameScenePath);
            RequireNoDescendant(game.transform, "RewardGuideText", GameScenePath);
            var serializedGameScreen = new SerializedObject(game);
            Button rewardBoxInfo =
                serializedGameScreen.FindProperty("rewardBoxInfoPanel")
                    ?.objectReferenceValue as Button;
            Text rewardBoxText =
                rewardBoxInfo != null
                    ? rewardBoxInfo.GetComponentInChildren<Text>(true)
                    : null;
            Require(rewardBoxInfo != null
                    && !rewardBoxInfo.interactable
                    && rewardBoxText != null
                    && rewardBoxText.text.Contains("노란 선물상자")
                    && rewardBoxText.text.Contains("숫자 교환 1회"),
                GameScenePath + "/RewardBoxInfoPanel",
                "Hard setup must explain the yellow reward box instead of a jump bonus.");
            PuzzleBoardView board = serializedGameScreen.FindProperty("boardView")
                ?.objectReferenceValue as PuzzleBoardView;
            Require(board != null, GameScenePath + "/GameScreenController.boardView",
                "The production gameplay board reference is required.");
            ValidateReferences(board, "boardPanel", "gridLayout", "tilePrefab");
            ValidateRankingReferences(ranking);
            ValidateReferences(result, "titleText", "playerIdText", "moveCountText", "clearTimeText",
                "rankingStatusText", "progressionText", "nextStageButton", "restartButton",
                "rankingButton", "mainMenuButton");
            RequireDescendant(result.transform, "NextStageButton", GameScenePath);
            ValidateInputBlocker(ranking, GameScenePath);
            ValidateInputBlocker(result, GameScenePath);
            ValidateHardRuleGuidePanel(
                game.GetComponentInChildren<HardRuleGuidePanelController>(true),
                GameScenePath);
        }

        private static Canvas ValidateCommonScene(Scene scene, string context)
        {
            List<Canvas> canvases = SceneComponents<Canvas>(scene);
            List<EventSystem> eventSystems = SceneComponents<EventSystem>(scene);
            Require(canvases.Count == 1, context, $"Expected one Canvas, found {canvases.Count}.");
            Require(eventSystems.Count == 1, context, $"Expected one EventSystem, found {eventSystems.Count}.");

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject);
                    Require(missing == 0, context + "/" + child.name,
                        $"GameObject has {missing} missing script(s).");
                }
            }

            foreach (Button button in SceneComponents<Button>(scene))
            {
                Require(button.onClick.GetPersistentEventCount() == 0,
                    context + "/" + button.name,
                    "Inspector OnClick must be empty because listeners are connected in C#.");
            }

            return canvases.Count == 1 ? canvases[0] : null;
        }

        private static void ValidatePrefabAsset(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                return;
            }

            foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(
                    child.gameObject);
                Require(missing == 0, path + "/" + child.name,
                    $"Prefab GameObject has {missing} missing script(s).");
            }

            foreach (Button button in prefab.GetComponentsInChildren<Button>(true))
            {
                Require(button.onClick.GetPersistentEventCount() == 0,
                    path + "/" + button.name,
                    "Prefab Inspector OnClick must be empty because listeners are connected in C#.");
            }

            ValidateKnownPrefabReferences(prefab, path);
        }

        private static void ValidateKnownPrefabReferences(GameObject prefab, string path)
        {
            ValidateReferences(prefab.GetComponentInChildren<MainMenuScreenController>(true),
                "mainMenuContent", "playerIdText", "startButton", "tutorialButton",
                "rankingButton",
                "returnToLoginButton", "gameSetupPanel", "setupConfirmButton", "setupBackButton",
                "stage3Button", "stage4Button",
                "stage5Button", "selectedStageText", "difficulty1Button", "difficulty2Button",
                "difficulty3Button", "difficulty4Button", "selectedDifficultyText",
                "ruleDetailsButton", "hardRuleGuidePanel");
            ValidateReferences(prefab.GetComponentInChildren<GameScreenController>(true),
                "playerIdText", "moveCountText", "elapsedTimeText", "guideText",
                "restartButton", "boardView", "hintStatusText",
                "contextActionButtonText", "contextActionButton", "shuffleButton",
                "mainMenuButton", "hardModeHud", "gameModeText", "remainingTimeText",
                "hardStatusText", "exchangeButton", "jumpButton", "specialCancelButton",
                "specialConfirmButton", "startPerkOverlay", "hardDifficultyText",
                "officialRulesText", "rewardBoxInfoPanel", "blindRuleButton",
                "fogRuleButton", "undoRuleButton", "rotationRuleButton",
                "balanceRuleTitleText", "hardSetupSummaryText", "hardSetupConfirmButton",
                "ruleToastText", "balanceGuidePreviewButton",
                "balanceGuideResetButton", "hardRuleGuidePanel",
                "backConfirmationPanel", "backConfirmButton", "backCancelButton");
            HardRuleGuidePanelController guidePanel =
                prefab.GetComponentInChildren<HardRuleGuidePanelController>(true);
            if (guidePanel != null)
            {
                ValidateHardRuleGuidePanel(guidePanel, path);
            }
            ValidateReferences(prefab.GetComponentInChildren<PlayerEntryPanelController>(true),
                "savedIdText", "loginButton", "newIdButton", "logoutButton", "statusText");
            ValidateRankingReferences(
                prefab.GetComponentInChildren<RankingScreenController>(true));
            ValidateReferences(prefab.GetComponentInChildren<ResultPopupController>(true),
                "titleText", "playerIdText", "moveCountText", "clearTimeText",
                "rankingStatusText", "progressionText", "nextStageButton", "restartButton",
                "rankingButton", "mainMenuButton");
            ValidateReferences(prefab.GetComponentInChildren<PuzzleBoardView>(true),
                "boardPanel", "gridLayout", "tilePrefab");
            TileView tile = prefab.GetComponentInChildren<TileView>(true);
            ValidateReferences(
                tile, "backgroundImage", "numberText", "button",
                "rewardGiftBackground", "tileHighlightImage", "fogOverlay",
                "stateOutline", "undoLockOutline", "tileShadow",
                "stateMarkerText", "undoLockMarkerText");
            ValidateTileNumberText(tile);
            if (path == TilePrefabPath)
            {
                ValidateRewardTileGiftBackground(tile);
            }
            ValidateReferences(prefab.GetComponentInChildren<RankingRowView>(true),
                "background", "currentPlayerOutline", "rankText", "moveCountText",
                "clearTimeText", "playerIdText");
        }

        private static void ValidateVariableBoardSizesAndDataMigration()
        {
            ValidateBoardRules(2);
            foreach (int gridSize in new[] { 3, 4, 5 })
            {
                ValidateBoardRules(gridSize);
            }
            ValidateBoardRules(6);
            ValidateInvalidBoardData();

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject gameScreenPrefab =
                    AssetDatabase.LoadAssetAtPath<GameObject>(GameScreenPrefabPath);
                if (gameScreenPrefab != null)
                {
                    GameObject instance = PrefabUtility.InstantiatePrefab(
                        gameScreenPrefab, previewScene) as GameObject;
                    PuzzleBoardView board = instance != null
                        ? instance.GetComponentInChildren<PuzzleBoardView>(true)
                        : null;
                    Require(board != null, GameScreenPrefabPath,
                        "PuzzleBoardView is required for pool validation.");
                    if (board != null)
                    {
                        RectTransform availableArea = board.transform.parent as RectTransform;
                        if (availableArea != null)
                        {
                            availableArea.SetSizeWithCurrentAnchors(
                                RectTransform.Axis.Horizontal, 600f);
                            availableArea.SetSizeWithCurrentAnchors(
                                RectTransform.Axis.Vertical, 700f);
                        }
                        ValidatePoolState(board, 3, 9, 9);
                        ValidatePoolState(board, 4, 16, 16);
                        ValidatePoolState(board, 5, 25, 25);
                        int revisionBeforeResize = board.LayoutRevision;
                        if (availableArea != null)
                        {
                            availableArea.SetSizeWithCurrentAnchors(
                                RectTransform.Axis.Horizontal, 700f);
                            availableArea.SetSizeWithCurrentAnchors(
                                RectTransform.Axis.Vertical, 600f);
                            Canvas.ForceUpdateCanvases();
                            typeof(PuzzleBoardView)
                                .GetMethod(
                                    "OnRectTransformDimensionsChange",
                                    System.Reflection.BindingFlags.Instance
                                    | System.Reflection.BindingFlags.NonPublic)
                                ?.Invoke(board, null);
                            Require(board.LayoutRevision > revisionBeforeResize
                                    && Mathf.Abs(board.LastAvailableAreaSize.x - 700f) < 0.1f
                                    && Mathf.Abs(board.LastAvailableAreaSize.y - 600f) < 0.1f,
                                "PuzzleBoardView/parent-resize",
                                "A 600x700 to 700x600 parent resize must recalculate layout.");
                        }
                        ValidatePoolState(board, 3, 25, 9);
                        Require(!board.Initialize(2) && !board.Initialize(6),
                            "PuzzleBoardView/product-policy",
                            "The product UI must reject 2x2 and 6x6 grids.");
                    }
                }

                GameObject hintObject = new GameObject("HintValidation");
                SceneManager.MoveGameObjectToScene(hintObject, previewScene);
                HintController hintController = hintObject.AddComponent<HintController>();
                PuzzleHint solvedHint = hintController.RequestHint(
                    PuzzleGenerator.CreateSolved(3), 3);
                Require(solvedHint.Status == PuzzleHintStatus.Solved
                        && hintController.UsedAssist,
                    "HintController/3x3-solved",
                    "A solved 3x3 hint request must mark UsedAssist.");
                hintController.ResetAssist();
                PuzzleHint successfulHint = hintController.RequestHint(
                    new PuzzleGenerator().Generate(3, 20), 3);
                Require(successfulHint.Status == PuzzleHintStatus.Success
                        && hintController.UsedAssist,
                    "HintController/3x3-success",
                    "A provided 3x3 hint must mark UsedAssist.");
                hintController.ResetAssist();
                PuzzleHint unsupported = hintController.RequestHint(
                    PuzzleGenerator.CreateSolved(4), 4);
                Require(unsupported.Status == PuzzleHintStatus.Unsupported,
                    "HintController/4x4", "4x4 hint must report Unsupported.");
                Require(!hintController.UsedAssist,
                    "HintController/4x4", "Unsupported hints must not mark UsedAssist.");
                PuzzleHint unsupportedFive = hintController.RequestHint(
                    PuzzleGenerator.CreateSolved(5), 5);
                Require(unsupportedFive.Status == PuzzleHintStatus.Unsupported
                        && !hintController.UsedAssist,
                    "HintController/5x5",
                    "5x5 hints must be Unsupported without marking UsedAssist.");

                GameRecord legacyRecord = new GameRecord
                {
                    schemaVersion = 0,
                    stageNumber = 0,
                    gridSize = 0,
                    playerId = "12345678"
                };
                bool migrated = GameRecordRepository.NormalizeRecordForCurrentSchema(
                    legacyRecord);
                Require(migrated
                        && legacyRecord.schemaVersion == GameRecord.CurrentSchemaVersion
                        && legacyRecord.stageNumber == 1
                        && legacyRecord.gridSize == 3,
                    "GameRecord migration",
                    "Legacy records must migrate to schema 2, stage 1, and grid 3.");

                List<GameRecord> rankingInput = new List<GameRecord>
                {
                    NewRecord("11111111", 1, 3, 30, 20f),
                    NewRecord("11111111", 1, 3, 25, 30f),
                    NewRecord("22222222", 1, 3, 25, 25f),
                    NewRecord("33333333", 2, 4, 1, 1f),
                    NewRecord("44444444", 3, 5, 2, 2f)
                };
                List<GameRecord> moveRanking =
                    RankingScreenController.SelectBestRecordsForStage(
                        rankingInput, 1, 3, false);
                List<GameRecord> timeRanking =
                    RankingScreenController.SelectBestRecordsForStage(
                        rankingInput, 1, 3, true);
                Require(moveRanking.Count == 2
                        && moveRanking[0].playerId == "22222222"
                        && moveRanking[1].playerId == "11111111",
                    "Ranking move filter",
                    "Stage filtering, per-ID best selection, or move sorting is invalid.");
                Require(timeRanking.Count == 2
                        && timeRanking[0].playerId == "11111111"
                        && timeRanking[1].playerId == "22222222",
                    "Ranking time filter",
                    "Stage filtering, per-ID best selection, or time sorting is invalid.");
                List<GameRecord> stageTwoRanking =
                    RankingScreenController.SelectBestRecordsForStage(
                        rankingInput, 2, 4, false);
                List<GameRecord> stageThreeRanking =
                    RankingScreenController.SelectBestRecordsForStage(
                        rankingInput, 3, 5, false);
                Require(stageTwoRanking.Count == 1
                        && stageTwoRanking[0].playerId == "33333333"
                        && stageThreeRanking.Count == 1
                        && stageThreeRanking[0].playerId == "44444444",
                    "Ranking stage separation",
                    "3x3, 4x4, and 5x5 records must remain separated.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void ValidateBoardRules(int gridSize)
        {
            int cellCount = PuzzleGridDimensions.GetCellCount(gridSize);
            int[] solved = PuzzleGenerator.CreateSolved(gridSize);
            PuzzleBoardModel model = new PuzzleBoardModel();
            model.Load(gridSize, solved);

            Require(model.GridSize == gridSize && model.CellCount == cellCount,
                $"PuzzleBoardModel/{gridSize}x{gridSize}",
                $"Expected {cellCount} cells for grid size {gridSize}.");
            Require(model.IsSolved(), $"PuzzleBoardModel/{gridSize}x{gridSize}",
                "The canonical solved board must be recognized as solved.");

            int leftOfGoalEmpty = cellCount - 2;
            bool movedFromSolved = model.TryMove(leftOfGoalEmpty);
            Require(movedFromSolved && model.EmptyIndex == leftOfGoalEmpty && !model.IsSolved(),
                $"PuzzleBoardModel/{gridSize}x{gridSize}/move",
                "A legal move must update the empty index and make the board unsolved.");
            bool restoredSolved = model.TryMove(cellCount - 1);
            Require(restoredSolved && model.EmptyIndex == cellCount - 1 && model.IsSolved(),
                $"PuzzleBoardModel/{gridSize}x{gridSize}/restore",
                "Reversing the legal move must restore the solved board.");

            int[] edgeBoard = (int[])solved.Clone();
            SwapCells(edgeBoard, gridSize, cellCount - 1);
            model.Load(gridSize, edgeBoard);
            Require(!model.IsAdjacentToEmpty(gridSize - 1),
                $"PuzzleBoardModel/{gridSize}x{gridSize}/row-wrap",
                "The previous row's last cell must not connect to the next row's first cell.");
            bool requiredNeighborsValid = model.IsAdjacentToEmpty(0)
                                          && model.IsAdjacentToEmpty(gridSize + 1);
            if (gridSize > 2)
            {
                requiredNeighborsValid &= model.IsAdjacentToEmpty(gridSize * 2);
            }
            Require(requiredNeighborsValid,
                $"PuzzleBoardModel/{gridSize}x{gridSize}/neighbors",
                "Up, right, and down neighbors of a first-column empty cell must be valid.");
            Require(model.TryMove(gridSize + 1) && model.EmptyIndex == gridSize + 1,
                $"PuzzleBoardModel/{gridSize}x{gridSize}/empty-index",
                "A legal edge move must update the empty index to the moved tile's cell.");

            PuzzleGenerator generator = new PuzzleGenerator();
            bool generatedBoardsValid = true;
            string generationFailure = string.Empty;
            for (int sample = 0; sample < 8; sample++)
            {
                try
                {
                    int[] generated = generator.Generate(gridSize, cellCount * 2);
                    model.Load(gridSize, generated);
                    if (generated.Length != cellCount || model.IsSolved())
                    {
                        generatedBoardsValid = false;
                        generationFailure = "Generated board length is wrong or board is still solved.";
                        break;
                    }
                }
                catch (Exception exception)
                {
                    generatedBoardsValid = false;
                    generationFailure = exception.Message;
                    break;
                }
            }
            Require(generatedBoardsValid,
                $"PuzzleGenerator/{gridSize}x{gridSize}", generationFailure);
        }

        private static void ValidateInvalidBoardData()
        {
            PuzzleBoardModel model = new PuzzleBoardModel();
            int[] solved = PuzzleGenerator.CreateSolved(3);

            bool wrongLengthRejected = false;
            try
            {
                model.Load(3, new int[solved.Length - 1]);
            }
            catch (ArgumentException)
            {
                wrongLengthRejected = true;
            }

            int[] duplicate = (int[])solved.Clone();
            duplicate[0] = duplicate[1];
            bool duplicateRejected = false;
            try
            {
                model.Load(3, duplicate);
            }
            catch (ArgumentException)
            {
                duplicateRejected = true;
            }

            int[] outOfRange = (int[])solved.Clone();
            outOfRange[0] = solved.Length;
            bool outOfRangeRejected = false;
            try
            {
                model.Load(3, outOfRange);
            }
            catch (ArgumentException)
            {
                outOfRangeRejected = true;
            }

            Require(wrongLengthRejected && duplicateRejected && outOfRangeRejected,
                "PuzzleBoardModel/input-validation",
                "Wrong-length, duplicate, and out-of-range board data must be rejected.");

            bool dimensionsRejectOne = false;
            bool modelRejectsOne = false;
            bool generatorRejectsOne = false;
            try
            {
                PuzzleGridDimensions.GetCellCount(1);
            }
            catch (ArgumentOutOfRangeException)
            {
                dimensionsRejectOne = true;
            }
            try
            {
                model.Load(1, new[] { 0 });
            }
            catch (ArgumentOutOfRangeException)
            {
                modelRejectsOne = true;
            }
            try
            {
                new PuzzleGenerator().Generate(1, 10);
            }
            catch (ArgumentOutOfRangeException)
            {
                generatorRejectsOne = true;
            }
            Require(dimensionsRejectOne && modelRejectsOne && generatorRejectsOne,
                "Puzzle core/minimum-size",
                "The pure puzzle core must reject a logical grid size of 1.");
        }

        private static void ValidateStageSelectionAndSnapshot()
        {
            ValidateStageSelectionPresentation();
            ValidateHardSetupPresentation();
            ValidateResultProgressionPresentation();
            StageSelectionSession.Clear();
            RuntimeStageConfig defaultStage = StageCatalog.DefaultStage;
            Require(StageCatalog.Count == 3
                    && defaultStage.StageNumber == 1
                    && defaultStage.GridSize == 3
                    && defaultStage.ShuffleMoveCount == 20,
                "StageCatalog/default",
                "The default preset must be Stage 1, 3x3, with 20 shuffle moves.");

            bool selectedThree = StageSelectionSession.TrySelectGridSize(3);
            RuntimeStageConfig stageThree = StageSelectionSession.Current;
            bool selectedFour = StageSelectionSession.TrySelectGridSize(4);
            RuntimeStageConfig stageFour = StageSelectionSession.Current;
            bool selectedFive = StageSelectionSession.TrySelectGridSize(5);
            RuntimeStageConfig stageFive = StageSelectionSession.Current;
            Require(selectedThree
                    && stageThree.StageNumber == 1
                    && stageThree.ShuffleMoveCount == 20
                    && selectedFour
                    && stageFour.StageNumber == 2
                    && stageFour.GridSize == 4
                    && stageFour.ShuffleMoveCount == 60
                    && selectedFive
                    && stageFive.StageNumber == 3
                    && stageFive.GridSize == 5
                    && stageFive.ShuffleMoveCount == 100,
                "StageSelectionSession/presets",
                "3x3, 4x4, and 5x5 selections must resolve to their catalog presets.");

            bool progressionIsOrdered = StageCatalog.TryGetNextStage(
                                            stageThree, out RuntimeStageConfig afterThree)
                                        && afterThree.Equals(stageFour)
                                        && StageCatalog.TryGetNextStage(
                                            stageFour, out RuntimeStageConfig afterFour)
                                        && afterFour.Equals(stageFive)
                                        && !StageCatalog.TryGetNextStage(stageFive, out _);
            Require(progressionIsOrdered,
                "StageCatalog/progression",
                "Stage progression must be 3x3 to 4x4 to 5x5, with no stage after 5x5.");

            bool rejectsUnsupported = !StageSelectionSession.TrySelectGridSize(2)
                                      && !StageSelectionSession.TrySelectGridSize(6)
                                      && StageSelectionSession.Current.Equals(stageFive);
            Require(rejectsUnsupported,
                "StageSelectionSession/product-policy",
                "Unsupported sizes must not replace the current selection.");

            StageSelectionSession.Clear();
            StageConfig mutableFallback = JsonUtility.FromJson<StageConfig>(
                "{\"stageNumber\":2,\"gridSize\":4,\"shuffleMoveCount\":60}");
            RuntimeStageConfig fallbackSnapshot =
                GameFlowController.ResolveStageSnapshot(mutableFallback);
            JsonUtility.FromJsonOverwrite(
                "{\"stageNumber\":3,\"gridSize\":5,\"shuffleMoveCount\":100}",
                mutableFallback);
            Require(fallbackSnapshot.StageNumber == 2
                    && fallbackSnapshot.GridSize == 4
                    && fallbackSnapshot.ShuffleMoveCount == 60,
                "GameFlowController/fallback-snapshot",
                "Changing serialized fallback data after capture must not mutate the snapshot.");

            StageSelectionSession.TrySelectGridSize(5);
            RuntimeStageConfig selectedSnapshot =
                GameFlowController.ResolveStageSnapshot(mutableFallback);
            Require(selectedSnapshot.Equals(StageCatalog.GetAt(2)),
                "GameFlowController/selected-snapshot",
                "A runtime selection must override serialized fallback data.");

            StageSelectionSession.Clear();
            RuntimeStageConfig directSceneFallback =
                GameFlowController.ResolveStageSnapshot(new StageConfig());
            Require(directSceneFallback.Equals(StageCatalog.DefaultStage),
                "GameFlowController/direct-scene-fallback",
                "Direct GameScene entry without a selection must use the serialized 3x3 fallback.");
            StageSelectionSession.Clear();
        }

        private static void ValidateStageSelectionPresentation()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    MainMenuPrefabPath);
                GameObject instance = prefab != null
                    ? PrefabUtility.InstantiatePrefab(prefab, previewScene) as GameObject
                    : null;
                MainMenuScreenController screen = instance != null
                    ? instance.GetComponent<MainMenuScreenController>()
                    : null;
                Require(screen != null,
                    "MainMenuScreen/stage-presentation",
                    "MainMenuScreenController is required for stage presentation validation.");
                if (screen == null)
                {
                    return;
                }

                SerializedObject serializedScreen = new SerializedObject(screen);
                Text selectedText = serializedScreen.FindProperty("selectedStageText")
                    ?.objectReferenceValue as Text;
                Button stage3 = serializedScreen.FindProperty("stage3Button")
                    ?.objectReferenceValue as Button;
                Button stage4 = serializedScreen.FindProperty("stage4Button")
                    ?.objectReferenceValue as Button;
                Button stage5 = serializedScreen.FindProperty("stage5Button")
                    ?.objectReferenceValue as Button;
                Text selectedDifficulty = serializedScreen.FindProperty("selectedDifficultyText")
                    ?.objectReferenceValue as Text;
                Button difficulty1 = serializedScreen.FindProperty("difficulty1Button")
                    ?.objectReferenceValue as Button;
                Button difficulty2 = serializedScreen.FindProperty("difficulty2Button")
                    ?.objectReferenceValue as Button;
                Button difficulty3 = serializedScreen.FindProperty("difficulty3Button")
                    ?.objectReferenceValue as Button;
                Button difficulty4 = serializedScreen.FindProperty("difficulty4Button")
                    ?.objectReferenceValue as Button;
                Button start = serializedScreen.FindProperty("startButton")
                    ?.objectReferenceValue as Button;
                Button ranking = serializedScreen.FindProperty("rankingButton")
                    ?.objectReferenceValue as Button;
                Button tutorial = serializedScreen.FindProperty("tutorialButton")
                    ?.objectReferenceValue as Button;
                GameObject setupPanel = serializedScreen.FindProperty("gameSetupPanel")
                    ?.objectReferenceValue as GameObject;
                Button setupConfirm = serializedScreen.FindProperty("setupConfirmButton")
                    ?.objectReferenceValue as Button;
                Button setupBack = serializedScreen.FindProperty("setupBackButton")
                    ?.objectReferenceValue as Button;
                Button ruleDetails = serializedScreen.FindProperty("ruleDetailsButton")
                    ?.objectReferenceValue as Button;
                string difficulty1Label = difficulty1 != null
                    ? difficulty1.GetComponentInChildren<Text>(true)?.text
                    : null;
                string difficulty2Label = difficulty2 != null
                    ? difficulty2.GetComponentInChildren<Text>(true)?.text
                    : null;
                string difficulty3Label = difficulty3 != null
                    ? difficulty3.GetComponentInChildren<Text>(true)?.text
                    : null;
                string difficulty4Label = difficulty4 != null
                    ? difficulty4.GetComponentInChildren<Text>(true)?.text
                    : null;
                Require(difficulty1Label?.Contains("일반") == true
                        && difficulty2Label?.Contains("기억") == true
                        && difficulty3Label?.Contains("탐색") == true
                        && difficulty4Label?.Contains("혼란") == true
                        && !difficulty1Label.Contains("준비 중")
                        && !difficulty2Label.Contains("준비 중")
                        && !difficulty3Label.Contains("준비 중")
                        && !difficulty4Label.Contains("준비 중"),
                    "MainMenuScreen/difficulty-labels",
                    "All four difficulty buttons must use their official labels.");
                screen.SetSelectedStage(StageCatalog.GetAt(1));
                bool fourSelected = selectedText != null
                                    && selectedText.text.Contains("4×4")
                                    && HasDistinctSelectionVisual(stage4, stage3);
                screen.SetSelectedStage(StageCatalog.GetAt(2));
                bool fiveSelected = selectedText != null
                                    && selectedText.text.Contains("5×5")
                                    && HasDistinctSelectionVisual(stage5, stage4);
                Require(fourSelected && fiveSelected,
                    "MainMenuScreen/stage-presentation",
                    "The selected stage text and button treatment must visibly follow selection.");

                screen.SetContentVisible(true);
                bool startsOnMainMenu = setupPanel != null
                                        && !setupPanel.activeSelf
                                        && start != null && start.interactable
                                        && ranking != null && ranking.interactable
                                        && tutorial != null && tutorial.interactable;
                screen.ShowGameSetup(true);
                bool opensSeparateSetup = setupPanel != null
                                          && setupPanel.activeSelf
                                          && setupBack != null && setupBack.interactable
                                          && start != null && !start.interactable
                                          && ranking != null && !ranking.interactable
                                          && tutorial != null && !tutorial.interactable;
                screen.SetSelectedDifficulty(GameDifficulty.Difficulty3);
                bool thirdIsImplemented = selectedDifficulty != null
                                          && selectedDifficulty.text.Contains("난이도 3")
                                          && selectedDifficulty.text.Contains("탐색")
                                          && !selectedDifficulty.text.Contains("준비 중")
                                          && HasDistinctSelectionVisual(
                                              difficulty3, difficulty1)
                                           && setupConfirm != null
                                           && setupConfirm.interactable
                                           && ruleDetails != null
                                           && ruleDetails.gameObject.activeSelf
                                           && ruleDetails.interactable;
                screen.SetSelectedDifficulty(GameDifficulty.Difficulty2);
                bool secondIsImplemented = selectedDifficulty != null
                                           && selectedDifficulty.text.Contains("난이도 2")
                                           && !selectedDifficulty.text.Contains("준비 중")
                                           && HasDistinctSelectionVisual(
                                               difficulty2, difficulty4)
                                           && setupConfirm != null
                                           && setupConfirm.interactable;
                screen.SetSelectedDifficulty(GameDifficulty.Difficulty1);
                bool normalShowsTutorial = ruleDetails != null
                                           && ruleDetails.gameObject.activeSelf
                                           && ruleDetails.interactable;
                screen.ShowGameSetup(false);
                bool returnsToMainMenu = setupPanel != null
                                         && !setupPanel.activeSelf
                                         && start != null && start.interactable
                                         && ranking != null && ranking.interactable
                                         && tutorial != null && tutorial.interactable;
                Require(startsOnMainMenu && opensSeparateSetup
                                         && thirdIsImplemented && secondIsImplemented
                                         && normalShowsTutorial && returnsToMainMenu,
                    "MainMenuScreen/difficulty-presentation",
                    "Start must open a separate setup screen; four difficulty slots must "
                    + "highlight selection and allow every official preset to start.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void ValidateHardSetupPresentation()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    GameScreenPrefabPath);
                GameObject instance = prefab != null
                    ? PrefabUtility.InstantiatePrefab(prefab, previewScene) as GameObject
                    : null;
                GameScreenController screen = instance != null
                    ? instance.GetComponent<GameScreenController>()
                    : null;
                Require(screen != null,
                    "GameScreen/hard-setup-presentation",
                    "GameScreenController is required for hard setup validation.");
                if (screen == null) return;

                SerializedObject serialized = new SerializedObject(screen);
                SerializedProperty balanceFlag = serialized.FindProperty("enableBalanceTestUi");
                Text difficultyText = serialized.FindProperty("hardDifficultyText")
                    ?.objectReferenceValue as Text;
                Text rulesText = serialized.FindProperty("officialRulesText")
                    ?.objectReferenceValue as Text;
                Button blind = serialized.FindProperty("blindRuleButton")
                    ?.objectReferenceValue as Button;
                Button fog = serialized.FindProperty("fogRuleButton")
                    ?.objectReferenceValue as Button;
                Button undo = serialized.FindProperty("undoRuleButton")
                    ?.objectReferenceValue as Button;
                Button rotation = serialized.FindProperty("rotationRuleButton")
                    ?.objectReferenceValue as Button;
                Text balanceTitle = serialized.FindProperty("balanceRuleTitleText")
                    ?.objectReferenceValue as Text;
                Button guidePreview = serialized.FindProperty("balanceGuidePreviewButton")
                    ?.objectReferenceValue as Button;
                Button guideReset = serialized.FindProperty("balanceGuideResetButton")
                    ?.objectReferenceValue as Button;
                Button contextAction = serialized.FindProperty("contextActionButton")
                    ?.objectReferenceValue as Button;
                Text contextActionText = serialized.FindProperty("contextActionButtonText")
                    ?.objectReferenceValue as Text;

                bool initializedThree = screen.Initialize("12345678", 3);
                screen.SetGameDifficulty(GameDifficulty.Difficulty1);
                screen.SetRuleGuideButtonState(false, false);
                bool normalThreeShowsHint = initializedThree
                                            && contextAction != null
                                            && contextAction.gameObject.activeSelf
                                            && contextAction.interactable
                                            && contextActionText != null
                                            && contextActionText.text.Contains("힌트");
                bool initializedFour = screen.Initialize("12345678", 4);
                screen.SetGameDifficulty(GameDifficulty.Difficulty1);
                screen.SetRuleGuideButtonState(true, true);
                bool normalFourUsesRuleAction = initializedFour
                                                && contextAction != null
                                                && contextAction.gameObject.activeSelf
                                                && contextAction.interactable
                                                && contextActionText != null
                                                && contextActionText.text.Contains("규칙");
                screen.SetGameDifficulty(GameDifficulty.Difficulty3);
                screen.SetRuleGuideButtonState(true, true);
                screen.SetHardHud(120f);
                bool hardUsesHintSlotForRules = contextAction != null
                                                && contextAction.gameObject.activeSelf
                                                && contextAction.interactable
                                                && contextActionText != null
                                                && contextActionText.text.Contains("규칙");
                Require(normalThreeShowsHint
                        && normalFourUsesRuleAction
                        && hardUsesHintSlotForRules,
                    "GameScreen/context-action-and-compact-hud",
                    "3x3 Normal must keep Hint while 4x4+ Normal and every Hard "
                    + "must reuse the right-side slot for Rules.");

                if (balanceFlag != null)
                {
                    balanceFlag.boolValue = false;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                HardRuleModifier official = GameDifficultyCatalog.GetOfficialHardRules(
                    GameDifficulty.Difficulty3);
                screen.ConfigureHardSetup(GameDifficulty.Difficulty3, official);
                bool officialReadOnly = difficultyText != null
                                        && difficultyText.text.Contains("탐색")
                                        && rulesText != null
                                        && rulesText.text.Contains("자동 적용 규칙")
                                        && blind != null && !blind.gameObject.activeSelf
                                        && fog != null && !fog.gameObject.activeSelf
                                        && undo != null && !undo.gameObject.activeSelf
                                        && rotation != null && !rotation.gameObject.activeSelf
                                        && balanceTitle != null
                                        && !balanceTitle.gameObject.activeSelf
                                        && guidePreview != null && !guidePreview.gameObject.activeSelf
                                        && guideReset != null && !guideReset.gameObject.activeSelf;

                if (balanceFlag != null)
                {
                    balanceFlag.boolValue = true;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                screen.ConfigureHardSetup(GameDifficulty.Difficulty3, official);
                bool balanceVisibleInEditor = blind != null && blind.gameObject.activeSelf
                                              && fog != null && fog.gameObject.activeSelf
                                              && undo != null && undo.gameObject.activeSelf
                                               && rotation != null && rotation.gameObject.activeSelf
                                               && balanceTitle != null
                                               && balanceTitle.gameObject.activeSelf
                                               && guidePreview != null && guidePreview.gameObject.activeSelf
                                               && guideReset != null && guideReset.gameObject.activeSelf;
                Require(officialReadOnly && balanceVisibleInEditor,
                    "GameScreen/hard-setup-presentation",
                    "Official rules must be read-only; balance toggles may appear only "
                    + "when the developer flag is enabled in Editor/Development builds.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void ValidateResultProgressionPresentation()
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    ResultPopupPrefabPath);
                GameObject instance = prefab != null
                    ? PrefabUtility.InstantiatePrefab(prefab, previewScene) as GameObject
                    : null;
                ResultPopupController popup = instance != null
                    ? instance.GetComponent<ResultPopupController>()
                    : null;
                Require(popup != null,
                    "ResultPopup/stage-progression",
                    "ResultPopupController is required for progression validation.");
                if (popup == null)
                {
                    return;
                }

                SerializedObject serializedPopup = new SerializedObject(popup);
                Text progressionText = serializedPopup.FindProperty("progressionText")
                    ?.objectReferenceValue as Text;
                Button nextStageButton = serializedPopup.FindProperty("nextStageButton")
                    ?.objectReferenceValue as Button;
                GameRecord record = NewRecord("12345678", 1, 3, 10, 12f);

                popup.Show(record, true, StageCatalog.GetAt(0));
                Text nextStageLabel = nextStageButton != null
                    ? nextStageButton.GetComponentInChildren<Text>(true)
                    : null;
                bool offersFour = progressionText != null
                                  && progressionText.text.Contains("4×4")
                                  && nextStageButton != null
                                  && nextStageButton.gameObject.activeSelf
                                  && nextStageLabel != null
                                  && nextStageLabel.text.Contains("4×4");

                popup.Show(record, true, StageCatalog.GetAt(2));
                bool completesAtFive = progressionText != null
                                       && progressionText.text.Contains("모든")
                                       && nextStageButton != null
                                       && !nextStageButton.gameObject.activeSelf;
                Require(offersFour && completesAtFive,
                    "ResultPopup/stage-progression",
                    "Result popup must offer 4x4 after 3x3 and hide progression after 5x5.");
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static void SwapCells(int[] board, int first, int second)
        {
            int value = board[first];
            board[first] = board[second];
            board[second] = value;
        }

        private static GameRecord NewRecord(
            string playerId,
            int stageNumber,
            int gridSize,
            int moveCount,
            float clearTime)
        {
            return new GameRecord
            {
                schemaVersion = GameRecord.CurrentSchemaVersion,
                playerId = playerId,
                stageNumber = stageNumber,
                gridSize = gridSize,
                moveCount = moveCount,
                clearTime = clearTime
            };
        }

        private static void ValidatePoolState(
            PuzzleBoardView board,
            int gridSize,
            int expectedTotal,
            int expectedActive)
        {
            bool initialized = board.Initialize(gridSize);
            board.Refresh(PuzzleGenerator.CreateSolved(gridSize), true);
            TileView[] tileViews = board.GetComponentsInChildren<TileView>(true);
            int activeCount = 0;
            foreach (TileView tile in tileViews)
            {
                if (tile.gameObject.activeSelf)
                {
                    activeCount++;
                }
            }

            Require(initialized && tileViews.Length == expectedTotal
                                && activeCount == expectedActive,
                $"PuzzleBoardView pool/{gridSize}x{gridSize}",
                $"Expected total/active {expectedTotal}/{expectedActive}, "
                + $"found {tileViews.Length}/{activeCount}.");

            GridLayoutGroup layout = board.GetComponent<GridLayoutGroup>();
            RectTransform boardRect = board.GetComponent<RectTransform>();
            Require(layout != null
                    && layout.constraint == GridLayoutGroup.Constraint.FixedColumnCount
                    && layout.constraintCount == gridSize
                    && layout.startCorner == GridLayoutGroup.Corner.UpperLeft
                    && layout.startAxis == GridLayoutGroup.Axis.Horizontal
                    && layout.childAlignment == TextAnchor.MiddleCenter,
                $"PuzzleBoardView layout/{gridSize}x{gridSize}",
                "GridLayoutGroup must use fixed columns, upper-left/horizontal order, "
                + "middle-center alignment, and the current grid size.");
            if (layout == null || boardRect == null)
            {
                return;
            }

            float usedWidth = layout.padding.horizontal
                              + (layout.cellSize.x * gridSize)
                              + (layout.spacing.x * (gridSize - 1));
            float usedHeight = layout.padding.vertical
                               + (layout.cellSize.y * gridSize)
                               + (layout.spacing.y * (gridSize - 1));
            bool squarePositiveCells = layout.cellSize.x > 0f
                                       && Mathf.Abs(layout.cellSize.x - layout.cellSize.y) < 0.01f;
            bool fitsBoard = usedWidth <= boardRect.rect.width + 0.05f
                             && usedHeight <= boardRect.rect.height + 0.05f;
            RectTransform availableArea = boardRect.parent as RectTransform;
            bool fitsAvailableArea = availableArea == null
                                     || availableArea.rect.width <= 0f
                                     || availableArea.rect.height <= 0f
                                     || (boardRect.rect.width <= availableArea.rect.width + 0.05f
                                         && boardRect.rect.height <= availableArea.rect.height + 0.05f);
            Require(squarePositiveCells && fitsBoard && fitsAvailableArea,
                $"PuzzleBoardView bounds/{gridSize}x{gridSize}",
                $"Square cells must fit the board rect. Used {usedWidth:0.##}x{usedHeight:0.##}, "
                + $"rect {boardRect.rect.width:0.##}x{boardRect.rect.height:0.##}.");
        }

        private static void ValidateTileNumberText(TileView tile)
        {
            if (tile == null)
            {
                return;
            }

            SerializedObject serializedTile = new SerializedObject(tile);
            Text numberText = serializedTile.FindProperty("numberText")
                ?.objectReferenceValue as Text;
            Require(numberText != null
                    && numberText.resizeTextForBestFit
                    && numberText.resizeTextMinSize > 0
                    && numberText.resizeTextMaxSize >= 24,
                tile.name + "/numberText",
                "Tile numbers must use Legacy Text Best Fit for two-digit 5x5 values.");
        }

        private static void ValidateRewardTileGiftBackground(TileView tile)
        {
            if (tile == null)
            {
                return;
            }

            var serializedTile = new SerializedObject(tile);
            GameObject giftBackground =
                serializedTile.FindProperty("rewardGiftBackground")
                    ?.objectReferenceValue as GameObject;
            Image[] giftShapes = giftBackground != null
                ? giftBackground.GetComponentsInChildren<Image>(true)
                : Array.Empty<Image>();
            bool shapesDoNotBlockInput = true;
            for (int index = 0; index < giftShapes.Length; index++)
            {
                shapesDoNotBlockInput &= !giftShapes[index].raycastTarget;
            }
            Require(giftBackground != null
                    && !giftBackground.activeSelf
                    && giftShapes.Length >= 5
                    && shapesDoNotBlockInput
                    && tile.GetComponent<Outline>() != null,
                TilePrefabPath + "/rewardGiftBackground",
                "Reward tile must use a non-blocking gift-box background, "
                + "stay hidden by default, and support a brass state outline.");
            if (giftBackground == null)
            {
                return;
            }

            GameObject instance = UnityEngine.Object.Instantiate(tile.gameObject);
            try
            {
                TileView instanceTile = instance.GetComponent<TileView>();
                var instanceSerialized = new SerializedObject(instanceTile);
                GameObject instanceGift =
                    instanceSerialized.FindProperty("rewardGiftBackground")
                        ?.objectReferenceValue as GameObject;
                Image instanceBackground =
                    instanceSerialized.FindProperty("backgroundImage")
                        ?.objectReferenceValue as Image;
                Text instanceNumber =
                    instanceSerialized.FindProperty("numberText")
                        ?.objectReferenceValue as Text;
                Outline instanceOutline =
                    instanceSerialized.FindProperty("stateOutline")
                        ?.objectReferenceValue as Outline;
                Text instanceMarker =
                    instanceSerialized.FindProperty("stateMarkerText")
                        ?.objectReferenceValue as Text;
                typeof(TileView).GetMethod(
                    "Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(instanceTile, null);
                instanceTile.SetPresentation(
                    11,
                    new TilePresentationState(
                        true, false, true, rewardHighlighted: true));
                Require(instanceGift != null
                        && instanceGift.activeSelf
                        && instanceBackground != null
                        && ColorsApproximatelyEqual(
                            instanceBackground.color,
                            PuzzleUiTheme.DefaultTile)
                        && instanceNumber != null
                        && instanceNumber.text == "11"
                        && instanceMarker != null
                        && instanceMarker.gameObject.activeSelf
                        && instanceMarker.text.Contains("↔")
                        && instanceOutline != null
                        && ColorsApproximatelyEqual(
                            instanceOutline.effectColor,
                            PuzzleUiTheme.DefaultReward),
                    TilePrefabPath + "/rewardGiftBackground/reward",
                    "Reward presentation must retain the wooden tile and plain "
                    + "number while showing a brass outline, gift, and marker.");
                instanceTile.SetPresentation(
                    11, TilePresentationState.Normal(true));
                Require(instanceGift != null && !instanceGift.activeSelf,
                    TilePrefabPath + "/rewardGiftBackground/normal",
                    "Normal presentation must hide the gift background.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void ValidateRankingReferences(RankingScreenController ranking)
        {
            ValidateReferences(ranking, "currentPlayerIdText", "moveSortButton", "timeSortButton",
                "content", "rankingRowPrefab", "emptyMessageText", "backButton");
        }

        private static void ValidateInputBlocker(Component controller, string context)
        {
            if (controller == null) return;
            Graphic graphic = controller.GetComponent<Graphic>();
            RectTransform rect = controller.GetComponent<RectTransform>();
            Require(graphic != null && graphic.raycastTarget,
                context + "/" + controller.name,
                "Full-screen root Graphic must block raycasts.");
            Require(rect != null && rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one,
                context + "/" + controller.name,
                "Overlay or popup root must be stretched to the full parent rect.");
        }

        private static void ValidateHardRuleGuidePanel(
            HardRuleGuidePanelController panel,
            string context)
        {
            Require(panel != null, context + "/HardRuleGuidePanel",
                "HardRuleGuidePanelController is required.");
            if (panel == null) return;

            ValidateReferences(panel, "titleText", "difficultyText", "bodyText",
                "scrollRect", "acknowledgeButton", "closeButton",
                "ruleListPage", "basicMoveButton", "blindRuleButton", "fogRuleButton",
                "undoRuleButton", "rotationRuleButton", "rewardTileButton",
                "exchangeAbilityButton", "jumpAbilityButton", "fullTutorialButton",
                "basicTabButton", "hardRulesTabButton", "rewardsTabButton",
                "tutorialExitButton", "ruleDetailPage",
                "demoController", "backToRuleListButton");
            ValidateInputBlocker(panel, context + "/HardRuleGuidePanel");
            var serialized = new SerializedObject(panel);
            ScrollRect scroll = serialized.FindProperty("scrollRect")
                ?.objectReferenceValue as ScrollRect;
            Require(scroll != null && scroll.vertical && !scroll.horizontal
                    && scroll.viewport != null && scroll.content != null,
                context + "/HardRuleGuidePanel/ScrollRect",
                "Guide content must use a connected vertical ScrollRect.");

            HardRuleGuideDemoController demo = serialized.FindProperty("demoController")
                ?.objectReferenceValue as HardRuleGuideDemoController;
            ValidateReferences(
                demo,
                "boardView",
                "captionText",
                "exchangeActionButton",
                "jumpActionButton");
            if (demo != null)
            {
                var demoSerialized = new SerializedObject(demo);
                PuzzleBoardView demoBoard = demoSerialized.FindProperty("boardView")
                    ?.objectReferenceValue as PuzzleBoardView;
                ValidateReferences(demoBoard, "boardPanel", "gridLayout", "tilePrefab");
            }
        }

        private static void ValidatePrefabInstance(Component component, string expectedPath, string context)
        {
            if (component == null) return;
            string actualPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(component);
            Require(actualPath == expectedPath, context + "/" + component.name,
                $"Expected connected Prefab instance '{expectedPath}', found '{actualPath}'.");
        }

        private static void ValidateReferences(UnityEngine.Object target, params string[] propertyNames)
        {
            if (target == null) return;
            SerializedObject serialized = new SerializedObject(target);
            foreach (string propertyName in propertyNames)
            {
                SerializedProperty property = serialized.FindProperty(propertyName);
                Require(property != null && property.objectReferenceValue != null,
                    target.name + "/" + target.GetType().Name + "." + propertyName,
                    "Required Inspector reference is missing.");
            }
        }

        private static void ValidateNoInteractableOverride(
            UnityEngine.Object target,
            string buttonPropertyName,
            string context)
        {
            if (target == null) return;
            SerializedObject serializedTarget = new SerializedObject(target);
            SerializedProperty buttonProperty =
                serializedTarget.FindProperty(buttonPropertyName);
            Button button = buttonProperty?.objectReferenceValue as Button;
            if (button == null) return;

            SerializedObject serializedButton = new SerializedObject(button);
            SerializedProperty interactable =
                serializedButton.FindProperty("m_Interactable");
            Require(interactable != null && !interactable.prefabOverride,
                context + "/" + button.name,
                "Button interactable must not have a Scene override.");
        }

        private static void RequireParent(Component component, Transform expectedParent, string context)
        {
            if (component == null || expectedParent == null) return;
            Require(component.transform.parent == expectedParent,
                context + "/" + component.name,
                $"Object must be a direct child of {expectedParent.name}.");
        }

        private static Transform RequireDirectChild(Transform parent, string name, string context)
        {
            if (parent == null) return null;
            Transform match = null;
            int count = 0;
            for (int index = 0; index < parent.childCount; index++)
            {
                Transform child = parent.GetChild(index);
                if (child.name != name) continue;
                match = child;
                count++;
            }
            Require(count == 1, context + "/Canvas", $"Expected one direct child named {name}, found {count}.");
            return match;
        }

        private static void RequireNoDirectChild(
            Transform parent,
            string name,
            string context)
        {
            if (parent == null) return;
            int count = 0;
            for (int index = 0; index < parent.childCount; index++)
            {
                if (parent.GetChild(index).name == name)
                {
                    count++;
                }
            }
            Require(count == 0, context + "/Canvas",
                $"Direct child named {name} is no longer needed; found {count}.");
        }

        private static void RequireNoDescendant(
            Transform parent,
            string name,
            string context)
        {
            if (parent == null) return;
            int count = 0;
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    count++;
                }
            }
            Require(count == 0, context,
                $"Object named {name} must be removed; found {count}.");
        }

        private static void RequireDescendant(
            Transform parent,
            string name,
            string context)
        {
            if (parent == null) return;
            int count = 0;
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    count++;
                }
            }
            Require(count == 1, context,
                $"Expected one descendant named {name}, found {count}.");
        }

        private static T RequireSingle<T>(Scene scene, string context) where T : Component
        {
            List<T> components = SceneComponents<T>(scene);
            Require(components.Count == 1, context,
                $"Expected one {typeof(T).Name}, found {components.Count}.");
            return components.Count > 0 ? components[0] : null;
        }

        private static List<T> SceneComponents<T>(Scene scene) where T : Component
        {
            List<T> values = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                values.AddRange(root.GetComponentsInChildren<T>(true));
            }
            return values;
        }

        private static bool HasDistinctSelectionVisual(
            Button selected,
            Button normal)
        {
            if (selected == null || normal == null)
            {
                return false;
            }

            if (selected.image != null && normal.image != null
                && !ColorsApproximatelyEqual(
                    selected.image.color, normal.image.color))
            {
                return true;
            }

            Outline selectedOutline = selected.GetComponent<Outline>();
            Outline normalOutline = normal.GetComponent<Outline>();
            if (selectedOutline != null && normalOutline != null
                && (!ColorsApproximatelyEqual(
                        selectedOutline.effectColor,
                        normalOutline.effectColor)
                    || selectedOutline.effectDistance
                        != normalOutline.effectDistance))
            {
                return true;
            }

            Text selectedLabel = selected.GetComponentInChildren<Text>(true);
            Text normalLabel = normal.GetComponentInChildren<Text>(true);
            return selectedLabel != null && normalLabel != null
                   && (!ColorsApproximatelyEqual(
                           selectedLabel.color, normalLabel.color)
                       || selectedLabel.fontStyle != normalLabel.fontStyle);
        }

        private static bool ColorsApproximatelyEqual(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) < 0.01f
                   && Mathf.Abs(left.g - right.g) < 0.01f
                   && Mathf.Abs(left.b - right.b) < 0.01f
                   && Mathf.Abs(left.a - right.a) < 0.01f;
        }

        private static void Require(bool condition, string context, string message)
        {
            if (condition) return;
            errorCount++;
            Debug.LogError($"[ProjectStructureValidator] {context}: {message}");
        }
    }
}
#endif

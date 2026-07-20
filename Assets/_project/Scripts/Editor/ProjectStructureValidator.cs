#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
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
                ValidateBoardPoolAndDataMigration();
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
                Debug.Log("[ProjectStructureValidator] PASS: two scenes, Prefab instances, "
                          + "references, input blocking, and C# button wiring are valid.");
            }
            else
            {
                Debug.LogError($"[ProjectStructureValidator] FAIL: {errorCount} error(s). "
                               + "See the preceding messages for object paths.");
            }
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
            ValidateReferences(menu, "mainMenuContent", "playerIdText", "startButton", "rankingButton",
                "returnToLoginButton", "logoutButton");
            ValidateReferences(entry, "savedIdText", "loginButton", "newIdButton", "statusText");
            ValidateRankingReferences(ranking);
            ValidateInputBlocker(entry, MainMenuScenePath);
            ValidateInputBlocker(ranking, MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "startButton", MainMenuScenePath);
            ValidateNoInteractableOverride(menu, "rankingButton", MainMenuScenePath);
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
            ValidateReferences(game, "playerIdText", "moveCountText", "elapsedTimeText", "guideText",
                "restartButton", "rankingButton", "boardView", "hintStatusText", "hintButtonText",
                "hintButton", "shuffleButton", "mainMenuButton");
            PuzzleBoardView board = RequireSingle<PuzzleBoardView>(scene, GameScenePath);
            ValidateReferences(board, "boardPanel", "gridLayout", "tilePrefab");
            ValidateRankingReferences(ranking);
            ValidateReferences(result, "titleText", "playerIdText", "moveCountText", "clearTimeText",
                "rankingStatusText", "restartButton", "rankingButton", "mainMenuButton");
            ValidateInputBlocker(ranking, GameScenePath);
            ValidateInputBlocker(result, GameScenePath);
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

            ValidateKnownPrefabReferences(prefab);
        }

        private static void ValidateKnownPrefabReferences(GameObject prefab)
        {
            ValidateReferences(prefab.GetComponentInChildren<MainMenuScreenController>(true),
                "mainMenuContent", "playerIdText", "startButton", "rankingButton",
                "returnToLoginButton", "logoutButton");
            ValidateReferences(prefab.GetComponentInChildren<GameScreenController>(true),
                "playerIdText", "moveCountText", "elapsedTimeText", "guideText",
                "restartButton", "rankingButton", "boardView", "hintStatusText",
                "hintButtonText", "hintButton", "shuffleButton", "mainMenuButton");
            ValidateReferences(prefab.GetComponentInChildren<PlayerEntryPanelController>(true),
                "savedIdText", "loginButton", "newIdButton", "statusText");
            ValidateRankingReferences(
                prefab.GetComponentInChildren<RankingScreenController>(true));
            ValidateReferences(prefab.GetComponentInChildren<ResultPopupController>(true),
                "titleText", "playerIdText", "moveCountText", "clearTimeText",
                "rankingStatusText", "restartButton", "rankingButton", "mainMenuButton");
            ValidateReferences(prefab.GetComponentInChildren<PuzzleBoardView>(true),
                "boardPanel", "gridLayout", "tilePrefab");
            ValidateReferences(prefab.GetComponentInChildren<TileView>(true),
                "backgroundImage", "numberText", "button");
            ValidateReferences(prefab.GetComponentInChildren<RankingRowView>(true),
                "background", "currentPlayerOutline", "rankText", "moveCountText",
                "clearTimeText", "playerIdText");
        }

        private static void ValidateBoardPoolAndDataMigration()
        {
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
                        ValidatePoolState(board, 3, 9, 9);
                        ValidatePoolState(board, 4, 16, 16);
                        ValidatePoolState(board, 5, 25, 25);
                        ValidatePoolState(board, 3, 25, 9);
                    }
                }

                GameObject hintObject = new GameObject("HintValidation");
                SceneManager.MoveGameObjectToScene(hintObject, previewScene);
                HintController hintController = hintObject.AddComponent<HintController>();
                PuzzleHint unsupported = hintController.RequestHint(
                    PuzzleGenerator.CreateSolved(4), 4);
                Require(unsupported.Status == PuzzleHintStatus.Unsupported,
                    "HintController/4x4", "4x4 hint must report Unsupported.");
                Require(!hintController.UsedAssist,
                    "HintController/4x4", "Unsupported hints must not mark UsedAssist.");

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
                    NewRecord("33333333", 2, 4, 1, 1f)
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
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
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

        private static void Require(bool condition, string context, string message)
        {
            if (condition) return;
            errorCount++;
            Debug.LogError($"[ProjectStructureValidator] {context}: {message}");
        }
    }
}
#endif

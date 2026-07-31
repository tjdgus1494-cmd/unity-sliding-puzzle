using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>
    /// Explicit, side-effect-free UI capture harness.
    ///
    /// This tool never saves a scene or prefab. It instantiates the real project
    /// prefabs into a temporary editor scene, stages representative display-only
    /// data, renders them through a portrait Screen Space Camera canvas, and then
    /// closes the temporary scene without saving it.
    /// </summary>
    public static class UiScreenshotCapture
    {
        private const string MenuPath =
            "Tools/Tile Puzzle/UI/Capture Portrait UI Screens";
        private const string OutputRelativePath =
            "Validation/UiScreenshots";

        private const string PlayerEntryPrefabPath =
            "Assets/_project/Prefabs/Overlays/PlayerEntryPanel.prefab";
        private const string MainMenuPrefabPath =
            "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
        private const string GamePrefabPath =
            "Assets/_project/Prefabs/Screens/GameScreen.prefab";
        private const string RankingPrefabPath =
            "Assets/_project/Prefabs/Overlays/RankingScreen.prefab";
        private const string ResultPrefabPath =
            "Assets/_project/Prefabs/Popups/ResultPopup.prefab";
        private const string TilePrefabPath =
            "Assets/_project/Prefabs/Components/Tile.prefab";
        private const string RankingRowPrefabPath =
            "Assets/_project/Prefabs/Components/RankingRow.prefab";
        private const string CaptureBaseScenePath =
            "Assets/_project/Scenes/MainMenuScene.unity";

        private static readonly CaptureResolution[] Resolutions =
        {
            new CaptureResolution(720, 1280),
            new CaptureResolution(1080, 1920),
            new CaptureResolution(1440, 2560)
        };

        private static readonly CaptureSpec[] Captures =
        {
            new CaptureSpec(
                "01-login",
                PlayerEntryPrefabPath,
                CaptureState.Login),
            new CaptureSpec(
                "02-main-menu",
                MainMenuPrefabPath,
                CaptureState.MainMenu),
            new CaptureSpec(
                "03-stage-selection",
                MainMenuPrefabPath,
                CaptureState.StageSelection),
            new CaptureSpec(
                "04-game-3x3-normal",
                GamePrefabPath,
                CaptureState.GameNormal,
                3),
            new CaptureSpec(
                "05-game-5x5-hard",
                GamePrefabPath,
                CaptureState.GameHard,
                5),
            new CaptureSpec(
                "06-tutorial-4x4-demo",
                GamePrefabPath,
                CaptureState.TutorialDemo,
                4),
            new CaptureSpec(
                "07-ranking",
                RankingPrefabPath,
                CaptureState.Ranking),
            new CaptureSpec(
                "08-result",
                ResultPrefabPath,
                CaptureState.Result)
        };

        [MenuItem(MenuPath)]
        public static void CaptureAllFromMenu()
        {
            try
            {
                CaptureReport report = CaptureAll();
                EditorUtility.RevealInFinder(report.OutputDirectory);
                Debug.Log(report.ToLogMessage());
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(
                    "UI 캡처 실패",
                    exception.Message,
                    "확인");
            }
        }

        /// <summary>
        /// Command-line entry point:
        /// -executeMethod TilePuzzle.Editor.UiScreenshotCapture.CaptureAllFromCommandLine
        /// </summary>
        public static void CaptureAllFromCommandLine()
        {
            try
            {
                CaptureReport report = CaptureAll();
                Debug.Log(report.ToLogMessage());
                Debug.Log("UI_SCREENSHOT_CAPTURE_PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Debug.LogError("UI_SCREENSHOT_CAPTURE_FAIL");
                EditorApplication.Exit(1);
            }
        }

        public static CaptureReport CaptureAll()
        {
            if (SystemInfo.graphicsDeviceType
                == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                throw new InvalidOperationException(
                    "UI 캡처에는 그래픽 장치가 필요합니다. "
                    + "Unity 명령에서 -nographics를 제거한 뒤 다시 실행하세요.");
            }
            ValidateAssets();
            Scene captureBaseScene = EditorSceneManager.OpenScene(
                CaptureBaseScenePath,
                OpenSceneMode.Single);
            if (!captureBaseScene.IsValid() || !captureBaseScene.isLoaded)
            {
                throw new InvalidOperationException(
                    $"캡처 기준 씬을 열 수 없습니다: {CaptureBaseScenePath}");
            }

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName
                ?? throw new InvalidOperationException(
                    "Unity 프로젝트 루트를 찾을 수 없습니다.");
            string outputDirectory = Path.Combine(
                projectRoot,
                OutputRelativePath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(outputDirectory);

            CaptureReport report = new CaptureReport(outputDirectory);
            foreach (CaptureResolution resolution in Resolutions)
            {
                string resolutionDirectory = Path.Combine(
                    outputDirectory,
                    resolution.DirectoryName);
                Directory.CreateDirectory(resolutionDirectory);

                foreach (CaptureSpec capture in Captures)
                {
                    string filePath = Path.Combine(
                        resolutionDirectory,
                        capture.FileName + ".png");
                    CaptureOne(capture, resolution, filePath);
                    report.Add(ValidatePng(filePath, resolution, capture));
                }
            }

            string manifestPath = Path.Combine(
                outputDirectory,
                "capture-manifest.txt");
            File.WriteAllText(
                manifestPath,
                report.BuildManifest(),
                new UTF8Encoding(false));
            return report;
        }

        private static void ValidateAssets()
        {
            string[] requiredPaths =
            {
                PlayerEntryPrefabPath,
                MainMenuPrefabPath,
                GamePrefabPath,
                RankingPrefabPath,
                ResultPrefabPath,
                TilePrefabPath,
                RankingRowPrefabPath
            };

            foreach (string path in requiredPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    throw new FileNotFoundException(
                        $"UI 캡처에 필요한 Prefab을 찾을 수 없습니다: {path}");
                }
            }
        }

        private static void CaptureOne(
            CaptureSpec capture,
            CaptureResolution resolution,
            string filePath)
        {
            Scene previousActiveScene = SceneManager.GetActiveScene();
            Scene temporaryScene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Additive);
            SceneManager.SetActiveScene(temporaryScene);

            RenderTexture renderTexture = null;
            Texture2D screenshot = null;
            RenderTexture previousActiveTexture = RenderTexture.active;

            try
            {
                Camera camera = CreateCamera(temporaryScene);
                Canvas canvas = CreateCanvas(
                    temporaryScene,
                    camera,
                    resolution);
                CreateBackground(canvas.transform);

                GameObject prefab =
                    AssetDatabase.LoadAssetAtPath<GameObject>(capture.PrefabPath);
                GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(
                    prefab,
                    temporaryScene);
                if (root == null)
                {
                    throw new InvalidOperationException(
                        $"Prefab 인스턴스 생성에 실패했습니다: {capture.PrefabPath}");
                }

                root.name = prefab.name;
                root.SetActive(true);
                root.transform.SetParent(canvas.transform, false);
                StretchToParent(root.transform as RectTransform);
                ConfigureState(root, capture);
                ForceUiLayout(canvas);

                renderTexture = new RenderTexture(
                    resolution.Width,
                    resolution.Height,
                    24,
                    RenderTextureFormat.ARGB32)
                {
                    name = $"UiCapture_{capture.FileName}",
                    antiAliasing = 1,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                renderTexture.Create();

                camera.targetTexture = renderTexture;
                camera.aspect = (float)resolution.Width / resolution.Height;
                RenderTexture.active = renderTexture;
                GL.Clear(true, true, GetActiveThemeBackground());
                ForceUiLayout(canvas);
                camera.Render();

                screenshot = new Texture2D(
                    resolution.Width,
                    resolution.Height,
                    TextureFormat.RGBA32,
                    false,
                    false);
                screenshot.ReadPixels(
                    new Rect(
                        0f,
                        0f,
                        resolution.Width,
                        resolution.Height),
                    0,
                    0,
                    false);
                screenshot.Apply(false, false);

                byte[] pngBytes = ImageConversion.EncodeToPNG(screenshot);
                File.WriteAllBytes(filePath, pngBytes);
                camera.targetTexture = null;
            }
            finally
            {
                RenderTexture.active = previousActiveTexture;
                if (renderTexture != null)
                {
                    renderTexture.Release();
                    UnityEngine.Object.DestroyImmediate(renderTexture);
                }
                if (screenshot != null)
                {
                    UnityEngine.Object.DestroyImmediate(screenshot);
                }

                if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                {
                    SceneManager.SetActiveScene(previousActiveScene);
                }
                EditorSceneManager.CloseScene(temporaryScene, true);
            }
        }

        private static Camera CreateCamera(Scene scene)
        {
            GameObject cameraObject = new GameObject(
                "UiCaptureCamera",
                typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            cameraObject.layer = 5;

            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = GetActiveThemeBackground();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 1000f;
            camera.cullingMask = 1 << 5;
            camera.transform.position = new Vector3(0f, 0f, -100f);
            return camera;
        }

        private static Canvas CreateCanvas(
            Scene scene,
            Camera camera,
            CaptureResolution resolution)
        {
            GameObject canvasObject = new GameObject(
                "UiCaptureCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasObject, scene);
            canvasObject.layer = 5;

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            RectTransform canvasRect =
                canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(
                resolution.Width,
                resolution.Height);
            return canvas;
        }

        private static void CreateBackground(Transform parent)
        {
            GameObject backgroundObject = new GameObject(
                "CaptureBackground",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            backgroundObject.layer = 5;
            backgroundObject.transform.SetParent(parent, false);
            StretchToParent(backgroundObject.transform as RectTransform);
            Image image = backgroundObject.GetComponent<Image>();
            image.color = GetActiveThemeBackground();
            image.raycastTarget = false;
        }

        private static Color GetActiveThemeBackground()
        {
            PuzzleUiTheme theme = AssetDatabase.LoadAssetAtPath<PuzzleUiTheme>(
                PuzzleUiTheme.DefaultAssetPath);
            return theme != null
                ? theme.ActiveBackground
                : PuzzleUiTheme.DefaultMainBackground;
        }

        private static void ConfigureState(GameObject root, CaptureSpec capture)
        {
            SetLayerRecursively(root, 5);
            SetCanvasGroupsVisible(root);

            switch (capture.State)
            {
                case CaptureState.Login:
                    ConfigureLogin(root);
                    break;
                case CaptureState.MainMenu:
                    ConfigureMainMenu(root);
                    break;
                case CaptureState.StageSelection:
                    ConfigureStageSelection(root);
                    break;
                case CaptureState.GameNormal:
                    ConfigureGame(root, capture.GridSize, false);
                    break;
                case CaptureState.GameHard:
                    ConfigureGame(root, capture.GridSize, true);
                    break;
                case CaptureState.TutorialDemo:
                    ConfigureTutorial(root, capture.GridSize);
                    break;
                case CaptureState.Ranking:
                    ConfigureRanking(root);
                    break;
                case CaptureState.Result:
                    ConfigureResult(root);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private static void ConfigureLogin(GameObject root)
        {
            SetText(root, "SavedIdText", "47973253");
            SetText(root, "StatusText", "저장된 ID로 로그인할 수 있습니다.");
        }

        private static void ConfigureMainMenu(GameObject root)
        {
            SetActive(root, "MainMenuContent", true);
            SetActive(root, "GameSetupPanel", false);
            SetActive(root, "HardRuleGuidePanel", false);
            SetText(root, "PlayerIdText", "ID: 47973253");
        }

        private static void ConfigureStageSelection(GameObject root)
        {
            SetActive(root, "MainMenuContent", false);
            SetActive(root, "HardRuleGuidePanel", false);
            SetActive(root, "GameSetupPanel", true);
            SetActive(root, "StageSelectionPanel", true);
            SetActive(root, "DifficultySelectionPanel", true);
            SetText(root, "SelectedStageText", "선택한 스테이지: 3×3");
            SetText(root, "SelectedDifficultyText",
                "난이도 2 · 기억\n블라인드\n"
                + "일부 숫자가 주기적으로 가려집니다.");
            SetText(root, "DifficultyNoticeText",
                "난이도를 선택한 뒤 게임을 시작하세요.");
            SetSegmentSelection(root, "Stage3Button", true);
            SetSegmentSelection(root, "Stage4Button", false);
            SetSegmentSelection(root, "Stage5Button", false);
            SetSegmentSelection(root, "Difficulty1Button", false);
            SetSegmentSelection(root, "Difficulty2Button", true);
            SetSegmentSelection(root, "Difficulty3Button", false);
            SetSegmentSelection(root, "Difficulty4Button", false);
        }

        private static void ConfigureGame(
            GameObject root,
            int gridSize,
            bool hardMode)
        {
            SetActive(root, "HardRuleGuidePanel", false);
            SetActive(root, "StartPerkOverlay", false);
            SetActive(root, "BackConfirmationPanel", false);
            SetActive(root, "RewardBoxInfoPanel", false);
            SetActive(root, "HardModeHud", hardMode);
            SetActive(root, "ElapsedTimeText", !hardMode);
            SetActive(root, "RemainingTimeText", hardMode);

            SetText(root, "PlayerIdText", "ID: 47973253");
            SetText(root, "MoveCountText", hardMode ? "이동 36" : "이동 18");
            SetText(root, "ElapsedTimeText", "02:14");
            SetText(root, "RemainingTimeText", "01:48");
            SetText(root, "GameModeText",
                hardMode ? $"{gridSize}×{gridSize} · 하드" : $"{gridSize}×{gridSize} · 일반");
            SetText(root, "GuideText",
                hardMode ? "적용 규칙은 규칙 보기에서 확인할 수 있습니다." : string.Empty);
            SetText(root, "HintStatusText", string.Empty);
            SetText(root, "RuleToastText", string.Empty);
            SetText(root, "HardStatusText", string.Empty);
            SetButtonLabel(root, "ContextActionButton", hardMode ? "규칙" : "힌트");

            StageBoard(root, gridSize, hardMode, false);
            if (hardMode)
            {
                GameScreenController gameScreen =
                    root.GetComponent<GameScreenController>();
                gameScreen?.SetSpecialActionState(
                    false, false, true, false, true);
            }
        }

        private static void ConfigureTutorial(GameObject root, int gridSize)
        {
            Transform guide = FindDeep(root.transform, "HardRuleGuidePanel");
            if (guide == null)
            {
                throw new InvalidOperationException(
                    "GameScreen에서 HardRuleGuidePanel을 찾지 못했습니다.");
            }

            foreach (Transform child in root.transform)
            {
                child.gameObject.SetActive(child == guide);
            }
            guide.gameObject.SetActive(true);
            SetActive(guide.gameObject, "RuleListPage", false);
            SetActive(guide.gameObject, "RuleDetailPage", true);
            SetActive(guide.gameObject, "DemoBoardArea", true);
            SetActive(guide.gameObject, "TutorialExitButton", true);
            SetActive(guide.gameObject, "BackToRuleListButton", false);
            SetActive(guide.gameObject, "AcknowledgeButton", false);
            SetActive(guide.gameObject, "CloseButton", false);
            SetActive(
                guide.gameObject,
                "TutorialExchangeActionButton",
                false);
            SetActive(
                guide.gameObject,
                "TutorialJumpActionButton",
                false);
            SetActive(
                guide.gameObject,
                "TutorialBlindPracticeButton",
                true);
            SetActive(
                guide.gameObject,
                "TutorialFogPracticeButton",
                true);
            SetActive(
                guide.gameObject,
                "TutorialUndoPracticeButton",
                true);
            SetActive(
                guide.gameObject,
                "TutorialRotationPracticeButton",
                true);
            SetActive(
                guide.gameObject,
                "TutorialRewardExchangePracticeButton",
                true);
            SetActive(
                guide.gameObject,
                "TutorialJumpPracticeButton",
                true);
            SetText(guide.gameObject, "TitleText", "블라인드 체험");
            SetText(
                guide.gameObject,
                "BodyText",
                "일부 타일의 숫자가 가려집니다. 빈칸과 인접한 타일을 움직여 보세요.");
            SetText(
                guide.gameObject,
                "DemoCaptionText",
                "실제 4×4 타일로 규칙을 안전하게 체험합니다.");

            StageBoard(guide.gameObject, gridSize, false, true);
        }

        private static void ConfigureRanking(GameObject root)
        {
            SetText(root, "CurrentPlayerIdText", "내 ID: 47973253");
            SetText(root, "EmptyMessageText", string.Empty);

            Transform content = FindDeep(root.transform, "Content");
            if (content == null)
            {
                return;
            }

            GameObject rowPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(RankingRowPrefabPath);
            string[] ids =
            {
                "Puzzle123", "LogicStar", "BrainKing", "MovePro", "47973253"
            };
            string[] times = { "01:32", "01:45", "01:58", "02:10", "02:45" };
            string[] moves = { "18", "22", "24", "26", "38" };

            for (int index = 0; index < ids.Length; index++)
            {
                GameObject row = (GameObject)PrefabUtility.InstantiatePrefab(
                    rowPrefab,
                    root.scene);
                row.transform.SetParent(content, false);
                row.name = $"CaptureRankingRow{index + 1}";
                row.SetActive(true);
                SetText(row, "RankText", (index + 1).ToString());
                SetText(row, "PlayerIdText", ids[index]);
                SetText(row, "ClearTimeText", times[index]);
                SetText(row, "MoveCountText", moves[index]);

                Image rowBackground = row.GetComponent<Image>();
                if (rowBackground != null && index == ids.Length - 1)
                {
                    rowBackground.color = new Color32(231, 239, 226, 255);
                }
            }
        }

        private static void ConfigureResult(GameObject root)
        {
            SetText(root, "TitleText", "스테이지 클리어!");
            SetText(root, "ClearTimeText", "02:14");
            SetText(root, "MoveCountText", "38");
            SetText(root, "PlayerIdText", "47973253");
            SetText(
                root,
                "ProgressionText",
                "기록이 저장되었습니다.\n다음 스테이지에 도전해 보세요.");
            SetText(root, "RankingStatusText", "개인 최고 기록");
        }

        private static void StageBoard(
            GameObject root,
            int gridSize,
            bool showRewardTile,
            bool hideSomeNumbers)
        {
            RectTransform boardPanel = FindActiveBoardPanel(root);
            if (boardPanel == null)
            {
                Debug.LogWarning(
                    $"{root.name}: 캡처용 BoardPanel을 찾지 못해 빈 보드로 캡처합니다.");
                return;
            }

            GridLayoutGroup grid = boardPanel.GetComponent<GridLayoutGroup>();
            if (grid == null)
            {
                grid = boardPanel.gameObject.AddComponent<GridLayoutGroup>();
            }

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = gridSize;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.MiddleCenter;

            float spacing = gridSize == 3 ? 14f : gridSize == 4 ? 10f : 7f;
            grid.spacing = new Vector2(spacing, spacing);
            grid.padding = new RectOffset(12, 12, 12, 12);

            Canvas.ForceUpdateCanvases();
            boardPanel.ForceUpdateRectTransforms();
            float availableWidth = Mathf.Abs(boardPanel.rect.width);
            float availableHeight = Mathf.Abs(boardPanel.rect.height);
            float available = Mathf.Min(availableWidth, availableHeight);
            if (available < 100f)
            {
                available = 780f;
            }

            float cellSize = (
                available
                - grid.padding.horizontal
                - spacing * (gridSize - 1)) / gridSize;
            grid.cellSize = Vector2.one * Mathf.Max(48f, cellSize);

            GameObject tilePrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(TilePrefabPath);
            int tileCount = gridSize * gridSize - 1;
            for (int index = 0; index < tileCount; index++)
            {
                GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(
                    tilePrefab,
                    root.scene);
                tile.transform.SetParent(boardPanel, false);
                tile.name = $"CaptureTile{index + 1:00}";
                tile.SetActive(true);
                SetLayerRecursively(tile, 5);

                TileView tileView = tile.GetComponent<TileView>();
                if (tileView != null)
                {
                    typeof(TileView).GetMethod(
                        "Awake",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.Invoke(tileView, null);
                    tileView.ConfigureForGridSize(gridSize);
                    if (showRewardTile)
                    {
                        bool rewardState = index == tileCount - 2;
                        bool jumpCandidate = index == 1 || rewardState;
                        bool jumpSelected = index == 2;
                        tileView.SetPresentation(
                            index + 1,
                            new TilePresentationState(
                                true,
                                false,
                                true,
                                rewardHighlighted: rewardState,
                                selected: jumpSelected,
                                validCandidate:
                                    jumpCandidate || jumpSelected,
                                immediateUndoBlocked: index == 0,
                                jumpCandidate: jumpCandidate,
                                jumpSelected: jumpSelected));
                    }
                }

                Text numberText = FindText(tile, "NumberText");
                if (numberText != null)
                {
                    numberText.text = (index + 1).ToString();
                    numberText.enabled =
                        !hideSomeNumbers || index % 5 != 2;
                }

                Text markerText = FindText(tile, "StateMarkerText");
                if (markerText != null)
                {
                    markerText.text = string.Empty;
                }

                Transform fog = FindDeep(tile.transform, "FogOverlay");
                if (fog != null)
                {
                    bool hidden = hideSomeNumbers && index % 5 == 2;
                    fog.gameObject.SetActive(hidden);
                }

                Transform reward =
                    FindDeep(tile.transform, "RewardGiftBackground");
                if (reward != null)
                {
                    reward.gameObject.SetActive(
                        showRewardTile && index == tileCount - 2);
                }
            }
        }

        private static RectTransform FindActiveBoardPanel(GameObject root)
        {
            MonoBehaviour[] behaviours =
                root.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (behaviour == null
                    || behaviour.GetType().FullName
                    != "TilePuzzle.PuzzleBoardView"
                    || !behaviour.gameObject.activeInHierarchy)
                {
                    continue;
                }

                SerializedObject serializedView =
                    new SerializedObject(behaviour);
                SerializedProperty boardProperty =
                    serializedView.FindProperty("boardPanel");
                RectTransform boardPanel =
                    boardProperty?.objectReferenceValue as RectTransform;
                if (boardPanel != null && boardPanel.gameObject.activeInHierarchy)
                {
                    return boardPanel;
                }
            }

            return root
                .GetComponentsInChildren<GridLayoutGroup>(true)
                .Where(item => item.gameObject.name == "BoardPanel")
                .Select(item => item.transform as RectTransform)
                .FirstOrDefault(item =>
                    item != null && item.gameObject.activeInHierarchy);
        }

        private static void ForceUiLayout(Canvas canvas)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform[] rects =
                canvas.GetComponentsInChildren<RectTransform>(true);
            foreach (RectTransform rect in rects.Reverse())
            {
                if (rect != null && rect.gameObject.activeInHierarchy)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                }
            }
            Canvas.ForceUpdateCanvases();
        }

        private static CaptureResult ValidatePng(
            string filePath,
            CaptureResolution expectedResolution,
            CaptureSpec capture)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException(
                    $"캡처 파일이 생성되지 않았습니다: {filePath}");
            }

            byte[] bytes = File.ReadAllBytes(filePath);
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, bytes, false))
                {
                    throw new InvalidDataException(
                        $"PNG를 다시 읽을 수 없습니다: {filePath}");
                }
                if (texture.width != expectedResolution.Width
                    || texture.height != expectedResolution.Height)
                {
                    throw new InvalidDataException(
                        $"{capture.FileName} 크기 불일치: "
                        + $"{texture.width}x{texture.height}, 예상 "
                        + expectedResolution.DirectoryName);
                }

                Color32[] pixels = texture.GetPixels32();
                HashSet<uint> sampledColors = new HashSet<uint>();
                byte minimumLuminance = byte.MaxValue;
                byte maximumLuminance = byte.MinValue;
                int sampleStep = Mathf.Max(1, pixels.Length / 12000);
                for (int index = 0; index < pixels.Length; index += sampleStep)
                {
                    Color32 color = pixels[index];
                    uint packed = (uint)(
                        color.r
                        | color.g << 8
                        | color.b << 16
                        | color.a << 24);
                    sampledColors.Add(packed);
                    byte luminance = (byte)Mathf.Clamp(
                        Mathf.RoundToInt(
                            color.r * 0.2126f
                            + color.g * 0.7152f
                            + color.b * 0.0722f),
                        0,
                        255);
                    minimumLuminance = Math.Min(minimumLuminance, luminance);
                    maximumLuminance = Math.Max(maximumLuminance, luminance);
                }

                int luminanceRange = maximumLuminance - minimumLuminance;
                if (sampledColors.Count < 8 || luminanceRange < 24)
                {
                    throw new InvalidDataException(
                        $"{capture.FileName} 캡처가 단색 또는 거의 빈 화면입니다. "
                        + $"샘플 색상 {sampledColors.Count}, 명도 범위 {luminanceRange}");
                }

                return new CaptureResult(
                    capture.FileName,
                    expectedResolution.DirectoryName,
                    filePath,
                    bytes.LongLength,
                    sampledColors.Count,
                    luminanceRange,
                    ComputeSha256(bytes));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static string ComputeSha256(byte[] bytes)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                return string.Concat(
                    sha256.ComputeHash(bytes).Select(
                        value => value.ToString("x2")));
            }
        }

        private static void StretchToParent(RectTransform rect)
        {
            if (rect == null)
            {
                return;
            }
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void SetLayerRecursively(GameObject root, int layer)
        {
            root.layer = layer;
            foreach (Transform child in root.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static void SetCanvasGroupsVisible(GameObject root)
        {
            foreach (CanvasGroup group in
                root.GetComponentsInChildren<CanvasGroup>(true))
            {
                group.alpha = 1f;
            }
        }

        private static void SetActive(
            GameObject root,
            string objectName,
            bool active)
        {
            foreach (Transform transform in FindAll(root.transform, objectName))
            {
                transform.gameObject.SetActive(active);
            }
        }

        private static void SetSegmentSelection(
            GameObject root,
            string buttonName,
            bool selected)
        {
            foreach (Transform transform in
                     FindAll(root.transform, buttonName))
            {
                Button button = transform.GetComponent<Button>();
                if (button != null && transform.gameObject.activeInHierarchy)
                {
                    PuzzleUiTheme.ApplySegmentSelection(button, selected);
                }
            }
        }

        private static void SetText(
            GameObject root,
            string objectName,
            string value)
        {
            foreach (Transform transform in FindAll(root.transform, objectName))
            {
                Text text = transform.GetComponent<Text>();
                if (text != null && transform.gameObject.activeInHierarchy)
                {
                    text.text = value;
                }
            }
        }

        private static void SetButtonLabel(
            GameObject root,
            string buttonName,
            string value)
        {
            foreach (Transform button in FindAll(root.transform, buttonName))
            {
                Text[] labels = button.GetComponentsInChildren<Text>(true);
                foreach (Text label in labels)
                {
                    if (label.gameObject.name == "Label")
                    {
                        label.text = value;
                    }
                }
            }
        }

        private static Text FindText(GameObject root, string objectName)
        {
            Transform transform = FindDeep(root.transform, objectName);
            return transform != null ? transform.GetComponent<Text>() : null;
        }

        private static Transform FindDeep(Transform root, string objectName)
        {
            return FindAll(root, objectName).FirstOrDefault();
        }

        private static IEnumerable<Transform> FindAll(
            Transform root,
            string objectName)
        {
            if (root.name == objectName)
            {
                yield return root;
            }
            foreach (Transform child in root)
            {
                foreach (Transform match in FindAll(child, objectName))
                {
                    yield return match;
                }
            }
        }

        private enum CaptureState
        {
            Login,
            MainMenu,
            StageSelection,
            GameNormal,
            GameHard,
            TutorialDemo,
            Ranking,
            Result
        }

        private readonly struct CaptureResolution
        {
            public CaptureResolution(int width, int height)
            {
                Width = width;
                Height = height;
            }

            public int Width { get; }
            public int Height { get; }
            public string DirectoryName => $"{Width}x{Height}";
        }

        private readonly struct CaptureSpec
        {
            public CaptureSpec(
                string fileName,
                string prefabPath,
                CaptureState state,
                int gridSize = 0)
            {
                FileName = fileName;
                PrefabPath = prefabPath;
                State = state;
                GridSize = gridSize;
            }

            public string FileName { get; }
            public string PrefabPath { get; }
            public CaptureState State { get; }
            public int GridSize { get; }
        }

        public sealed class CaptureReport
        {
            private readonly List<CaptureResult> results =
                new List<CaptureResult>();

            public CaptureReport(string outputDirectory)
            {
                OutputDirectory = outputDirectory;
            }

            public string OutputDirectory { get; }
            public IReadOnlyList<CaptureResult> Results => results;

            public void Add(CaptureResult result)
            {
                results.Add(result);
            }

            public string ToLogMessage()
            {
                return $"UI_SCREENSHOT_CAPTURE_PASS: {results.Count} PNG, "
                    + OutputDirectory;
            }

            public string BuildManifest()
            {
                StringBuilder builder = new StringBuilder();
                builder.AppendLine("Unity Tile Puzzle UI Screenshot Capture");
                builder.AppendLine($"Generated UTC: {DateTime.UtcNow:O}");
                builder.AppendLine(
                    "Source: real project prefab instances rendered in a temporary, unsaved editor scene.");
                builder.AppendLine(
                    "Coverage: login, main menu, stage selection, 3x3 Normal game, "
                    + "5x5 Hard game, 4x4 tutorial demo, ranking, result.");
                builder.AppendLine(
                    "Representative board tiles and ranking rows are staged from the real Tile.prefab "
                    + "and RankingRow.prefab. Values are display-only and do not run gameplay logic.");
                builder.AppendLine(
                    "Limitation: captures verify prefab visual layout, dimensions, and non-blank output; "
                    + "they do not constitute a Play Mode interaction or device safe-area test.");
                builder.AppendLine();
                builder.AppendLine(
                    "resolution\tcapture\tbytes\tsampledColors\tluminanceRange\tsha256\tpath");
                foreach (CaptureResult result in results)
                {
                    builder.AppendLine(
                        $"{result.Resolution}\t{result.CaptureName}\t"
                        + $"{result.ByteLength}\t{result.SampledColorCount}\t"
                        + $"{result.LuminanceRange}\t{result.Sha256}\t"
                        + result.FilePath);
                }
                return builder.ToString();
            }
        }

        public readonly struct CaptureResult
        {
            public CaptureResult(
                string captureName,
                string resolution,
                string filePath,
                long byteLength,
                int sampledColorCount,
                int luminanceRange,
                string sha256)
            {
                CaptureName = captureName;
                Resolution = resolution;
                FilePath = filePath;
                ByteLength = byteLength;
                SampledColorCount = sampledColorCount;
                LuminanceRange = luminanceRange;
                Sha256 = sha256;
            }

            public string CaptureName { get; }
            public string Resolution { get; }
            public string FilePath { get; }
            public long ByteLength { get; }
            public int SampledColorCount { get; }
            public int LuminanceRange { get; }
            public string Sha256 { get; }
        }
    }
}

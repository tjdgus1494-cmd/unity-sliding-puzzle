#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    public static class UiVisualDesignValidator
    {
        private const string MainMenuPrefab =
            "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
        private const string GamePrefab =
            "Assets/_project/Prefabs/Screens/GameScreen.prefab";
        private const string TilePrefab =
            "Assets/_project/Prefabs/Components/Tile.prefab";
        private const string PlayerEntryPrefab =
            "Assets/_project/Prefabs/Overlays/PlayerEntryPanel.prefab";
        private const string RankingScreenPrefab =
            "Assets/_project/Prefabs/Overlays/RankingScreen.prefab";
        private const string ResultPopupPrefab =
            "Assets/_project/Prefabs/Popups/ResultPopup.prefab";
        private const string RankingRowPrefab =
            "Assets/_project/Prefabs/Components/RankingRow.prefab";
        private const string MainMenuScene =
            "Assets/_project/Scenes/MainMenuScene.unity";
        private const string GameScene =
            "Assets/_project/Scenes/GameScene.unity";
        private static readonly Vector2 ReferenceResolution =
            new Vector2(1080f, 1920f);

        private static readonly string[] UserFacingPrefabPaths =
        {
            MainMenuPrefab,
            GamePrefab,
            PlayerEntryPrefab,
            RankingScreenPrefab,
            ResultPopupPrefab,
            RankingRowPrefab,
            TilePrefab
        };

        public static void ValidateFromCommandLine()
        {
            PuzzleUiTheme theme = AssetDatabase.LoadAssetAtPath<PuzzleUiTheme>(
                PuzzleUiTheme.DefaultAssetPath);
            Require(theme != null, "Central PuzzleUiTheme asset is required.");
            if (theme == null) return;

            ValidateTheme(theme);
            ValidateMainMenu(theme);
            ValidateGameAndTutorial(theme);
            ValidateTile(theme);
            ValidateAllPrefabTypography(theme);
            ValidateKeyLayout();
            ValidatePortraitScaling();
            ValidateUiMigrationsAreExplicit();
            Debug.Log(
                "[UiVisualDesignValidator] PASS: exact SUIT role mapping, "
                + "readable portrait typography, non-overlapping key layouts, "
                + "explicit-only UI migrations, and independent wooden tile states.");
        }

        private static void ValidateTheme(PuzzleUiTheme theme)
        {
            Require(
                theme.backgroundOption == PuzzleBackgroundOption.WarmWhite,
                "Warm white must be the default background option.");
            RequireColor(theme.mainBackground,
                PuzzleUiTheme.DefaultMainBackground, "main background");
            RequireColor(theme.secondaryBackground,
                PuzzleUiTheme.DefaultSecondaryBackground, "secondary background");
            RequireColor(theme.surface,
                PuzzleUiTheme.DefaultSurface, "panel surface");
            RequireColor(theme.boardFrame,
                PuzzleUiTheme.DefaultBoardFrame, "board frame");
            RequireColor(theme.boardRecess,
                PuzzleUiTheme.DefaultBoardRecess, "board recess");
            RequireColor(theme.normalTile,
                PuzzleUiTheme.DefaultTile, "normal tile");
            RequireColor(theme.tileHighlight,
                PuzzleUiTheme.DefaultTileHighlight, "tile highlight");
            RequireColor(theme.primaryText,
                PuzzleUiTheme.DefaultPrimaryText, "primary text");
            RequireColor(theme.primaryAccent,
                PuzzleUiTheme.DefaultAccent, "primary accent");
            RequireColor(theme.reward,
                PuzzleUiTheme.DefaultReward, "reward");
            RequireColor(theme.jumpPositive,
                PuzzleUiTheme.DefaultJump, "jump");
            RequireColor(theme.jumpActive,
                PuzzleUiTheme.DefaultJumpActive, "active jump");
            RequireColor(theme.warningBlocked,
                PuzzleUiTheme.DefaultWarning, "warning");
            RequireColor(theme.neutralBorder,
                PuzzleUiTheme.DefaultBorder, "neutral border");
            RequireFontPath(
                theme.titleFont,
                SuitFontImporter.ExtraBoldPath,
                "title / ExtraBold");
            RequireFontPath(
                theme.tileNumberFont,
                SuitFontImporter.BoldPath,
                "tile number / Bold");
            RequireFontPath(
                theme.buttonFont,
                SuitFontImporter.SemiBoldPath,
                "button / SemiBold");
            RequireFontPath(
                theme.bodyFont,
                SuitFontImporter.MediumPath,
                "body / Medium");
            RequireFontPath(
                theme.secondaryFont,
                SuitFontImporter.RegularPath,
                "secondary / Regular");
        }

        private static void ValidateMainMenu(PuzzleUiTheme theme)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                MainMenuPrefab);
            Require(prefab != null, "MainMenuScreen prefab is required.");
            if (prefab == null) return;

            MainMenuScreenController controller =
                prefab.GetComponent<MainMenuScreenController>();
            SerializedObject serialized = new SerializedObject(controller);
            Button start = serialized.FindProperty("startButton")
                ?.objectReferenceValue as Button;
            Button tutorial = serialized.FindProperty("tutorialButton")
                ?.objectReferenceValue as Button;
            Button ranking = serialized.FindProperty("rankingButton")
                ?.objectReferenceValue as Button;
            Require(start != null
                    && start.GetComponentInChildren<Text>(true)?.text
                        == "게임 시작",
                "Main menu primary action must be labelled 게임 시작.");
            Require(tutorial != null && ranking != null,
                "Main menu must expose direct tutorial and ranking actions.");
            Require(start?.image != null
                    && Approximately(start.image.color, theme.primaryAccent),
                "Game Start must use the single primary moss-green fill.");
            Require(tutorial?.image != null
                    && ranking?.image != null
                    && Approximately(tutorial.image.color, theme.surface)
                    && Approximately(ranking.image.color, theme.surface),
                "Tutorial and Ranking must use secondary surfaces.");

            ValidateStageCard(prefab.transform, "Stage3Button", 3);
            ValidateStageCard(prefab.transform, "Stage4Button", 4);
            ValidateStageCard(prefab.transform, "Stage5Button", 5);
            ValidateNonNullTextFonts(prefab);
        }

        private static void ValidateStageCard(
            Transform root,
            string buttonName,
            int gridSize)
        {
            Transform button = FindNamed(root, buttonName);
            Transform board = button != null
                ? button.Find("StageMiniBoard")
                : null;
            int miniCells = 0;
            if (board != null)
            {
                foreach (Transform child in board)
                {
                    if (child.name.StartsWith(
                        "MiniCell", StringComparison.Ordinal))
                    {
                        miniCells++;
                    }
                }
            }
            Require(button != null
                    && board != null
                    && miniCells == gridSize * gridSize
                    && button.Find("StageCardCaption") != null,
                $"{buttonName} must contain a {gridSize}x{gridSize} mini board "
                + "and a short caption.");
        }

        private static void ValidateGameAndTutorial(PuzzleUiTheme theme)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                GamePrefab);
            Require(prefab != null, "GameScreen prefab is required.");
            if (prefab == null) return;

            Require(FindNamed(prefab.transform, "RankingButton") == null,
                "The in-game ranking button must remain removed.");
            Button back = FindNamed(prefab.transform, "MainMenuButton")
                ?.GetComponent<Button>();
            Button context = FindNamed(prefab.transform, "ContextActionButton")
                ?.GetComponent<Button>();
            Text elapsed = FindNamed(prefab.transform, "ElapsedTimeText")
                ?.GetComponent<Text>();
            Require(back != null && context != null && elapsed != null,
                "Game HUD requires Back, elapsed/remaining time, and Hint/Rules.");
            Require(back.image != null
                    && context.image != null
                    && Approximately(back.image.color, theme.surface)
                    && Approximately(context.image.color, theme.surface),
                "Back and Hint/Rules must remain secondary actions.");

            GameObject gameInstance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                GameScreenController gameScreen =
                    gameInstance.GetComponent<GameScreenController>();
                SerializedObject gameSerialized =
                    new SerializedObject(gameScreen);
                Button jumpButton =
                    gameSerialized.FindProperty("jumpButton")
                        ?.objectReferenceValue as Button;
                gameScreen.SetSpecialActionState(
                    false, false, true, false, true);
                Require(jumpButton != null
                        && jumpButton.gameObject.activeSelf
                        && Approximately(
                            jumpButton.image.color,
                            PuzzleUiTheme.DefaultJumpActive)
                        && jumpButton.GetComponentInChildren<Text>(true) is Text label
                        && Approximately(
                            label.color,
                            PuzzleUiTheme.DefaultSurface),
                    "Jump selection mode must keep a clearly active deep-teal "
                    + "action button visible.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameInstance);
            }

            string[] names =
            {
                "TutorialBlindPracticeButton",
                "TutorialFogPracticeButton",
                "TutorialUndoPracticeButton",
                "TutorialRotationPracticeButton",
                "TutorialRewardExchangePracticeButton",
                "TutorialJumpPracticeButton"
            };
            var selectorRects = new List<RectTransform>();
            for (int index = 0; index < names.Length; index++)
            {
                RectTransform rect = FindNamed(
                    prefab.transform, names[index]) as RectTransform;
                Require(rect != null
                        && rect.sizeDelta.x >= 300f
                        && rect.sizeDelta.y >= 68f,
                    $"{names[index]} must retain a comfortably tappable selector "
                    + "button (at least 300x68 design pixels).");
                if (rect != null)
                {
                    selectorRects.Add(rect);
                }
            }
            ValidateTwoColumnThreeRowSelector(selectorRects);

            RectTransform guide = FindNamed(
                prefab.transform, "HardRuleGuidePanel") as RectTransform;
            Require(guide != null
                    && guide.anchorMin == Vector2.zero
                    && guide.anchorMax == Vector2.one,
                "The tutorial/rules overlay must fully cover the regular HUD.");
            ValidateNonNullTextFonts(prefab);
        }

        private static void ValidateTile(PuzzleUiTheme theme)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                TilePrefab);
            TileView tile = prefab != null ? prefab.GetComponent<TileView>() : null;
            Require(tile != null, "Tile prefab and TileView are required.");
            if (tile == null) return;

            SerializedObject serialized = new SerializedObject(tile);
            Image background = serialized.FindProperty("backgroundImage")
                ?.objectReferenceValue as Image;
            Text number = serialized.FindProperty("numberText")
                ?.objectReferenceValue as Text;
            Image highlight = serialized.FindProperty("tileHighlightImage")
                ?.objectReferenceValue as Image;
            Image fog = serialized.FindProperty("fogOverlay")
                ?.objectReferenceValue as Image;
            Outline outline = serialized.FindProperty("stateOutline")
                ?.objectReferenceValue as Outline;
            Outline undoOutline = serialized.FindProperty("undoLockOutline")
                ?.objectReferenceValue as Outline;
            Shadow shadow = serialized.FindProperty("tileShadow")
                ?.objectReferenceValue as Shadow;
            Text marker = serialized.FindProperty("stateMarkerText")
                ?.objectReferenceValue as Text;
            Text undoMarker = serialized.FindProperty("undoLockMarkerText")
                ?.objectReferenceValue as Text;
            GameObject gift = serialized.FindProperty("rewardGiftBackground")
                ?.objectReferenceValue as GameObject;

            Require(background != null
                    && Approximately(background.color, theme.normalTile),
                "Tile base must use the restrained maple color.");
            Require(number != null
                    && number.font == theme.tileNumberFont
                    && number.fontStyle == FontStyle.Normal
                    && number.resizeTextForBestFit
                    && number.resizeTextMinSize >= 24,
                "Tile number must use the SUIT Bold asset (without synthetic "
                + "fontStyle Bold), Best Fit, and a readable minimum size.");
            Require(highlight != null && !highlight.raycastTarget,
                "Tile requires a non-blocking top highlight layer.");
            Require(fog != null
                    && !fog.gameObject.activeSelf
                    && !fog.raycastTarget
                    && Approximately(fog.color, theme.fogOverlay),
                "Fog must use a dedicated non-blocking overlay.");
            Require(outline != null && undoOutline != null
                    && shadow != null && marker != null && undoMarker != null
                    && !marker.gameObject.activeSelf
                    && !undoMarker.gameObject.activeSelf,
                "Tile requires independent regular, jump, and undo-lock "
                + "border/marker channels.");

            GameObject instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                TileView instanceTile = instance.GetComponent<TileView>();
                SerializedObject state = new SerializedObject(instanceTile);
                Image instanceFog = state.FindProperty("fogOverlay")
                    ?.objectReferenceValue as Image;
                Text instanceMarker = state.FindProperty("stateMarkerText")
                    ?.objectReferenceValue as Text;
                Outline instanceOutline = state.FindProperty("stateOutline")
                    ?.objectReferenceValue as Outline;
                Outline instanceUndoOutline =
                    state.FindProperty("undoLockOutline")
                        ?.objectReferenceValue as Outline;
                Text instanceUndoMarker =
                    state.FindProperty("undoLockMarkerText")
                        ?.objectReferenceValue as Text;
                GameObject instanceGift = state.FindProperty("rewardGiftBackground")
                    ?.objectReferenceValue as GameObject;
                typeof(TileView).GetMethod(
                    "Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(instanceTile, null);
                instanceTile.SetPresentation(
                    11,
                    new TilePresentationState(
                        true,
                        true,
                        true,
                        rewardHighlighted: true,
                        selected: true,
                        validCandidate: true,
                        immediateUndoBlocked: true,
                        selectionOrder: 1,
                        jumpCandidate: true,
                        jumpSelected: true));
                Require(instanceFog != null && instanceFog.gameObject.activeSelf
                        && instanceGift != null && instanceGift.activeSelf
                        && instanceMarker != null
                        && instanceMarker.gameObject.activeSelf
                        && instanceMarker.text.Contains("↑")
                        && instanceOutline != null
                        && Approximately(
                            instanceOutline.effectColor,
                            PuzzleUiTheme.DefaultJumpActive)
                        && instanceUndoOutline != null
                        && instanceUndoOutline.enabled
                        && Approximately(
                            instanceUndoOutline.effectColor,
                            PuzzleUiTheme.DefaultWarning)
                        && instanceUndoMarker != null
                        && instanceUndoMarker.gameObject.activeSelf
                        && instanceUndoMarker.text.Contains("⊘"),
                    "Fog, reward, jump selection, and undo warning must remain "
                    + "distinguishable through independent visual channels.");

                instanceTile.ConfigureForGridSize(3);
                int max3 = number != null
                    ? state.FindProperty("numberText")
                        ?.objectReferenceValue is Text n3
                        ? n3.resizeTextMaxSize : 0
                    : 0;
                instanceTile.ConfigureForGridSize(5);
                Text resizedNumber = state.FindProperty("numberText")
                    ?.objectReferenceValue as Text;
                Require(resizedNumber != null
                        && max3 > resizedNumber.resizeTextMaxSize
                        && resizedNumber.resizeTextMaxSize >= 40,
                    "5x5 must reduce decoration/number size without losing "
                    + "two-digit readability.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            Require(gift != null,
                "Reward gift layer must remain connected.");
        }

        private static void ValidateKeyLayout()
        {
            ValidateMainMenuLayout();
            ValidateGameLayout();
            ValidatePlayerEntryLayout();
            ValidateRankingLayout();
            ValidateResultLayout();
        }

        private static void ValidateMainMenuLayout()
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(MainMenuPrefab);
            if (prefab == null) return;

            ValidateInPortraitInstance(
                prefab,
                (instance, host) =>
                {
                    MainMenuScreenController controller =
                        instance.GetComponent<MainMenuScreenController>();
                    SerializedObject serialized =
                        new SerializedObject(controller);
                    Text selectedStage = serialized.FindProperty(
                            "selectedStageText")
                        ?.objectReferenceValue as Text;
                    Button[] stageButtons =
                    {
                        serialized.FindProperty("stage3Button")
                            ?.objectReferenceValue as Button,
                        serialized.FindProperty("stage4Button")
                            ?.objectReferenceValue as Button,
                        serialized.FindProperty("stage5Button")
                            ?.objectReferenceValue as Button
                    };
                    Require(selectedStage != null,
                        "Stage selection requires SelectedStageText.");
                    foreach (Button button in stageButtons)
                    {
                        Require(button != null,
                            "All three stage cards must remain connected.");
                        if (selectedStage != null && button != null)
                        {
                            RequireNoOverlap(
                                host,
                                selectedStage.rectTransform,
                                button.GetComponent<RectTransform>(),
                                "SelectedStageText must not overlap a stage card.");
                        }
                    }

                    ValidateNamedBounds(
                        instance.transform,
                        host,
                        "GameSetupTitleText",
                        "Stage3Button",
                        "Stage4Button",
                        "Stage5Button",
                        "SetupConfirmButton",
                        "SetupBackButton");
                });
        }

        private static void ValidateGameLayout()
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(GamePrefab);
            if (prefab == null) return;

            ValidateInPortraitInstance(
                prefab,
                (instance, host) =>
                {
                    GameScreenController controller =
                        instance.GetComponent<GameScreenController>();
                    SerializedObject serialized =
                        new SerializedObject(controller);
                    Text playerId = serialized.FindProperty("playerIdText")
                        ?.objectReferenceValue as Text;
                    Text moveCount = serialized.FindProperty("moveCountText")
                        ?.objectReferenceValue as Text;
                    Text elapsed = serialized.FindProperty("elapsedTimeText")
                        ?.objectReferenceValue as Text;
                    PuzzleBoardView board = serialized.FindProperty("boardView")
                        ?.objectReferenceValue as PuzzleBoardView;
                    Require(
                        playerId != null && moveCount != null
                        && elapsed != null && board != null,
                        "Game HUD player, move, elapsed, and board fields must "
                        + "be connected.");
                    if (playerId != null && moveCount != null)
                    {
                        RequireNoOverlap(
                            host,
                            playerId.rectTransform,
                            moveCount.rectTransform,
                            "Game HUD PlayerIdText and MoveCountText overlap.");
                    }
                    if (playerId != null && elapsed != null)
                    {
                        RequireNoOverlap(
                            host,
                            playerId.rectTransform,
                            elapsed.rectTransform,
                            "Game HUD PlayerIdText and ElapsedTimeText overlap.");
                    }

                    HardRuleGuidePanelController guide =
                        instance.GetComponentInChildren<
                            HardRuleGuidePanelController>(true);
                    Require(guide != null,
                        "Game screen must retain the tutorial/rules controller.");
                    if (guide != null)
                    {
                        SerializedObject guideSerialized =
                            new SerializedObject(guide);
                        Text title = guideSerialized.FindProperty("titleText")
                            ?.objectReferenceValue as Text;
                        Button tutorialExit = guideSerialized.FindProperty(
                                "tutorialExitButton")
                            ?.objectReferenceValue as Button;
                        Require(title != null && tutorialExit != null,
                            "Tutorial title and exit button must remain connected.");
                        if (title != null && tutorialExit != null)
                        {
                            RequireNoOverlap(
                                host,
                                title.rectTransform,
                                tutorialExit.GetComponent<RectTransform>(),
                                "Tutorial title and exit button overlap.");
                        }
                    }

                    ValidateNamedBounds(
                        instance.transform,
                        host,
                        "MainMenuButton",
                        "MoveCountText",
                        "ElapsedTimeText",
                        "PlayerIdText",
                        "ContextActionButton",
                        "RestartButton",
                        "ShuffleButton",
                        "TutorialExitButton");
                    if (board != null)
                    {
                        RequireInside(
                            host,
                            board.GetComponent<RectTransform>(),
                            "The production puzzle board must fit the portrait area.");
                    }
                });
        }

        private static void ValidatePlayerEntryLayout()
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(PlayerEntryPrefab);
            if (prefab == null) return;

            ValidateInPortraitInstance(
                prefab,
                (instance, host) =>
                {
                    RectTransform panel =
                        FindNamed(instance.transform, "Panel") as RectTransform;
                    Require(panel != null,
                        "Player entry must retain its centered Panel.");
                    string[] names =
                    {
                        "TitleText",
                        "SavedIdLabel",
                        "SavedIdText",
                        "LoginButton",
                        "NewIdButton",
                        "LogoutButton",
                        "StatusText"
                    };
                    ValidateNamedBounds(instance.transform, host, names);
                    if (panel == null) return;
                    foreach (string name in names)
                    {
                        RectTransform child =
                            FindNamed(instance.transform, name) as RectTransform;
                        if (child != null)
                        {
                            RequireInside(
                                panel,
                                child,
                                $"{name} must stay inside the login panel.");
                        }
                    }
                });
        }

        private static void ValidateRankingLayout()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                RankingScreenPrefab);
            if (prefab == null) return;
            ValidateInPortraitInstance(
                prefab,
                (instance, host) => ValidateNamedBounds(
                    instance.transform,
                    host,
                    "TitleText",
                    "CurrentPlayerIdText",
                    "MoveSortButton",
                    "TimeSortButton",
                    "Header",
                    "ScrollView",
                    "BackButton"));

            GameObject rowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                RankingRowPrefab);
            HorizontalLayoutGroup rowLayout = rowPrefab != null
                ? rowPrefab.GetComponent<HorizontalLayoutGroup>()
                : null;
            Require(rowLayout != null
                    && rowLayout.childControlWidth
                    && !rowLayout.childForceExpandWidth,
                "Ranking rows must honor their four explicit column widths.");
            if (rowPrefab != null)
            {
                float totalPreferredWidth = 0f;
                foreach (LayoutElement column in
                         rowPrefab.GetComponentsInChildren<LayoutElement>(true))
                {
                    if (column.transform == rowPrefab.transform)
                    {
                        continue;
                    }

                    totalPreferredWidth += column.preferredWidth;
                }

                Require(Mathf.Abs(totalPreferredWidth - 850f) < 0.1f,
                    "Ranking row columns must total the 850px table width.");
            }
        }

        private static void ValidateResultLayout()
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(ResultPopupPrefab);
            if (prefab == null) return;
            ValidateInPortraitInstance(
                prefab,
                (instance, host) =>
                {
                    ValidateNamedBounds(
                        instance.transform,
                        host,
                        "Panel",
                        "TitleText",
                        "PlayerIdText",
                        "MoveCountText",
                        "ClearTimeText",
                        "RankingStatusText",
                        "ProgressionText",
                        "NextStageButton",
                        "RestartButton",
                        "RankingButton",
                        "MainMenuButton");

                    ResultPopupController controller =
                        instance.GetComponentInChildren<
                            ResultPopupController>(true);
                    SerializedObject serialized =
                        new SerializedObject(controller);
                    Text progression = serialized.FindProperty(
                            "progressionText")
                        ?.objectReferenceValue as Text;
                    Require(progression != null
                            && progression.rectTransform.rect.height >= 120f,
                        "Result progression copy needs at least 120 design pixels "
                        + "of height for multi-line Hard results.");
                });
        }

        private static void ValidateInPortraitInstance(
            GameObject prefab,
            Action<GameObject, RectTransform> validation)
        {
            var hostObject = new GameObject(
                "UiVisualValidationHost",
                typeof(RectTransform));
            RectTransform host = hostObject.GetComponent<RectTransform>();
            host.anchorMin = new Vector2(0.5f, 0.5f);
            host.anchorMax = new Vector2(0.5f, 0.5f);
            host.pivot = new Vector2(0.5f, 0.5f);
            host.sizeDelta = ReferenceResolution;
            hostObject.SetActive(false);

            GameObject instance = UnityEngine.Object.Instantiate(
                prefab, host, false);
            try
            {
                RectTransform root = instance.GetComponent<RectTransform>();
                if (root != null)
                {
                    root.anchorMin = Vector2.zero;
                    root.anchorMax = Vector2.one;
                    root.pivot = new Vector2(0.5f, 0.5f);
                    root.offsetMin = Vector2.zero;
                    root.offsetMax = Vector2.zero;
                    root.localScale = Vector3.one;
                    root.ForceUpdateRectTransforms();
                }
                host.ForceUpdateRectTransforms();
                validation(instance, host);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hostObject);
            }
        }

        private static void ValidateNamedBounds(
            Transform root,
            RectTransform host,
            params string[] names)
        {
            foreach (string name in names)
            {
                RectTransform rect = FindNamed(root, name) as RectTransform;
                Require(rect != null,
                    $"{root.name} is missing the key layout object {name}.");
                if (rect != null)
                {
                    RequireInside(
                        host,
                        rect,
                        $"{root.name}/{name} must fit the 1080x1920 portrait area.");
                }
            }
        }

        private static void RequireInside(
            RectTransform container,
            RectTransform child,
            string message)
        {
            Bounds childBounds =
                RectTransformUtility.CalculateRelativeRectTransformBounds(
                    container, child);
            Rect containerRect = container.rect;
            const float tolerance = 1f;
            Require(
                childBounds.min.x >= containerRect.xMin - tolerance
                && childBounds.max.x <= containerRect.xMax + tolerance
                && childBounds.min.y >= containerRect.yMin - tolerance
                && childBounds.max.y <= containerRect.yMax + tolerance,
                message + $" Child bounds {FormatBounds(childBounds)}, "
                + $"container {containerRect}.");
        }

        private static void RequireNoOverlap(
            RectTransform commonRoot,
            RectTransform first,
            RectTransform second,
            string message)
        {
            Bounds firstBounds =
                RectTransformUtility.CalculateRelativeRectTransformBounds(
                    commonRoot, first);
            Bounds secondBounds =
                RectTransformUtility.CalculateRelativeRectTransformBounds(
                    commonRoot, second);
            Rect firstRect = ToRect(firstBounds);
            Rect secondRect = ToRect(secondBounds);
            const float edgeTolerance = 1f;
            bool overlaps =
                firstRect.xMin < secondRect.xMax - edgeTolerance
                && firstRect.xMax > secondRect.xMin + edgeTolerance
                && firstRect.yMin < secondRect.yMax - edgeTolerance
                && firstRect.yMax > secondRect.yMin + edgeTolerance;
            Require(!overlaps,
                message + $" First {firstRect}, second {secondRect}.");
        }

        private static Rect ToRect(Bounds bounds)
        {
            return Rect.MinMaxRect(
                bounds.min.x,
                bounds.min.y,
                bounds.max.x,
                bounds.max.y);
        }

        private static string FormatBounds(Bounds bounds)
        {
            return
                $"({bounds.min.x:0.#},{bounds.min.y:0.#})-"
                + $"({bounds.max.x:0.#},{bounds.max.y:0.#})";
        }

        private static void ValidateTwoColumnThreeRowSelector(
            List<RectTransform> rects)
        {
            Require(rects.Count == 6,
                "Tutorial requires six practice selector buttons.");
            if (rects.Count != 6) return;

            var columns = new HashSet<int>();
            var rows = new HashSet<int>();
            foreach (RectTransform rect in rects)
            {
                columns.Add(Mathf.RoundToInt(rect.anchoredPosition.x));
                rows.Add(Mathf.RoundToInt(rect.anchoredPosition.y));
            }
            Require(columns.Count == 2 && rows.Count == 3,
                "Tutorial practice selectors must form two columns and three rows "
                + "without relying on legacy exact coordinates.");
        }

        private static void ValidateUiMigrationsAreExplicit()
        {
            Type[] types = typeof(UiVisualDesignValidator).Assembly.GetTypes();
            foreach (Type type in types)
            {
                if (type.Namespace != "TilePuzzle.Editor"
                    || type.Name.IndexOf(
                        "Migration", StringComparison.OrdinalIgnoreCase) < 0
                    || (type.Name.IndexOf(
                            "Ui", StringComparison.OrdinalIgnoreCase) < 0
                        && type.Name.IndexOf(
                            "Theme", StringComparison.OrdinalIgnoreCase) < 0
                        && type.Name.IndexOf(
                            "Navigation", StringComparison.OrdinalIgnoreCase) < 0))
                {
                    continue;
                }

                Require(
                    type.GetCustomAttribute<InitializeOnLoadAttribute>() == null,
                    $"{type.FullName} must not run automatically on editor load.");
                MethodInfo[] methods = type.GetMethods(
                    BindingFlags.Static
                    | BindingFlags.Public
                    | BindingFlags.NonPublic);
                foreach (MethodInfo method in methods)
                {
                    Require(
                        method.GetCustomAttribute<
                            InitializeOnLoadMethodAttribute>() == null,
                        $"{type.FullName}.{method.Name} must not run "
                        + "automatically on editor load.");
                }
            }
        }

        private static void ValidatePortraitScaling()
        {
            ValidatePortraitScene(MainMenuScene);
            ValidatePortraitScene(GameScene);
        }

        private static void ValidatePortraitScene(string scenePath)
        {
            Scene scene = EditorSceneManager.OpenScene(
                scenePath, OpenSceneMode.Single);
            CanvasScaler scaler = null;
            SafeAreaFitter safeArea = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                scaler = scaler
                         ?? root.GetComponentInChildren<CanvasScaler>(true);
                safeArea = safeArea
                           ?? root.GetComponentInChildren<SafeAreaFitter>(true);
            }
            Require(scaler != null
                    && scaler.uiScaleMode
                        == CanvasScaler.ScaleMode.ScaleWithScreenSize
                    && Vector2.Distance(
                        scaler.referenceResolution,
                        ReferenceResolution) < 0.1f
                    && Mathf.Abs(scaler.matchWidthOrHeight - 0.5f) < 0.01f
                    && safeArea != null,
                $"{scenePath} must use 1080x1920 portrait Scale With Screen "
                + "Size (match 0.5) and SafeArea.");

            Vector2[] resolutions =
            {
                new Vector2(720f, 1280f),
                new Vector2(1080f, 1920f),
                new Vector2(1440f, 2560f)
            };
            foreach (Vector2 resolution in resolutions)
            {
                float xScale = resolution.x / scaler.referenceResolution.x;
                float yScale = resolution.y / scaler.referenceResolution.y;
                Require(xScale > 0f
                        && yScale > 0f
                        && Mathf.Abs(xScale - yScale) < 0.001f,
                    $"{scenePath} reference resolution must scale uniformly "
                    + $"to {resolution.x:0}x{resolution.y:0}.");
                Require(
                    Mathf.Abs(ReferenceResolution.x * xScale - resolution.x)
                        < 0.1f
                    && Mathf.Abs(ReferenceResolution.y * yScale - resolution.y)
                        < 0.1f,
                    $"{scenePath} logical portrait bounds must fill "
                    + $"{resolution.x:0}x{resolution.y:0} without clipping.");
            }
        }

        private static void ValidateAllPrefabTypography(PuzzleUiTheme theme)
        {
            var usedFontPaths = new HashSet<string>(StringComparer.Ordinal);
            foreach (string prefabPath in UserFacingPrefabPaths)
            {
                GameObject prefab =
                    AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Require(prefab != null,
                    $"User-facing prefab is missing: {prefabPath}");
                if (prefab == null) continue;

                Text[] texts = prefab.GetComponentsInChildren<Text>(true);
                Require(texts.Length > 0,
                    $"{prefabPath} must contain at least one Text component.");
                foreach (Text text in texts)
                {
                    string context =
                        $"{prefabPath}/{BuildHierarchyPath(text.transform)}";
                    Require(text.font != null,
                        $"{context} has no font asset.");
                    if (text.font == null) continue;

                    string path = AssetDatabase.GetAssetPath(text.font);
                    usedFontPaths.Add(path);
                    Require(IsApprovedSuitFontPath(path),
                        $"{context} must use one of the five included static "
                        + $"SUIT fonts, not '{path}'.");
                    Require(text.fontStyle == FontStyle.Normal,
                        $"{context} must use FontStyle.Normal. Weight comes "
                        + "from its static SUIT asset, not synthetic styling.");
                    ValidateRoleTypography(text, prefabPath);
                }
            }

            Require(
                usedFontPaths.Contains(SuitFontImporter.ExtraBoldPath)
                && usedFontPaths.Contains(SuitFontImporter.BoldPath)
                && usedFontPaths.Contains(SuitFontImporter.SemiBoldPath)
                && usedFontPaths.Contains(SuitFontImporter.MediumPath)
                && usedFontPaths.Contains(SuitFontImporter.RegularPath),
                "The seven UI prefabs must collectively use all five connected "
                + "SUIT weights by role.");
        }

        private static void ValidateRoleTypography(
            Text text,
            string prefabPath)
        {
            string objectName = text.gameObject.name;
            string expectedPath = null;
            int minimumSize = 0;
            string role = null;

            if (objectName == "NumberText"
                && text.GetComponentInParent<TileView>(true) != null)
            {
                expectedPath = SuitFontImporter.BoldPath;
                minimumSize = 24;
                role = "tile number";
                Require(text.resizeTextForBestFit
                        && text.resizeTextMinSize >= 24
                        && text.resizeTextMaxSize >= 40,
                    $"{prefabPath}/{BuildHierarchyPath(text.transform)} tile "
                    + "numbers must keep readable Best Fit limits.");
            }
            else if (HasAncestorNamed(text.transform, "StageMiniBoard"))
            {
                expectedPath = SuitFontImporter.BoldPath;
                minimumSize = 18;
                role = "stage preview number";
            }
            else if (prefabPath == RankingRowPrefab)
            {
                expectedPath = SuitFontImporter.MediumPath;
                minimumSize = 22;
                role = "ranking row";
                Require(!text.resizeTextForBestFit,
                    $"{prefabPath}/{BuildHierarchyPath(text.transform)} "
                    + "ranking rows must keep one consistent readable size.");
            }
            else if (prefabPath != RankingRowPrefab
                     && IsMetricText(objectName))
            {
                expectedPath = SuitFontImporter.BoldPath;
                minimumSize = objectName == "MoveCountText" ? 30 : 38;
                role = "large metric";
            }
            else if (text.GetComponentInParent<Button>(true) != null)
            {
                expectedPath = objectName == "StageCardCaption"
                    ? SuitFontImporter.RegularPath
                    : SuitFontImporter.SemiBoldPath;
                minimumSize = objectName == "StageCardCaption" ? 20 : 24;
                role = objectName == "StageCardCaption"
                    ? "stage caption"
                    : "button label";
            }
            else if (IsTitleText(objectName))
            {
                expectedPath = SuitFontImporter.ExtraBoldPath;
                minimumSize = 32;
                role = "title";
            }
            else if (IsBodyText(objectName))
            {
                expectedPath = SuitFontImporter.MediumPath;
                minimumSize = 24;
                role = "body";
                Require(!text.resizeTextForBestFit,
                    $"{prefabPath}/{BuildHierarchyPath(text.transform)} body "
                    + "copy must not shrink unpredictably with Best Fit.");
            }
            else if (IsSecondaryText(objectName))
            {
                expectedPath = SuitFontImporter.RegularPath;
                minimumSize = 20;
                role = "secondary";
            }
            if (expectedPath == null) return;

            string actualPath = AssetDatabase.GetAssetPath(text.font);
            Require(string.Equals(
                    actualPath, expectedPath, StringComparison.Ordinal),
                $"{prefabPath}/{BuildHierarchyPath(text.transform)} is a "
                + $"{role} and must use '{expectedPath}', not '{actualPath}'.");

            int effectiveSize = text.resizeTextForBestFit
                ? text.resizeTextMaxSize
                : text.fontSize;
            Require(effectiveSize >= minimumSize,
                $"{prefabPath}/{BuildHierarchyPath(text.transform)} {role} "
                + $"size {effectiveSize} is below the {minimumSize}px design minimum.");
        }

        private static bool IsTitleText(string name)
        {
            return name.IndexOf(
                       "Title", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsMetricText(string name)
        {
            return name == "RemainingTimeText"
                   || name == "ElapsedTimeText"
                   || name == "MoveCountText"
                   || name == "ClearTimeText";
        }

        private static bool IsBodyText(string name)
        {
            return name == "BodyText"
                   || name == "GuideText"
                   || name == "DescriptionText"
                   || name == "MessageText"
                   || name == "OfficialRulesText"
                   || name == "ProgressionText"
                   || name == "EmptyMessageText"
                   || name == "HardSetupSummaryText";
        }

        private static bool IsSecondaryText(string name)
        {
            return name.EndsWith(
                       "PlayerIdText", StringComparison.Ordinal)
                   || name == "SavedIdText"
                   || name == "SavedIdLabel"
                   || name == "StatusText"
                   || name == "RankingStatusText"
                   || name == "HintStatusText"
                   || name == "RuleToastText"
                   || name == "HardStatusText"
                   || name == "DemoCaptionText"
                   || name == "DifficultyNoticeText";
        }

        private static bool HasAncestorNamed(
            Transform transform,
            string ancestorName)
        {
            Transform current = transform.parent;
            while (current != null)
            {
                if (current.name == ancestorName) return true;
                current = current.parent;
            }
            return false;
        }

        private static bool IsApprovedSuitFontPath(string path)
        {
            return string.Equals(
                       path, SuitFontImporter.ExtraBoldPath,
                       StringComparison.Ordinal)
                   || string.Equals(
                       path, SuitFontImporter.BoldPath,
                       StringComparison.Ordinal)
                   || string.Equals(
                       path, SuitFontImporter.SemiBoldPath,
                       StringComparison.Ordinal)
                   || string.Equals(
                       path, SuitFontImporter.MediumPath,
                       StringComparison.Ordinal)
                   || string.Equals(
                       path, SuitFontImporter.RegularPath,
                       StringComparison.Ordinal);
        }

        private static void RequireFontPath(
            Font font,
            string expectedPath,
            string role)
        {
            string actualPath = font != null
                ? AssetDatabase.GetAssetPath(font)
                : "<null>";
            Require(font != null
                    && string.Equals(
                        actualPath, expectedPath, StringComparison.Ordinal),
                $"Theme {role} slot must reference '{expectedPath}', "
                + $"not '{actualPath}'.");
        }

        private static void ValidateNonNullTextFonts(GameObject prefab)
        {
            foreach (Text text in prefab.GetComponentsInChildren<Text>(true))
            {
                Require(text.font != null,
                    $"{prefab.name}/{text.name} must retain a safe font fallback.");
            }
        }

        private static Transform FindNamed(Transform parent, string name)
        {
            foreach (Transform child in
                     parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }

        private static string BuildHierarchyPath(Transform transform)
        {
            var parts = new List<string>();
            Transform current = transform;
            while (current != null)
            {
                parts.Add(current.name);
                current = current.parent;
            }
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static void RequireColor(
            Color actual,
            Color expected,
            string label)
        {
            Require(Approximately(actual, expected),
                $"Theme {label} does not match the approved palette.");
        }

        private static bool Approximately(Color left, Color right)
        {
            return Mathf.Abs(left.r - right.r) < 0.01f
                   && Mathf.Abs(left.g - right.g) < 0.01f
                   && Mathf.Abs(left.b - right.b) < 0.01f
                   && Mathf.Abs(left.a - right.a) < 0.01f;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(
                    "[UiVisualDesignValidator] " + message);
            }
        }
    }
}
#endif

#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>
    /// Explicit second-pass typography and portrait layout polish.
    ///
    /// This migration intentionally has no editor-load callback. It only runs
    /// from its menu item or command-line entry, so opening Unity cannot undo
    /// later manual prefab adjustments.
    /// </summary>
    public static class WoodUiSecondPassMigration
    {
        private const string MainMenuPrefab =
            "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
        private const string GamePrefab =
            "Assets/_project/Prefabs/Screens/GameScreen.prefab";
        private const string PlayerEntryPrefab =
            "Assets/_project/Prefabs/Overlays/PlayerEntryPanel.prefab";
        private const string RankingScreenPrefab =
            "Assets/_project/Prefabs/Overlays/RankingScreen.prefab";
        private const string ResultPrefab =
            "Assets/_project/Prefabs/Popups/ResultPopup.prefab";
        private const string RankingRowPrefab =
            "Assets/_project/Prefabs/Components/RankingRow.prefab";
        private const string TilePrefab =
            "Assets/_project/Prefabs/Components/Tile.prefab";

        private static readonly string[] PrefabPaths =
        {
            MainMenuPrefab,
            GamePrefab,
            PlayerEntryPrefab,
            RankingScreenPrefab,
            ResultPrefab,
            RankingRowPrefab,
            TilePrefab
        };

        private enum FontRole
        {
            Title,
            TileNumber,
            Metric,
            Button,
            Body,
            Secondary
        }

        [MenuItem("Tools/Tile Puzzle/UI/Apply Typography and Layout Pass")]
        private static void RunFromMenu()
        {
            RunFromCommandLine();
        }

        /// <summary>
        /// Unity batch entry:
        /// -executeMethod TilePuzzle.Editor.WoodUiSecondPassMigration.RunFromCommandLine
        /// </summary>
        public static void RunFromCommandLine()
        {
            ApplyToKnownPrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[WoodUiSecondPassMigration] PASS: SUIT role mapping and "
                + "portrait UI layout polish applied to seven prefab originals.");
        }

        public static void ApplyToKnownPrefabs()
        {
            PuzzleUiTheme theme =
                LightThemePrefabMigration.LoadOrCreateThemeAsset();
            SuitFontImporter.ConnectIncludedFonts(
                theme, overwriteExisting: true);

            if (!SuitFontImporter.HasExactThemeMapping(
                    theme, out string reason))
            {
                throw new InvalidOperationException(
                    "The second UI pass requires the five official SUIT "
                    + $"static font weights. {reason}");
            }

            foreach (string prefabPath in PrefabPaths)
            {
                ApplyToPrefab(prefabPath, theme);
            }

            EditorUtility.SetDirty(theme);
        }

        private static void ApplyToPrefab(
            string prefabPath,
            PuzzleUiTheme theme)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                ApplyTypography(root, prefabPath, theme);
                ApplyLayout(root, prefabPath);
                ValidateTypography(root, prefabPath);
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ApplyTypography(
            GameObject root,
            string prefabPath,
            PuzzleUiTheme theme)
        {
            foreach (Text text in root.GetComponentsInChildren<Text>(true))
            {
                FontRole role = ResolveFontRole(text, prefabPath);
                text.font = ResolveRoleFont(theme, role);
                text.fontStyle = FontStyle.Normal;

                int minimumSize = GetMinimumFontSize(text, role, prefabPath);
                text.fontSize = Mathf.Max(text.fontSize, minimumSize);

                bool responsiveLabel =
                    role == FontRole.Button
                    || role == FontRole.TileNumber;
                if (responsiveLabel)
                {
                    text.resizeTextForBestFit = true;
                    bool stagePreview = role == FontRole.TileNumber
                        && HasAncestorNamed(
                            text.transform, "StageMiniBoard");
                    text.resizeTextMinSize = role == FontRole.TileNumber
                        ? stagePreview ? 18 : 26
                        : 24;
                    text.resizeTextMaxSize = Mathf.Max(
                        text.resizeTextMaxSize,
                        text.fontSize);
                }
            }
        }

        private static FontRole ResolveFontRole(
            Text text,
            string prefabPath)
        {
            string objectName = text.gameObject.name;

            if (prefabPath == TilePrefab)
            {
                return objectName == "NumberText"
                    ? FontRole.TileNumber
                    : FontRole.Button;
            }

            if (prefabPath == RankingRowPrefab)
            {
                return FontRole.Body;
            }

            if (objectName == "StageCardCaption")
            {
                return FontRole.Secondary;
            }

            if (HasAncestorNamed(text.transform, "StageMiniBoard"))
            {
                return FontRole.TileNumber;
            }

            if (text.GetComponentInParent<Button>(true) != null)
            {
                return FontRole.Button;
            }

            if (ContainsIgnoreCase(objectName, "Title"))
            {
                return FontRole.Title;
            }

            if (IsEmphasizedMetric(objectName)
                || objectName.EndsWith(
                    "Header", StringComparison.Ordinal))
            {
                return IsEmphasizedMetric(objectName)
                    ? FontRole.Metric
                    : FontRole.Button;
            }

            if (IsBodyText(objectName))
            {
                return FontRole.Body;
            }

            if (IsSecondaryText(objectName))
            {
                return FontRole.Secondary;
            }

            return FontRole.Body;
        }

        private static Font ResolveRoleFont(
            PuzzleUiTheme theme,
            FontRole role)
        {
            switch (role)
            {
                case FontRole.Title:
                    return theme.titleFont;
                case FontRole.TileNumber:
                case FontRole.Metric:
                    return theme.tileNumberFont;
                case FontRole.Button:
                    return theme.buttonFont;
                case FontRole.Secondary:
                    return theme.secondaryFont;
                default:
                    return theme.bodyFont;
            }
        }

        private static int GetMinimumFontSize(
            Text text,
            FontRole role,
            string prefabPath)
        {
            switch (role)
            {
                case FontRole.Title:
                    return 46;
                case FontRole.TileNumber:
                    return HasAncestorNamed(
                        text.transform, "StageMiniBoard")
                        ? 24
                        : 72;
                case FontRole.Metric:
                    return text.gameObject.name == "MoveCountText"
                        ? 30
                        : 40;
                case FontRole.Button:
                    if (prefabPath == RankingRowPrefab)
                    {
                        return 26;
                    }
                    return IsCompactButtonLabel(text)
                        ? 27
                        : 31;
                case FontRole.Secondary:
                    return 27;
                default:
                    return prefabPath == RankingRowPrefab
                        ? 26
                        : 30;
            }
        }

        private static bool IsCompactButtonLabel(Text text)
        {
            Button button = text.GetComponentInParent<Button>(true);
            if (button == null)
            {
                return false;
            }

            string name = button.gameObject.name;
            return ContainsIgnoreCase(name, "Tab")
                   || ContainsIgnoreCase(name, "Practice")
                   || ContainsIgnoreCase(name, "Action")
                   || ContainsIgnoreCase(name, "Special")
                   || name == "RuleDetailsButton";
        }

        private static bool IsEmphasizedMetric(string name)
        {
            return name == "RemainingTimeText"
                   || name == "ElapsedTimeText"
                   || name == "MoveCountText"
                   || name == "ClearTimeText"
                   || name == "RankText";
        }

        private static bool IsSecondaryText(string name)
        {
            return ContainsIgnoreCase(name, "Status")
                   || ContainsIgnoreCase(name, "Notice")
                   || ContainsIgnoreCase(name, "Caption")
                   || ContainsIgnoreCase(name, "PlayerId")
                   || name == "SavedIdLabel"
                   || name == "SavedIdText"
                   || name == "RuleToastText";
        }

        private static bool IsBodyText(string name)
        {
            return ContainsIgnoreCase(name, "Description")
                   || ContainsIgnoreCase(name, "Message")
                   || ContainsIgnoreCase(name, "Summary")
                   || name == "GuideText"
                   || name == "BodyText"
                   || name == "OfficialRulesText"
                   || name == "ProgressionText"
                   || name == "EmptyMessageText";
        }

        private static void ApplyLayout(GameObject root, string prefabPath)
        {
            if (prefabPath == PlayerEntryPrefab)
            {
                ConfigurePlayerEntry(root);
            }
            else if (prefabPath == MainMenuPrefab)
            {
                ConfigureMainMenu(root);
                ConfigureTutorial(root);
            }
            else if (prefabPath == GamePrefab)
            {
                ConfigureGame(root);
                ConfigureTutorial(root);
            }
            else if (prefabPath == RankingScreenPrefab)
            {
                ConfigureRanking(root);
            }
            else if (prefabPath == ResultPrefab)
            {
                ConfigureResult(root);
            }
            else if (prefabPath == RankingRowPrefab)
            {
                ConfigureRankingRow(root);
            }
            else if (prefabPath == TilePrefab)
            {
                ConfigureTile(root);
            }
        }

        private static void ConfigurePlayerEntry(GameObject root)
        {
            SetRect(root, "Panel", Vector2.zero, new Vector2(800f, 980f));
            SetRect(root, "Panel/TitleText",
                new Vector2(0f, 365f), new Vector2(700f, 100f));
            SetText(root, "Panel/TitleText", 56, TextAnchor.MiddleCenter);
            SetRect(root, "Panel/SavedIdText",
                new Vector2(0f, 180f), new Vector2(680f, 110f));
            SetText(root, "Panel/SavedIdText", 32, TextAnchor.MiddleCenter,
                wrap: true);
            SetRect(root, "Panel/LoginButton",
                new Vector2(0f, 30f), new Vector2(560f, 104f));
            SetRect(root, "Panel/NewIdButton",
                new Vector2(0f, -115f), new Vector2(520f, 88f));
            SetRect(root, "Panel/LogoutButton",
                new Vector2(0f, -235f), new Vector2(420f, 76f));
            SetRect(root, "Panel/StatusText",
                new Vector2(0f, -375f), new Vector2(680f, 110f));
            SetText(root, "Panel/StatusText", 25, TextAnchor.MiddleCenter,
                wrap: true);
        }

        private static void ConfigureMainMenu(GameObject root)
        {
            SetRect(root, "MainMenuContent/TitleText",
                new Vector2(0f, 525f), new Vector2(850f, 110f));
            SetText(root, "MainMenuContent/TitleText",
                64, TextAnchor.MiddleCenter);
            SetRect(root, "MainMenuContent/PlayerIdText",
                new Vector2(0f, 385f), new Vector2(760f, 60f));
            SetText(root, "MainMenuContent/PlayerIdText",
                26, TextAnchor.MiddleCenter);
            SetRect(root, "MainMenuContent/StartButton",
                new Vector2(0f, 155f), new Vector2(580f, 112f));
            SetRect(root, "MainMenuContent/TutorialButton",
                new Vector2(-155f, 0f), new Vector2(285f, 88f));
            SetRect(root, "MainMenuContent/RankingButton",
                new Vector2(155f, 0f), new Vector2(285f, 88f));
            SetRect(root, "MainMenuContent/ReturnToLoginButton",
                new Vector2(0f, -145f), new Vector2(430f, 76f));

            SetRect(root, "GameSetupPanel/GameSetupTitleText",
                new Vector2(0f, 730f), new Vector2(880f, 100f));
            SetText(root, "GameSetupPanel/GameSetupTitleText",
                58, TextAnchor.MiddleCenter);
            SetRect(root, "GameSetupPanel/StageSelectionPanel",
                new Vector2(0f, 390f), new Vector2(930f, 420f));
            SetRect(root,
                "GameSetupPanel/StageSelectionPanel/SelectedStageText",
                new Vector2(0f, 185f), new Vector2(820f, 60f));
            SetText(root,
                "GameSetupPanel/StageSelectionPanel/SelectedStageText",
                32, TextAnchor.MiddleCenter);
            SetTextColor(root,
                "GameSetupPanel/StageSelectionPanel/SelectedStageText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root,
                "GameSetupPanel/StageSelectionPanel/Stage3Button",
                new Vector2(-300f, -20f), new Vector2(270f, 330f));
            SetRect(root,
                "GameSetupPanel/StageSelectionPanel/Stage4Button",
                new Vector2(0f, -20f), new Vector2(270f, 330f));
            SetRect(root,
                "GameSetupPanel/StageSelectionPanel/Stage5Button",
                new Vector2(300f, -20f), new Vector2(270f, 330f));
            ConfigureStageCardLayout(root,
                "GameSetupPanel/StageSelectionPanel/Stage3Button", 3);
            ConfigureStageCardLayout(root,
                "GameSetupPanel/StageSelectionPanel/Stage4Button", 4);
            ConfigureStageCardLayout(root,
                "GameSetupPanel/StageSelectionPanel/Stage5Button", 5);

            SetRect(root, "GameSetupPanel/DifficultySelectionPanel",
                new Vector2(0f, -80f), new Vector2(880f, 500f));
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/SelectedDifficultyText",
                new Vector2(0f, 175f), new Vector2(820f, 135f));
            SetText(root,
                "GameSetupPanel/DifficultySelectionPanel/SelectedDifficultyText",
                31, TextAnchor.MiddleCenter, wrap: true);
            SetTextColor(root,
                "GameSetupPanel/DifficultySelectionPanel/SelectedDifficultyText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty1Button",
                new Vector2(-200f, 40f), new Vector2(370f, 88f));
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty2Button",
                new Vector2(200f, 40f), new Vector2(370f, 88f));
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty3Button",
                new Vector2(-200f, -65f), new Vector2(370f, 88f));
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty4Button",
                new Vector2(200f, -65f), new Vector2(370f, 88f));
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/RuleDetailsButton",
                new Vector2(0f, -175f), new Vector2(500f, 78f));
            SetRect(root,
                "GameSetupPanel/DifficultySelectionPanel/DifficultyNoticeText",
                new Vector2(0f, -260f), new Vector2(820f, 70f));
            SetText(root,
                "GameSetupPanel/DifficultySelectionPanel/DifficultyNoticeText",
                28, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, "GameSetupPanel/SetupConfirmButton",
                new Vector2(0f, -430f), new Vector2(620f, 112f));
            SetRect(root, "GameSetupPanel/SetupBackButton",
                new Vector2(0f, -565f), new Vector2(470f, 82f));
            SetButtonLabel(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty1Button",
                31);
            SetButtonLabel(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty2Button",
                31);
            SetButtonLabel(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty3Button",
                31);
            SetButtonLabel(root,
                "GameSetupPanel/DifficultySelectionPanel/Difficulty4Button",
                31);
            SetButtonLabel(root,
                "GameSetupPanel/DifficultySelectionPanel/RuleDetailsButton",
                29);
            SetButtonLabel(root, "GameSetupPanel/SetupConfirmButton", 34);
            SetButtonLabel(root, "GameSetupPanel/SetupBackButton", 29);
        }

        private static void ConfigureGame(GameObject root)
        {
            SetRect(root, "MainMenuButton",
                new Vector2(-405f, 830f), new Vector2(160f, 76f));
            SetRect(root, "ContextActionButton",
                new Vector2(405f, 830f), new Vector2(160f, 76f));
            SetRect(root, "HardModeHud/GameModeText",
                new Vector2(0f, 755f), new Vector2(380f, 42f));
            SetText(root, "HardModeHud/GameModeText",
                23, TextAnchor.MiddleCenter);
            SetRect(root, "HardModeHud/RemainingTimeText",
                new Vector2(0f, 830f), new Vector2(380f, 70f));
            SetText(root, "HardModeHud/RemainingTimeText",
                44, TextAnchor.MiddleCenter);
            SetTextColor(
                root,
                "HardModeHud/RemainingTimeText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root, "MoveCountText",
                new Vector2(0f, -390f), new Vector2(420f, 58f));
            SetText(root, "MoveCountText", 30, TextAnchor.MiddleCenter);
            SetRect(root, "ElapsedTimeText",
                new Vector2(0f, 830f), new Vector2(380f, 70f));
            SetText(root, "ElapsedTimeText", 44, TextAnchor.MiddleCenter);
            SetTextColor(
                root,
                "ElapsedTimeText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root, "PlayerIdText",
                new Vector2(0f, 700f), new Vector2(520f, 42f));
            SetText(root, "PlayerIdText", 23, TextAnchor.MiddleCenter);
            SetRect(root, "GuideText",
                new Vector2(0f, 620f), new Vector2(900f, 60f));
            SetText(root, "GuideText", 25, TextAnchor.MiddleCenter,
                wrap: true);
            SetRect(root, "BoardPanel",
                new Vector2(0f, 80f), new Vector2(840f, 840f));
            SetBoardMaximum(root, "BoardPanel", 840f);

            SetRect(root, "HintStatusText",
                new Vector2(0f, -460f), new Vector2(900f, 64f));
            SetText(root, "HintStatusText",
                24, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, "HardModeHud/HardStatusText",
                new Vector2(0f, -460f), new Vector2(900f, 64f));
            SetText(root, "HardModeHud/HardStatusText",
                24, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, "HardModeHud/RuleToastText",
                new Vector2(0f, -540f), new Vector2(880f, 68f));
            SetText(root, "HardModeHud/RuleToastText",
                25, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, "HardModeHud/ExchangeButton",
                new Vector2(-250f, -620f), new Vector2(230f, 70f));
            SetRect(root, "HardModeHud/JumpButton",
                new Vector2(250f, -620f), new Vector2(230f, 70f));
            SetRect(root, "RestartButton",
                new Vector2(-170f, -735f), new Vector2(290f, 76f));
            SetRect(root, "ShuffleButton",
                new Vector2(170f, -735f), new Vector2(290f, 76f));
            SetRect(root, "HardModeHud/SpecialCancelButton",
                new Vector2(-150f, -735f), new Vector2(260f, 70f));
            SetRect(root, "HardModeHud/SpecialConfirmButton",
                new Vector2(150f, -735f), new Vector2(260f, 70f));

            ConfigureStartPerkOverlay(root);
            ConfigureBackConfirmation(root);
        }

        private static void ConfigureStartPerkOverlay(GameObject root)
        {
            const string prefix = "StartPerkOverlay/";
            SetRect(root, prefix + "TitleText",
                new Vector2(0f, 735f), new Vector2(860f, 82f));
            SetText(root, prefix + "TitleText",
                52, TextAnchor.MiddleCenter);
            SetRect(root, prefix + "DescriptionText",
                new Vector2(0f, 645f), new Vector2(880f, 82f));
            SetText(root, prefix + "DescriptionText",
                25, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, prefix + "HardDifficultyText",
                new Vector2(0f, 560f), new Vector2(820f, 56f));
            SetText(root, prefix + "HardDifficultyText",
                27, TextAnchor.MiddleCenter);
            SetRect(root, prefix + "OfficialRulesText",
                new Vector2(0f, 485f), new Vector2(860f, 72f));
            SetText(root, prefix + "OfficialRulesText",
                24, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, prefix + "BalanceRuleTitleText",
                new Vector2(0f, 400f), new Vector2(800f, 52f));
            SetText(root, prefix + "BalanceRuleTitleText",
                34, TextAnchor.MiddleCenter);
            SetRect(root, prefix + "RewardBoxInfoPanel",
                new Vector2(0f, -65f), new Vector2(740f, 105f));
            SetRect(root, prefix + "PerkTitleText",
                new Vector2(0f, 30f), new Vector2(800f, 55f));
            SetText(root, prefix + "PerkTitleText",
                34, TextAnchor.MiddleCenter);
            SetRect(root, prefix + "HardSetupSummaryText",
                new Vector2(0f, -190f), new Vector2(880f, 120f));
            SetText(root, prefix + "HardSetupSummaryText",
                24, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, prefix + "HardSetupConfirmButton",
                new Vector2(0f, -325f), new Vector2(560f, 92f));
        }

        private static void ConfigureBackConfirmation(GameObject root)
        {
            const string prefix = "BackConfirmationPanel/Dialog/";
            SetRect(root, "BackConfirmationPanel/Dialog",
                Vector2.zero, new Vector2(820f, 540f));
            SetRect(root, prefix + "TitleText",
                new Vector2(0f, 165f), new Vector2(720f, 80f));
            SetText(root, prefix + "TitleText",
                46, TextAnchor.MiddleCenter);
            SetRect(root, prefix + "MessageText",
                new Vector2(0f, 45f), new Vector2(700f, 110f));
            SetText(root, prefix + "MessageText",
                27, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, prefix + "BackConfirmButton",
                new Vector2(-190f, -145f), new Vector2(330f, 90f));
            SetRect(root, prefix + "BackCancelButton",
                new Vector2(190f, -145f), new Vector2(330f, 90f));
        }

        private static void ConfigureTutorial(GameObject root)
        {
            const string panel = "HardRuleGuidePanel/";
            const string dialog = panel + "Dialog/";
            const string list = dialog + "RuleListPage/";
            const string detail = dialog + "RuleDetailPage/";

            SetRect(root, dialog.TrimEnd('/'),
                Vector2.zero, new Vector2(940f, 1680f));
            SetEffectEnabled<Outline>(
                root, dialog.TrimEnd('/'), false);
            SetRect(root, dialog + "TitleText",
                new Vector2(-145f, 735f), new Vector2(540f, 92f));
            SetText(root, dialog + "TitleText",
                54, TextAnchor.MiddleCenter);
            SetRect(root, dialog + "TutorialExitButton",
                new Vector2(305f, 735f), new Vector2(285f, 78f));
            SetButtonLabel(root, dialog + "TutorialExitButton", 29);
            SetRect(root, dialog + "DifficultyText",
                new Vector2(0f, 625f), new Vector2(850f, 90f));
            SetText(root, dialog + "DifficultyText",
                31, TextAnchor.MiddleCenter, wrap: true);
            SetTextColor(root, dialog + "DifficultyText",
                PuzzleUiTheme.DefaultPrimaryText);

            SetRect(root, list.TrimEnd('/'),
                new Vector2(0f, -5f), new Vector2(850f, 1160f));
            SetRect(root, list + "ScrollView",
                new Vector2(0f, 475f), new Vector2(790f, 155f));
            SetRect(root, list + "ScrollView/Viewport/BodyText",
                new Vector2(0f, -5f), new Vector2(745f, 145f));
            SetText(root, list + "ScrollView/Viewport/BodyText",
                32, TextAnchor.MiddleCenter, wrap: true);
            SetTextColor(root,
                list + "ScrollView/Viewport/BodyText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root, list + "TutorialBasicTabButton",
                new Vector2(-255f, 335f), new Vector2(235f, 78f));
            SetRect(root, list + "TutorialHardTabButton",
                new Vector2(0f, 335f), new Vector2(235f, 78f));
            SetRect(root, list + "TutorialRewardsTabButton",
                new Vector2(255f, 335f), new Vector2(235f, 78f));
            SetButtonLabel(root, list + "TutorialBasicTabButton", 29);
            SetButtonLabel(root, list + "TutorialHardTabButton", 29);
            SetButtonLabel(root, list + "TutorialRewardsTabButton", 29);
            SetRect(root, list + "GuideBasicMoveButton",
                new Vector2(0f, 220f), new Vector2(760f, 90f));
            SetRect(root, list + "GuideBlindRuleButton",
                new Vector2(-195f, 110f), new Vector2(370f, 86f));
            SetRect(root, list + "GuideFogRuleButton",
                new Vector2(195f, 110f), new Vector2(370f, 86f));
            SetRect(root, list + "GuideUndoRuleButton",
                new Vector2(-195f, 5f), new Vector2(370f, 86f));
            SetRect(root, list + "GuideRotationRuleButton",
                new Vector2(195f, 5f), new Vector2(370f, 86f));
            SetRect(root, list + "GuideRewardTileButton",
                new Vector2(0f, -100f), new Vector2(760f, 86f));
            SetRect(root, list + "GuideExchangeAbilityButton",
                new Vector2(0f, -205f), new Vector2(760f, 86f));
            SetRect(root, list + "GuideJumpAbilityButton",
                new Vector2(0f, -310f), new Vector2(760f, 86f));
            SetRect(root, list + "FullTutorialButton",
                new Vector2(0f, -425f), new Vector2(760f, 90f));
            SetButtonLabel(root, list + "GuideBasicMoveButton", 30);
            SetButtonLabel(root, list + "GuideBlindRuleButton", 28);
            SetButtonLabel(root, list + "GuideFogRuleButton", 28);
            SetButtonLabel(root, list + "GuideUndoRuleButton", 28);
            SetButtonLabel(root, list + "GuideRotationRuleButton", 28);
            SetButtonLabel(root, list + "GuideRewardTileButton", 29);
            SetButtonLabel(root, list + "GuideExchangeAbilityButton", 29);
            SetButtonLabel(root, list + "GuideJumpAbilityButton", 29);
            SetButtonLabel(root, list + "FullTutorialButton", 30);

            SetRect(root, detail.TrimEnd('/'),
                new Vector2(0f, -20f), new Vector2(850f, 1190f));
            SetRect(root, detail + "DemoCaptionText",
                new Vector2(0f, 500f), new Vector2(800f, 130f));
            SetText(root, detail + "DemoCaptionText",
                32, TextAnchor.MiddleCenter, wrap: true);
            SetTextColor(root, detail + "DemoCaptionText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root, detail + "DemoBoardArea",
                new Vector2(0f, 115f), new Vector2(660f, 660f));
            SetRect(root, detail + "DemoBoardArea/BoardPanel",
                Vector2.zero, new Vector2(620f, 620f));
            SetRect(root, detail + "TutorialExchangeActionButton",
                new Vector2(0f, -255f), new Vector2(270f, 72f));
            SetRect(root, detail + "TutorialJumpActionButton",
                new Vector2(0f, -255f), new Vector2(270f, 72f));
            SetButtonLabel(root,
                detail + "TutorialExchangeActionButton", 29);
            SetButtonLabel(root,
                detail + "TutorialJumpActionButton", 29);
            SetRect(root, detail + "TutorialBlindPracticeButton",
                new Vector2(-195f, -360f), new Vector2(370f, 78f));
            SetRect(root, detail + "TutorialFogPracticeButton",
                new Vector2(195f, -360f), new Vector2(370f, 78f));
            SetRect(root, detail + "TutorialUndoPracticeButton",
                new Vector2(-195f, -455f), new Vector2(370f, 78f));
            SetRect(root, detail + "TutorialRotationPracticeButton",
                new Vector2(195f, -455f), new Vector2(370f, 78f));
            SetRect(root, detail + "TutorialRewardExchangePracticeButton",
                new Vector2(-195f, -550f), new Vector2(370f, 78f));
            SetRect(root, detail + "TutorialJumpPracticeButton",
                new Vector2(195f, -550f), new Vector2(370f, 78f));
            SetButtonLabel(root,
                detail + "TutorialBlindPracticeButton", 28);
            SetButtonLabel(root,
                detail + "TutorialFogPracticeButton", 28);
            SetButtonLabel(root,
                detail + "TutorialUndoPracticeButton", 28);
            SetButtonLabel(root,
                detail + "TutorialRotationPracticeButton", 28);
            SetButtonLabel(root,
                detail + "TutorialRewardExchangePracticeButton", 28);
            SetButtonLabel(root,
                detail + "TutorialJumpPracticeButton", 28);
            SetRect(root, detail + "BackToRuleListButton",
                new Vector2(0f, -660f), new Vector2(560f, 84f));
            SetButtonLabel(root,
                detail + "BackToRuleListButton", 29);

            SetRect(root, dialog + "AcknowledgeButton",
                new Vector2(0f, -585f), new Vector2(560f, 90f));
            SetRect(root, dialog + "CloseButton",
                new Vector2(0f, -710f), new Vector2(560f, 90f));
            SetButtonLabel(root, dialog + "AcknowledgeButton", 31);
            SetButtonLabel(root, dialog + "CloseButton", 31);
        }

        private static void ConfigureStageCardLayout(
            GameObject root,
            string buttonPath,
            int gridSize)
        {
            RectTransform button = RequireRect(root, buttonPath);
            Text[] labels = button.GetComponentsInChildren<Text>(true);
            foreach (Text label in labels)
            {
                if (label.gameObject.name == "StageCardCaption")
                {
                    SetRect(label.rectTransform,
                        new Vector2(0f, -137f),
                        new Vector2(240f, 42f));
                    label.fontSize = 27;
                    label.color = PuzzleUiTheme.DefaultSecondaryText;
                    continue;
                }

                if (!HasAncestorNamed(label.transform, "StageMiniBoard"))
                {
                    SetRect(label.rectTransform,
                        new Vector2(0f, 135f),
                        new Vector2(240f, 48f));
                    label.fontSize = 34;
                    label.color = PuzzleUiTheme.DefaultPrimaryText;
                }
            }

            Transform miniBoardTransform =
                button.transform.Find("StageMiniBoard");
            if (miniBoardTransform is not RectTransform miniBoard)
            {
                throw new InvalidOperationException(
                    $"{buttonPath}/StageMiniBoard was not found.");
            }

            SetRect(miniBoard, Vector2.zero, new Vector2(190f, 190f));
            GridLayoutGroup grid =
                miniBoard.GetComponent<GridLayoutGroup>();
            if (grid == null)
            {
                throw new InvalidOperationException(
                    $"{buttonPath}/StageMiniBoard has no GridLayoutGroup.");
            }

            const float spacing = 4f;
            const int padding = 8;
            float cell = (190f - (padding * 2f)
                                - (spacing * (gridSize - 1)))
                         / gridSize;
            grid.padding =
                new RectOffset(padding, padding, padding, padding);
            grid.spacing = new Vector2(spacing, spacing);
            grid.cellSize = new Vector2(cell, cell);
            grid.constraintCount = gridSize;
        }

        private static void ConfigureRanking(GameObject root)
        {
            SetRect(root, "TitleText",
                new Vector2(0f, 760f), new Vector2(760f, 96f));
            SetText(root, "TitleText", 54, TextAnchor.MiddleCenter);
            SetRect(root, "CurrentPlayerIdText",
                new Vector2(0f, 665f), new Vector2(820f, 60f));
            SetText(root, "CurrentPlayerIdText",
                25, TextAnchor.MiddleCenter);
            SetRect(root, "MoveSortButton",
                new Vector2(-200f, 555f), new Vector2(350f, 90f));
            SetRect(root, "TimeSortButton",
                new Vector2(200f, 555f), new Vector2(350f, 90f));
            SetRect(root, "Header",
                new Vector2(0f, 450f), new Vector2(850f, 82f));
            SetText(root, "Header/RankHeader", 24, TextAnchor.MiddleCenter);
            SetText(root, "Header/IdHeader", 24, TextAnchor.MiddleCenter);
            SetText(root, "Header/TimeHeader", 24, TextAnchor.MiddleCenter);
            SetText(root, "Header/MoveHeader", 24, TextAnchor.MiddleCenter);
            SetRect(root, "ScrollView",
                new Vector2(0f, -85f), new Vector2(850f, 980f));
            SetText(root, "ScrollView/Viewport/EmptyMessageText",
                27, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, "BackButton",
                new Vector2(0f, -735f), new Vector2(420f, 90f));
        }

        private static void ConfigureResult(GameObject root)
        {
            SetRect(root, "Panel",
                Vector2.zero, new Vector2(780f, 1120f));
            SetRect(root, "Panel/TitleText",
                new Vector2(0f, 455f), new Vector2(700f, 96f));
            SetText(root, "Panel/TitleText",
                54, TextAnchor.MiddleCenter);
            SetRect(root, "Panel/PlayerIdText",
                new Vector2(0f, 335f), new Vector2(680f, 62f));
            SetText(root, "Panel/PlayerIdText",
                25, TextAnchor.MiddleCenter);
            SetRect(root, "Panel/MoveCountText",
                new Vector2(0f, 250f), new Vector2(680f, 68f));
            SetText(root, "Panel/MoveCountText",
                40, TextAnchor.MiddleCenter);
            SetTextColor(
                root,
                "Panel/MoveCountText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root, "Panel/ClearTimeText",
                new Vector2(0f, 165f), new Vector2(680f, 68f));
            SetText(root, "Panel/ClearTimeText",
                40, TextAnchor.MiddleCenter);
            SetTextColor(
                root,
                "Panel/ClearTimeText",
                PuzzleUiTheme.DefaultPrimaryText);
            SetRect(root, "Panel/RankingStatusText",
                new Vector2(0f, 75f), new Vector2(680f, 70f));
            SetText(root, "Panel/RankingStatusText",
                25, TextAnchor.MiddleCenter, wrap: true);
            SetRect(root, "Panel/ProgressionText",
                new Vector2(0f, -45f), new Vector2(680f, 150f));
            SetText(root, "Panel/ProgressionText",
                27, TextAnchor.MiddleCenter, wrap: true,
                verticalOverflow: VerticalWrapMode.Overflow);
            SetRect(root, "Panel/NextStageButton",
                new Vector2(0f, -200f), new Vector2(560f, 96f));
            SetRect(root, "Panel/RestartButton",
                new Vector2(-145f, -320f), new Vector2(270f, 82f));
            SetRect(root, "Panel/RankingButton",
                new Vector2(145f, -320f), new Vector2(270f, 82f));
            SetRect(root, "Panel/MainMenuButton",
                new Vector2(0f, -435f), new Vector2(520f, 82f));
        }

        private static void ConfigureRankingRow(GameObject root)
        {
            RectTransform rowRect = root.GetComponent<RectTransform>();
            if (rowRect == null)
            {
                throw new InvalidOperationException(
                    "RankingRow requires a RectTransform.");
            }
            rowRect.sizeDelta = new Vector2(850f, 80f);

            HorizontalLayoutGroup columns =
                root.GetComponent<HorizontalLayoutGroup>();
            if (columns == null)
            {
                throw new InvalidOperationException(
                    "RankingRow requires its HorizontalLayoutGroup.");
            }
            columns.childControlWidth = true;
            columns.childControlHeight = true;
            columns.childForceExpandWidth = false;
            columns.childForceExpandHeight = true;

            foreach (Text text in root.GetComponentsInChildren<Text>(true))
            {
                text.fontSize = 26;
                text.resizeTextForBestFit = false;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = PuzzleUiTheme.DefaultPrimaryText;
            }
        }

        private static void ConfigureTile(GameObject root)
        {
            Text number = RequireText(root, "NumberText");
            number.fontSize = 72;
            number.resizeTextForBestFit = true;
            number.resizeTextMinSize = 26;
            number.resizeTextMaxSize = 72;
            number.alignment = TextAnchor.MiddleCenter;

            Text marker = RequireText(root, "StateMarkerText");
            marker.fontSize = 26;
            marker.resizeTextForBestFit = true;
            marker.resizeTextMinSize = 18;
            marker.resizeTextMaxSize = 26;
            marker.alignment = TextAnchor.UpperRight;

            Text undoMarker = RequireText(root, "UndoLockMarkerText");
            undoMarker.fontSize = 26;
            undoMarker.resizeTextForBestFit = true;
            undoMarker.resizeTextMinSize = 18;
            undoMarker.resizeTextMaxSize = 26;
            undoMarker.alignment = TextAnchor.UpperLeft;
            undoMarker.color = PuzzleUiTheme.DefaultWarning;
        }

        private static void SetText(
            GameObject root,
            string path,
            int fontSize,
            TextAnchor alignment,
            bool wrap = false,
            VerticalWrapMode verticalOverflow =
                VerticalWrapMode.Truncate)
        {
            Text text = RequireText(root, path);
            text.fontSize = fontSize;
            text.resizeTextForBestFit = false;
            text.alignment = alignment;
            text.horizontalOverflow = wrap
                ? HorizontalWrapMode.Wrap
                : HorizontalWrapMode.Overflow;
            text.verticalOverflow = verticalOverflow;
        }

        private static void SetTextColor(
            GameObject root,
            string path,
            Color color)
        {
            RequireText(root, path).color = color;
        }

        private static void SetButtonLabel(
            GameObject root,
            string buttonPath,
            int fontSize)
        {
            RectTransform buttonRect = RequireRect(root, buttonPath);
            Button button = buttonRect.GetComponent<Button>();
            if (button == null)
            {
                throw new InvalidOperationException(
                    $"{buttonPath} has no Button component.");
            }

            Text label = button.GetComponentInChildren<Text>(true);
            if (label == null)
            {
                throw new InvalidOperationException(
                    $"{buttonPath} has no Text label.");
            }

            label.fontSize = fontSize;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 24;
            label.resizeTextMaxSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
        }

        private static void SetEffectEnabled<T>(
            GameObject root,
            string path,
            bool enabled)
            where T : Behaviour
        {
            RectTransform rect = RequireRect(root, path);
            T effect = rect.GetComponent<T>();
            if (effect != null)
            {
                effect.enabled = enabled;
            }
        }

        private static void SetRect(
            GameObject root,
            string path,
            Vector2 position,
            Vector2 size)
        {
            RectTransform rect = RequireRect(root, path);
            SetRect(rect, position, size);
        }

        private static void SetRect(
            RectTransform rect,
            Vector2 position,
            Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetBoardMaximum(
            GameObject root,
            string boardPath,
            float maximumSize)
        {
            RectTransform expectedBoard = RequireRect(root, boardPath);
            foreach (PuzzleBoardView boardView in
                     root.GetComponentsInChildren<PuzzleBoardView>(true))
            {
                SerializedObject serialized = new SerializedObject(boardView);
                SerializedProperty boardPanel =
                    serialized.FindProperty("boardPanel");
                if (boardPanel?.objectReferenceValue != expectedBoard)
                {
                    continue;
                }

                SerializedProperty maximum =
                    serialized.FindProperty("maximumBoardPixelSize");
                if (maximum == null)
                {
                    throw new InvalidOperationException(
                        $"{root.name}/{boardPath} has no maximum board size field.");
                }

                maximum.floatValue = maximumSize;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            throw new InvalidOperationException(
                $"{root.name}/{boardPath} is not connected to PuzzleBoardView.");
        }

        private static RectTransform RequireRect(
            GameObject root,
            string path)
        {
            Transform found = root.transform.Find(path);
            if (found == null)
            {
                throw new InvalidOperationException(
                    $"{root.name} is missing required UI path '{path}'.");
            }

            RectTransform rect = found as RectTransform;
            if (rect == null)
            {
                throw new InvalidOperationException(
                    $"{root.name}/{path} is not a RectTransform.");
            }

            return rect;
        }

        private static Text RequireText(GameObject root, string path)
        {
            RectTransform rect = RequireRect(root, path);
            Text text = rect.GetComponent<Text>();
            if (text == null)
            {
                throw new InvalidOperationException(
                    $"{root.name}/{path} is missing its Text component.");
            }

            return text;
        }

        private static void ValidateTypography(
            GameObject root,
            string prefabPath)
        {
            int textCount = 0;
            foreach (Text text in root.GetComponentsInChildren<Text>(true))
            {
                textCount++;
                if (text.font == null)
                {
                    throw new InvalidOperationException(
                        $"{prefabPath}: {GetHierarchyPath(text.transform)} "
                        + "has no font.");
                }

                string fontPath = AssetDatabase.GetAssetPath(text.font);
                if (!fontPath.StartsWith(
                        SuitFontImporter.SuitRoot + "/",
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"{prefabPath}: {GetHierarchyPath(text.transform)} "
                        + $"still references non-SUIT font '{fontPath}'.");
                }

                if (text.fontStyle != FontStyle.Normal)
                {
                    throw new InvalidOperationException(
                        $"{prefabPath}: {GetHierarchyPath(text.transform)} "
                        + "still uses a synthetic font style.");
                }
            }

            if (textCount == 0)
            {
                throw new InvalidOperationException(
                    $"{prefabPath} unexpectedly contains no Text components.");
            }
        }

        private static string GetHierarchyPath(Transform transform)
        {
            string path = transform.name;
            Transform parent = transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            return path;
        }

        private static bool ContainsIgnoreCase(
            string source,
            string value)
        {
            return source.IndexOf(
                value, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasAncestorNamed(
            Transform transform,
            string ancestorName)
        {
            Transform current = transform.parent;
            while (current != null)
            {
                if (current.name == ancestorName)
                {
                    return true;
                }

                current = current.parent;
            }

            return false;
        }
    }
}
#endif

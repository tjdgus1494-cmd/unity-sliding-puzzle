#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TilePuzzle.Editor
{
    /// <summary>Idempotently adds hard-mode UI to the linked screen prefab assets.</summary>
    public static class HardModeUiPrefabMigration
    {
        private const string MainMenuPrefab =
            "Assets/_project/Prefabs/Screens/MainMenuScreen.prefab";
        private const string PlayerEntryPrefab =
            "Assets/_project/Prefabs/Overlays/PlayerEntryPanel.prefab";
        private const string GameScreenPrefab =
            "Assets/_project/Prefabs/Screens/GameScreen.prefab";
        private const string TilePrefab =
            "Assets/_project/Prefabs/Components/Tile.prefab";
        private const string MainMenuScene =
            "Assets/_project/Scenes/MainMenuScene.unity";
        private const string GameScene =
            "Assets/_project/Scenes/GameScene.unity";

        [InitializeOnLoadMethod]
        private static void ScheduleOpenEditorMigration()
        {
            if (!Application.isBatchMode)
            {
                EditorApplication.delayCall += ApplyTutorialUiIfNeeded;
            }
        }

        public static void RunFromCommandLine()
        {
            BuildPlayerEntryLogout();
            BuildMainMenuDifficultySelection();
            BuildGameHardModeUi();
            SaveLinkedScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HardModeUiPrefabMigration] PASS: linked prefab UI was created.");
        }

        public static void RunMainMenuDifficultyFromCommandLine()
        {
            BuildPlayerEntryLogout();
            BuildMainMenuDifficultySelection();
            Scene main = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(main);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HardModeUiPrefabMigration] PASS: login, main menu, and game setup UI were separated.");
        }

        public static void RunGameHudCleanupFromCommandLine()
        {
            BuildMainMenuDifficultySelection();
            BuildGameHardModeUi();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HardModeUiPrefabMigration] PASS: compact game HUD was created.");
        }

        private static void ApplyTutorialUiIfNeeded()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ApplyTutorialUiIfNeeded;
                return;
            }

            GameObject gamePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                GameScreenPrefab);
            GameObject menuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                MainMenuPrefab);
            bool gameReady = gamePrefab != null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "TutorialExitButton") != null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "TutorialBlindPracticeButton") != null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "TutorialExchangeActionButton") != null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "TutorialJumpActionButton") != null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "RewardBoxInfoPanel") != null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "FullBoardPreviewPerkButton") == null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "ExtraTimePerkButton") == null
                             && FindNamed<Button>(gamePrefab.transform,
                                 "JumpChargePerkButton") == null
                             && IsTutorialCaptionAboveBoard(gamePrefab)
                             && FindNamed<Button>(gamePrefab.transform,
                                 "RankingButton") == null;
            bool menuReady = menuPrefab != null
                             && FindNamed<Button>(menuPrefab.transform,
                                 "TutorialExitButton") != null
                             && FindNamed<Button>(menuPrefab.transform,
                                 "TutorialBlindPracticeButton") != null
                             && FindNamed<Button>(menuPrefab.transform,
                                 "TutorialExchangeActionButton") != null
                             && FindNamed<Button>(menuPrefab.transform,
                                 "TutorialJumpActionButton") != null;
            if (gameReady && menuReady)
            {
                return;
            }

            try
            {
                BuildMainMenuDifficultySelection();
                BuildGameHardModeUi();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(
                    "[HardModeUiPrefabMigration] PASS: tutorial UX prefabs auto-migrated.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static void BuildPlayerEntryLogout()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerEntryPrefab);
            try
            {
                PlayerEntryPanelController controller =
                    root.GetComponent<PlayerEntryPanelController>();
                Transform panel = root.transform.Find("Panel");
                Button newIdTemplate = FindNamed<Button>(root.transform, "NewIdButton");
                Text statusText = FindNamed<Text>(root.transform, "StatusText");
                if (controller == null || panel == null
                    || newIdTemplate == null || statusText == null)
                {
                    throw new InvalidOperationException(
                        "PlayerEntryPanel prefab does not match the expected hierarchy.");
                }

                Button logout = EnsureButtonClone(
                    newIdTemplate, panel, "LogoutButton",
                    new Vector2(0f, -280f), new Vector2(540f, 100f), "로그아웃");
                ConfigureRect(statusText.rectTransform,
                    new Vector2(0f, -410f), new Vector2(680f, 100f));
                SetReference(controller, "logoutButton", logout);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerEntryPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildMainMenuDifficultySelection()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MainMenuPrefab);
            try
            {
                MainMenuScreenController controller =
                    root.GetComponent<MainMenuScreenController>();
                Transform content = root.transform.Find("MainMenuContent");
                Button buttonTemplate = FindNamed<Button>(root.transform, "Stage3Button");
                Text textTemplate = FindNamed<Text>(root.transform, "SelectedStageText");
                if (controller == null || content == null
                    || buttonTemplate == null || textTemplate == null)
                {
                    throw new InvalidOperationException(
                        "MainMenuScreen prefab does not match the expected hierarchy.");
                }

                Transform setupPanel = EnsurePanel(
                    root.transform, "GameSetupPanel", new Color32(11, 19, 35, 255));
                Stretch(setupPanel as RectTransform);
                setupPanel.SetAsLastSibling();

                Transform stagePanel = content.Find("StageSelectionPanel")
                                       ?? setupPanel.Find("StageSelectionPanel");
                if (stagePanel == null)
                {
                    throw new InvalidOperationException(
                        "MainMenuScreen prefab is missing StageSelectionPanel.");
                }
                stagePanel.SetParent(setupPanel, false);
                ConfigureRect(stagePanel as RectTransform,
                    new Vector2(0f, 350f), new Vector2(760f, 240f));

                Transform legacyPanel = content.Find("ModeSelectionPanel")
                                        ?? setupPanel.Find("ModeSelectionPanel");
                Transform panel = content.Find("DifficultySelectionPanel")
                                  ?? setupPanel.Find("DifficultySelectionPanel")
                                  ?? legacyPanel;
                if (panel == null)
                {
                    panel = EnsureRectChild(setupPanel, "DifficultySelectionPanel");
                }
                panel.name = "DifficultySelectionPanel";
                panel.SetParent(setupPanel, false);

                RenameChild(panel, "SelectedModeText", "SelectedDifficultyText");
                RenameChild(panel, "NormalModeButton", "Difficulty1Button");
                RenameChild(panel, "HardModeButton", "Difficulty2Button");

                Text selectedDifficulty = EnsureTextClone(
                    textTemplate, panel, "SelectedDifficultyText",
                    new Vector2(0f, 145f), new Vector2(720f, 125f),
                    "난이도 1 · 일반\n기본 규칙\n기본 슬라이딩 퍼즐", 26);
                Button difficulty1 = EnsureButtonClone(
                    buttonTemplate, panel, "Difficulty1Button",
                    new Vector2(-175f, 35f), new Vector2(330f, 72f),
                    "난이도 1 | 일반");
                Button difficulty2 = EnsureButtonClone(
                    buttonTemplate, panel, "Difficulty2Button",
                    new Vector2(175f, 35f), new Vector2(330f, 72f),
                    "난이도 2 | 기억");
                Button difficulty3 = EnsureButtonClone(
                    buttonTemplate, panel, "Difficulty3Button",
                    new Vector2(-175f, -55f), new Vector2(330f, 72f),
                    "난이도 3 | 탐색");
                Button difficulty4 = EnsureButtonClone(
                    buttonTemplate, panel, "Difficulty4Button",
                    new Vector2(175f, -55f), new Vector2(330f, 72f),
                    "난이도 4 | 혼란");
                Button ruleDetails = EnsureButtonClone(
                    buttonTemplate, panel, "RuleDetailsButton",
                    new Vector2(0f, -150f), new Vector2(440f, 65f),
                    "체험형 튜토리얼");
                EnsureTextClone(textTemplate, panel, "DifficultyNoticeText",
                    new Vector2(0f, -220f), new Vector2(720f, 40f),
                    "보드 크기와 난이도는 서로 독립적으로 선택됩니다.", 20);

                ConfigureRect(panel as RectTransform, new Vector2(0f, -5f),
                    new Vector2(760f, 470f));
                Text setupTitle = EnsureTextClone(
                    textTemplate, setupPanel, "GameSetupTitleText",
                    new Vector2(0f, 650f), new Vector2(760f, 80f),
                    "게임 설정", 42);
                setupTitle.fontStyle = FontStyle.Bold;
                Button setupConfirm = EnsureButtonClone(
                    buttonTemplate, setupPanel, "SetupConfirmButton",
                    new Vector2(0f, -350f), new Vector2(560f, 105f),
                    "이 설정으로 시작");
                Button setupBack = EnsureButtonClone(
                    buttonTemplate, setupPanel, "SetupBackButton",
                    new Vector2(0f, -490f), new Vector2(560f, 100f),
                    "메인 메뉴로 돌아가기");
                setupPanel.gameObject.SetActive(false);

                Move(content, "StartButton", new Vector2(0f, 90f));
                Move(content, "RankingButton", new Vector2(0f, -70f));
                Move(content, "ReturnToLoginButton", new Vector2(0f, -230f));
                Transform legacyLogout = content.Find("LogoutButton");
                if (legacyLogout != null)
                {
                    UnityEngine.Object.DestroyImmediate(legacyLogout.gameObject);
                }

                SetReference(controller, "gameSetupPanel", setupPanel.gameObject);
                SetReference(controller, "setupConfirmButton", setupConfirm);
                SetReference(controller, "setupBackButton", setupBack);
                SetReference(controller, "difficulty1Button", difficulty1);
                SetReference(controller, "difficulty2Button", difficulty2);
                SetReference(controller, "difficulty3Button", difficulty3);
                SetReference(controller, "difficulty4Button", difficulty4);
                SetReference(controller, "selectedDifficultyText", selectedDifficulty);
                HardRuleGuidePanelController guidePanel = EnsureHardRuleGuidePanel(
                    root.transform, buttonTemplate, textTemplate);
                SetReference(controller, "ruleDetailsButton", ruleDetails);
                SetReference(controller, "hardRuleGuidePanel", guidePanel);
                guidePanel.gameObject.SetActive(false);
                guidePanel.transform.SetAsLastSibling();
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void BuildGameHardModeUi()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameScreenPrefab);
            try
            {
                GameScreenController controller = root.GetComponent<GameScreenController>();
                Button buttonTemplate = FindNamed<Button>(root.transform, "ContextActionButton")
                                        ?? FindNamed<Button>(root.transform, "HintButton");
                Text textTemplate = FindNamed<Text>(root.transform, "GuideText");
                if (controller == null || buttonTemplate == null || textTemplate == null)
                {
                    throw new InvalidOperationException(
                        "GameScreen prefab does not match the expected hierarchy.");
                }

                Transform hud = EnsureRectChild(root.transform, "HardModeHud");
                Stretch(hud as RectTransform);
                DestroyChild(root.transform, "RankingButton");
                Text mode = EnsureTextClone(textTemplate, hud, "GameModeText",
                    new Vector2(0f, 885f), new Vector2(340f, 45f), "모드: HARD", 25);
                Text remaining = EnsureTextClone(textTemplate, hud, "RemainingTimeText",
                    new Vector2(0f, 835f), new Vector2(360f, 45f), "남은 시간 00:00", 28);
                DestroyChild(hud, "ExchangeUsesText");
                DestroyChild(hud, "RewardGuideText");
                DestroyChild(hud, "SelectedPerkText");
                DestroyChild(hud, "JumpUsesText");
                DestroyChild(hud, "BlindCountdownText");
                DestroyChild(hud, "RotationCountdownText");
                DestroyChild(hud, "RuleGuideButton");
                Text status = EnsureTextClone(textTemplate, hud, "HardStatusText",
                    new Vector2(0f, -350f), new Vector2(900f, 60f), string.Empty, 23);
                Text ruleToast = EnsureTextClone(textTemplate, hud, "RuleToastText",
                    new Vector2(0f, -275f), new Vector2(880f, 90f), string.Empty, 24);
                ruleToast.fontStyle = FontStyle.Bold;

                Button exchange = EnsureButtonClone(buttonTemplate, hud, "ExchangeButton",
                    new Vector2(-250f, -420f), new Vector2(230f, 70f), "숫자 교환");
                Button jump = EnsureButtonClone(buttonTemplate, hud, "JumpButton",
                    new Vector2(250f, -420f), new Vector2(230f, 70f), "점프");
                Button cancel = EnsureButtonClone(buttonTemplate, hud, "SpecialCancelButton",
                    new Vector2(-150f, -500f), new Vector2(260f, 65f), "취소");
                Button confirm = EnsureButtonClone(buttonTemplate, hud, "SpecialConfirmButton",
                    new Vector2(150f, -500f), new Vector2(260f, 65f), "확인");
                cancel.gameObject.SetActive(false);
                confirm.gameObject.SetActive(false);
                exchange.gameObject.SetActive(false);
                jump.gameObject.SetActive(false);
                ruleToast.gameObject.SetActive(false);

                Move(root.transform, "HintStatusText", new Vector2(0f, -505f));
                buttonTemplate.name = "ContextActionButton";
                Text contextActionLabel = buttonTemplate.GetComponentInChildren<Text>(true);
                if (contextActionLabel != null) contextActionLabel.text = "힌트 보기";
                ConfigureRect(buttonTemplate.GetComponent<RectTransform>(),
                    new Vector2(320f, 810f), new Vector2(180f, 80f));
                Move(root.transform, "ShuffleButton", new Vector2(0f, -600f));
                Move(root.transform, "MainMenuButton", new Vector2(0f, -720f));

                Transform overlay = EnsurePanel(root.transform, "StartPerkOverlay",
                    new Color32(8, 14, 28, 245));
                Stretch(overlay as RectTransform);
                Text overlayTitle = EnsureTextClone(textTemplate, overlay, "TitleText",
                    new Vector2(0f, 720f), new Vector2(800f, 80f),
                    "하드 모드 설정", 38);
                overlayTitle.fontStyle = FontStyle.Bold;
                EnsureTextClone(textTemplate, overlay, "DescriptionText",
                    new Vector2(0f, 640f), new Vector2(860f, 90f),
                    "난이도에 맞는 규칙이 자동 적용됩니다.\n게임 시작 시 전체 보드를 5초간 공개합니다.", 24);

                Text hardDifficulty = EnsureTextClone(textTemplate, overlay,
                    "HardDifficultyText", new Vector2(0f, 535f),
                    new Vector2(820f, 60f), "난이도 2 · 기억", 30);
                hardDifficulty.fontStyle = FontStyle.Bold;
                Text officialRules = EnsureTextClone(textTemplate, overlay,
                    "OfficialRulesText", new Vector2(0f, 465f),
                    new Vector2(860f, 70f), "자동 적용 규칙: 블라인드", 23);

                RenameChild(overlay, "RuleTitleText", "BalanceRuleTitleText");
                Text ruleTitle = EnsureTextClone(textTemplate, overlay,
                    "BalanceRuleTitleText", new Vector2(0f, 385f),
                    new Vector2(800f, 55f), "밸런스 테스트 규칙 (복수 선택)", 28);
                ruleTitle.fontStyle = FontStyle.Bold;
                Button blindRule = EnsureButtonClone(buttonTemplate, overlay,
                    "BlindRuleButton", new Vector2(-210f, 300f),
                    new Vector2(380f, 80f), "블라인드 +15초");
                Button fogRule = EnsureButtonClone(buttonTemplate, overlay,
                    "FogRuleButton", new Vector2(210f, 300f),
                    new Vector2(380f, 80f), "주변 시야 +20초");
                Button undoRule = EnsureButtonClone(buttonTemplate, overlay,
                    "UndoRuleButton", new Vector2(-210f, 205f),
                    new Vector2(380f, 80f), "즉시 되돌리기 금지 +5초");
                Button rotationRule = EnsureButtonClone(buttonTemplate, overlay,
                    "RotationRuleButton", new Vector2(210f, 205f),
                    new Vector2(380f, 80f), "30초마다 회전 +15초");

                Text perkTitle = EnsureTextClone(textTemplate, overlay, "PerkTitleText",
                    new Vector2(0f, 25f), new Vector2(800f, 55f),
                    "노란 보상 상자", 28);
                perkTitle.fontStyle = FontStyle.Bold;
                Button guidePreview = EnsureButtonClone(buttonTemplate, overlay,
                    "BalanceGuidePreviewButton", new Vector2(-210f, 110f),
                    new Vector2(380f, 64f), "규칙 안내 미리 보기");
                Button guideReset = EnsureButtonClone(buttonTemplate, overlay,
                    "BalanceGuideResetButton", new Vector2(210f, 110f),
                    new Vector2(380f, 64f), "안내 확인 상태 초기화");
                DestroyChild(overlay, "FullBoardPreviewPerkButton");
                DestroyChild(overlay, "ExtraTimePerkButton");
                RenameChild(overlay, "StartBonusInfoButton", "RewardBoxInfoPanel");
                RenameChild(overlay, "JumpChargePerkButton", "RewardBoxInfoPanel");
                Button rewardBoxInfo = EnsureButtonClone(buttonTemplate, overlay,
                    "RewardBoxInfoPanel", new Vector2(0f, -65f),
                    new Vector2(740f, 105f),
                    "노란 선물상자는 이동 후에도 상자 표시가 유지됩니다.\n"
                    + "정답 위치에 맞히면 숫자 교환 1회를 획득합니다.");
                rewardBoxInfo.interactable = false;
                ColorBlock rewardBoxColors = rewardBoxInfo.colors;
                rewardBoxColors.disabledColor = new Color32(255, 216, 64, 255);
                rewardBoxInfo.colors = rewardBoxColors;
                Text rewardBoxText = rewardBoxInfo.GetComponentInChildren<Text>(true);
                if (rewardBoxText != null)
                {
                    rewardBoxText.color = new Color32(74, 44, 0, 255);
                }
                Text setupSummary = EnsureTextClone(textTemplate, overlay,
                    "HardSetupSummaryText", new Vector2(0f, -185f),
                    new Vector2(880f, 100f),
                    "선택 규칙: 없음\n제한 시간: 03:00  |  시작 시 전체 5초 공개", 23);
                Button setupConfirm = EnsureButtonClone(buttonTemplate, overlay,
                    "HardSetupConfirmButton", new Vector2(0f, -310f),
                    new Vector2(520f, 85f), "이 설정으로 시작");
                setupConfirm.interactable = true;
                guidePreview.gameObject.SetActive(false);
                guideReset.gameObject.SetActive(false);

                HardRuleGuidePanelController guidePanel = EnsureHardRuleGuidePanel(
                    root.transform, buttonTemplate, textTemplate);

                SetReference(controller, "hardModeHud", hud.gameObject);
                SetReference(controller, "gameModeText", mode);
                SetReference(controller, "remainingTimeText", remaining);
                SetReference(controller, "contextActionButton", buttonTemplate);
                SetReference(controller, "contextActionButtonText", contextActionLabel);
                SetReference(controller, "hardStatusText", status);
                SetReference(controller, "exchangeButton", exchange);
                SetReference(controller, "jumpButton", jump);
                SetReference(controller, "specialCancelButton", cancel);
                SetReference(controller, "specialConfirmButton", confirm);
                SetReference(controller, "ruleToastText", ruleToast);
                SetReference(controller, "startPerkOverlay", overlay.gameObject);
                SetReference(controller, "hardDifficultyText", hardDifficulty);
                SetReference(controller, "officialRulesText", officialRules);
                SetReference(controller, "fullBoardPreviewPerkButton", null);
                SetReference(controller, "extraTimePerkButton", null);
                SetReference(controller, "rewardBoxInfoPanel", rewardBoxInfo);
                SetReference(controller, "blindRuleButton", blindRule);
                SetReference(controller, "fogRuleButton", fogRule);
                SetReference(controller, "undoRuleButton", undoRule);
                SetReference(controller, "rotationRuleButton", rotationRule);
                SetReference(controller, "balanceRuleTitleText", ruleTitle);
                SetReference(controller, "hardSetupSummaryText", setupSummary);
                SetReference(controller, "hardSetupConfirmButton", setupConfirm);
                SetReference(controller, "balanceGuidePreviewButton", guidePreview);
                SetReference(controller, "balanceGuideResetButton", guideReset);
                SetReference(controller, "hardRuleGuidePanel", guidePanel);

                hud.gameObject.SetActive(false);
                overlay.gameObject.SetActive(false);
                overlay.SetAsLastSibling();
                guidePanel.gameObject.SetActive(false);
                guidePanel.transform.SetAsLastSibling();
                PrefabUtility.SaveAsPrefabAsset(root, GameScreenPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SaveLinkedScenes()
        {
            Scene main = EditorSceneManager.OpenScene(MainMenuScene, OpenSceneMode.Single);
            EditorSceneManager.SaveScene(main);
            Scene game = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            foreach (GameObject root in game.GetRootGameObjects())
            {
                GameFlowController flow = root.GetComponentInChildren<GameFlowController>(true);
                if (flow == null) continue;
                var serialized = new SerializedObject(flow);
                SerializedProperty hardConfig = serialized.FindProperty("hardModeConfig");
                if (hardConfig != null)
                {
                    hardConfig.FindPropertyRelative("baseTime3x3").floatValue = 180f;
                    hardConfig.FindPropertyRelative("baseTime4x4").floatValue = 300f;
                    hardConfig.FindPropertyRelative("baseTime5x5").floatValue = 600f;
                    hardConfig.FindPropertyRelative("blindChangeInterval").floatValue = 10f;
                    hardConfig.FindPropertyRelative("fullBoardPreviewDuration").floatValue = 5f;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                break;
            }
            EditorSceneManager.SaveScene(game);
        }

        private static Transform EnsureRectChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return existing;
            var created = new GameObject(name, typeof(RectTransform));
            created.layer = 5;
            created.transform.SetParent(parent, false);
            return created.transform;
        }

        private static HardRuleGuidePanelController EnsureHardRuleGuidePanel(
            Transform parent,
            Button buttonTemplate,
            Text textTemplate)
        {
            Transform overlay = EnsurePanel(
                parent, "HardRuleGuidePanel", new Color32(3, 8, 18, 248));
            Stretch(overlay as RectTransform);
            HardRuleGuidePanelController controller =
                overlay.GetComponent<HardRuleGuidePanelController>()
                ?? overlay.gameObject.AddComponent<HardRuleGuidePanelController>();

            Transform dialog = EnsurePanel(
                overlay, "Dialog", new Color32(17, 28, 48, 255));
            ConfigureRect(dialog as RectTransform, Vector2.zero, new Vector2(900f, 1600f));

            Text title = EnsureTextClone(textTemplate, dialog, "TitleText",
                new Vector2(-100f, 700f), new Vector2(560f, 80f),
                "현재 적용 규칙", 38);
            title.fontStyle = FontStyle.Bold;
            Text difficulty = EnsureTextClone(textTemplate, dialog, "DifficultyText",
                new Vector2(0f, 600f), new Vector2(800f, 100f),
                "난이도 2 · 기억\n블라인드", 26);

            Transform ruleListPage = dialog.Find("RuleListPage")
                                     ?? EnsureRectChild(dialog, "RuleListPage");
            ConfigureRect(ruleListPage as RectTransform,
                new Vector2(0f, 20f), new Vector2(790f, 900f));

            Transform scroll = dialog.Find("ScrollView")
                               ?? ruleListPage.Find("ScrollView")
                               ?? EnsurePanel(
                                   ruleListPage, "ScrollView",
                                   new Color32(9, 17, 31, 255));
            scroll.SetParent(ruleListPage, false);
            ConfigureRect(scroll as RectTransform,
                new Vector2(0f, 345f), new Vector2(720f, 105f));
            ScrollRect scrollRect = scroll.GetComponent<ScrollRect>()
                                    ?? scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            Transform viewport = EnsureRectChild(scroll, "Viewport");
            Stretch(viewport as RectTransform);
            RectMask2D mask = viewport.GetComponent<RectMask2D>()
                              ?? viewport.gameObject.AddComponent<RectMask2D>();
            mask.padding = new Vector4(12f, 12f, 12f, 12f);

            Text body = EnsureTextClone(textTemplate, viewport, "BodyText",
                new Vector2(0f, 0f), new Vector2(670f, 120f),
                "규칙을 누르면 실제 퍼즐 보드로 직접 체험할 수 있습니다.", 22);
            body.alignment = TextAnchor.UpperLeft;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.resizeTextForBestFit = false;
            RectTransform bodyRect = body.rectTransform;
            bodyRect.anchorMin = new Vector2(0.5f, 1f);
            bodyRect.anchorMax = new Vector2(0.5f, 1f);
            bodyRect.pivot = new Vector2(0.5f, 1f);
            bodyRect.anchoredPosition = new Vector2(0f, -20f);
            scrollRect.viewport = viewport as RectTransform;
            scrollRect.content = bodyRect;

            Button basicTab = EnsureButtonClone(
                buttonTemplate, ruleListPage, "TutorialBasicTabButton",
                new Vector2(-235f, 265f), new Vector2(210f, 60f), "기본 조작");
            Button hardTab = EnsureButtonClone(
                buttonTemplate, ruleListPage, "TutorialHardTabButton",
                new Vector2(0f, 265f), new Vector2(210f, 60f), "Hard 규칙");
            Button rewardsTab = EnsureButtonClone(
                buttonTemplate, ruleListPage, "TutorialRewardsTabButton",
                new Vector2(235f, 265f), new Vector2(210f, 60f), "보상과 능력");
            Button basicMove = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideBasicMoveButton",
                new Vector2(0f, 105f), new Vector2(620f, 82f),
                "기본 타일 이동 체험하기");
            Button blindRule = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideBlindRuleButton",
                new Vector2(-175f, 125f), new Vector2(330f, 76f),
                "블라인드 실제 퍼즐로 보기");
            Button fogRule = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideFogRuleButton",
                new Vector2(175f, 125f), new Vector2(330f, 76f),
                "주변 시야 실제 퍼즐로 보기");
            Button undoRule = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideUndoRuleButton",
                new Vector2(-175f, 25f), new Vector2(330f, 76f),
                "즉시 되돌리기 제한 체험하기");
            Button rotationRule = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideRotationRuleButton",
                new Vector2(175f, 25f), new Vector2(330f, 76f),
                "보드 90° 회전 실제로 보기");
            Button rewardTile = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideRewardTileButton",
                new Vector2(0f, 125f), new Vector2(620f, 76f),
                "노란 선물상자 타일 체험하기");
            Button exchangeAbility = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideExchangeAbilityButton",
                new Vector2(0f, 25f), new Vector2(620f, 76f),
                "숫자 교환 체험하기");
            Button jumpAbility = EnsureButtonClone(
                buttonTemplate, ruleListPage, "GuideJumpAbilityButton",
                new Vector2(0f, -75f), new Vector2(620f, 76f),
                "점프 체험하기");
            Button fullTutorial = EnsureButtonClone(
                buttonTemplate, ruleListPage, "FullTutorialButton",
                new Vector2(0f, -285f), new Vector2(620f, 76f),
                "4×4 체험 튜토리얼 열기");

            Button tutorialExit = EnsureButtonClone(
                buttonTemplate, dialog, "TutorialExitButton",
                new Vector2(270f, 745f), new Vector2(300f, 62f),
                "튜토리얼 종료하기");
            tutorialExit.gameObject.SetActive(false);

            Transform detailPage = dialog.Find("RuleDetailPage")
                                   ?? EnsureRectChild(dialog, "RuleDetailPage");
            ConfigureRect(detailPage as RectTransform,
                new Vector2(0f, -20f), new Vector2(790f, 1120f));

            Transform demoBoardArea = detailPage.Find("DemoBoardArea")
                                      ?? EnsureRectChild(detailPage, "DemoBoardArea");
            ConfigureRect(demoBoardArea as RectTransform,
                new Vector2(0f, 115f), new Vector2(620f, 620f));
            PuzzleBoardView demoBoardView =
                demoBoardArea.GetComponent<PuzzleBoardView>()
                ?? demoBoardArea.gameObject.AddComponent<PuzzleBoardView>();

            Transform demoBoardPanel = EnsurePanel(
                demoBoardArea, "BoardPanel", new Color32(9, 17, 31, 255));
            ConfigureRect(demoBoardPanel as RectTransform,
                Vector2.zero, new Vector2(590f, 590f));
            GridLayoutGroup demoGrid =
                demoBoardPanel.GetComponent<GridLayoutGroup>()
                ?? demoBoardPanel.gameObject.AddComponent<GridLayoutGroup>();
            TileView tilePrefab = AssetDatabase.LoadAssetAtPath<TileView>(TilePrefab);
            if (tilePrefab == null)
            {
                throw new InvalidOperationException(
                    $"Hard-rule demo requires the production Tile prefab at {TilePrefab}.");
            }

            SetReference(demoBoardView, "boardPanel", demoBoardPanel as RectTransform);
            SetReference(demoBoardView, "gridLayout", demoGrid);
            SetReference(demoBoardView, "tilePrefab", tilePrefab);
            SetFloat(demoBoardView, "maximumBoardPixelSize", 590f);
            SetFloat(demoBoardView, "padding", 12f);
            SetFloat(demoBoardView, "spacing", 8f);

            Text demoCaption = EnsureTextClone(
                textTemplate, detailPage, "DemoCaptionText",
                new Vector2(0f, 480f), new Vector2(720f, 90f),
                "빈칸 옆 타일을 눌러 규칙을 직접 체험하세요.", 23);
            demoCaption.alignment = TextAnchor.MiddleCenter;
            demoCaption.horizontalOverflow = HorizontalWrapMode.Wrap;
            demoCaption.verticalOverflow = VerticalWrapMode.Truncate;

            Button tutorialExchangeAction = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialExchangeActionButton",
                new Vector2(0f, -245f), new Vector2(220f, 54f),
                "교환");
            tutorialExchangeAction.gameObject.SetActive(false);
            Button tutorialJumpAction = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialJumpActionButton",
                new Vector2(0f, -245f), new Vector2(220f, 54f),
                "점프");
            tutorialJumpAction.gameObject.SetActive(false);

            Button backToList = EnsureButtonClone(
                buttonTemplate, detailPage, "BackToRuleListButton",
                new Vector2(0f, -550f), new Vector2(520f, 74f),
                "규칙 목록으로");
            Button tutorialBlindPractice = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialBlindPracticeButton",
                new Vector2(-235f, -365f), new Vector2(210f, 64f),
                "블라인드");
            Button tutorialFogPractice = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialFogPracticeButton",
                new Vector2(0f, -365f), new Vector2(210f, 64f),
                "주변 시야");
            Button tutorialUndoPractice = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialUndoPracticeButton",
                new Vector2(235f, -365f), new Vector2(210f, 64f),
                "되돌리기 금지");
            Button tutorialRotationPractice = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialRotationPracticeButton",
                new Vector2(-235f, -445f), new Vector2(210f, 64f),
                "90° 회전");
            Button tutorialRewardExchangePractice = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialRewardExchangePracticeButton",
                new Vector2(0f, -445f), new Vector2(210f, 64f),
                "노란 타일 + 교환");
            Button tutorialJumpPractice = EnsureButtonClone(
                buttonTemplate, detailPage, "TutorialJumpPracticeButton",
                new Vector2(235f, -445f), new Vector2(210f, 64f),
                "점프");
            HardRuleGuideDemoController demoController =
                detailPage.GetComponent<HardRuleGuideDemoController>()
                ?? detailPage.gameObject.AddComponent<HardRuleGuideDemoController>();
            SetReference(demoController, "boardView", demoBoardView);
            SetReference(demoController, "captionText", demoCaption);
            SetReference(
                demoController, "exchangeActionButton", tutorialExchangeAction);
            SetReference(
                demoController, "jumpActionButton", tutorialJumpAction);

            Button acknowledge = EnsureButtonClone(
                buttonTemplate, dialog, "AcknowledgeButton",
                new Vector2(0f, -535f), new Vector2(520f, 80f), "이해했어요");
            Button close = EnsureButtonClone(
                buttonTemplate, dialog, "CloseButton",
                new Vector2(0f, -640f), new Vector2(520f, 80f), "닫기");

            SetReference(controller, "titleText", title);
            SetReference(controller, "difficultyText", difficulty);
            SetReference(controller, "bodyText", body);
            SetReference(controller, "scrollRect", scrollRect);
            SetReference(controller, "acknowledgeButton", acknowledge);
            SetReference(controller, "closeButton", close);
            SetReference(controller, "ruleListPage", ruleListPage.gameObject);
            SetReference(controller, "basicMoveButton", basicMove);
            SetReference(controller, "blindRuleButton", blindRule);
            SetReference(controller, "fogRuleButton", fogRule);
            SetReference(controller, "undoRuleButton", undoRule);
            SetReference(controller, "rotationRuleButton", rotationRule);
            SetReference(controller, "rewardTileButton", rewardTile);
            SetReference(controller, "exchangeAbilityButton", exchangeAbility);
            SetReference(controller, "jumpAbilityButton", jumpAbility);
            SetReference(controller, "fullTutorialButton", fullTutorial);
            SetReference(controller, "basicTabButton", basicTab);
            SetReference(controller, "hardRulesTabButton", hardTab);
            SetReference(controller, "rewardsTabButton", rewardsTab);
            SetReference(controller, "tutorialExitButton", tutorialExit);
            SetReference(
                controller,
                "tutorialBlindPracticeButton",
                tutorialBlindPractice);
            SetReference(
                controller,
                "tutorialFogPracticeButton",
                tutorialFogPractice);
            SetReference(
                controller,
                "tutorialUndoPracticeButton",
                tutorialUndoPractice);
            SetReference(
                controller,
                "tutorialRotationPracticeButton",
                tutorialRotationPractice);
            SetReference(
                controller,
                "tutorialRewardExchangePracticeButton",
                tutorialRewardExchangePractice);
            SetReference(
                controller,
                "tutorialJumpPracticeButton",
                tutorialJumpPractice);
            SetReference(controller, "ruleDetailPage", detailPage.gameObject);
            SetReference(controller, "demoController", demoController);
            SetReference(controller, "backToRuleListButton", backToList);
            ruleListPage.gameObject.SetActive(true);
            detailPage.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            return controller;
        }

        private static Transform EnsurePanel(Transform parent, string name, Color color)
        {
            Transform panel = parent.Find(name) ?? EnsureRectChild(parent, name);
            Image image = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return panel;
        }

        private static Text EnsureTextClone(
            Text template,
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            string value,
            int fontSize)
        {
            Transform existing = parent.Find(name);
            GameObject instance = existing != null
                ? existing.gameObject
                : UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            instance.name = name;
            Text text = instance.GetComponent<Text>();
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            ConfigureRect(text.rectTransform, position, size);
            instance.SetActive(true);
            return text;
        }

        private static Button EnsureButtonClone(
            Button template,
            Transform parent,
            string name,
            Vector2 position,
            Vector2 size,
            string label)
        {
            Transform existing = parent.Find(name);
            GameObject instance = existing != null
                ? existing.gameObject
                : UnityEngine.Object.Instantiate(template.gameObject, parent, false);
            instance.name = name;
            Button button = instance.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.interactable = true;
            ConfigureRect(button.GetComponent<RectTransform>(), position, size);
            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null)
            {
                text.text = label;
                text.fontSize = Mathf.Min(text.fontSize, 28);
            }
            instance.SetActive(true);
            return button;
        }

        private static void ConfigureRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        private static void Move(Transform parent, string childName, Vector2 position)
        {
            RectTransform rect = parent.Find(childName) as RectTransform;
            if (rect != null) rect.anchoredPosition = position;
        }

        private static void RenameChild(Transform parent, string oldName, string newName)
        {
            if (parent == null || parent.Find(newName) != null) return;
            Transform child = parent.Find(oldName);
            if (child != null) child.name = newName;
        }

        private static void DestroyChild(Transform parent, string name)
        {
            Transform child = parent?.Find(name);
            if (child != null)
            {
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new MissingFieldException(target.GetType().Name, field);
            }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(UnityEngine.Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new MissingFieldException(target.GetType().Name, field);
            }
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T FindNamed<T>(Transform root, string name) where T : Component
        {
            if (root == null) return null;
            T[] components = root.GetComponentsInChildren<T>(true);
            for (int index = 0; index < components.Length; index++)
            {
                if (components[index].gameObject.name == name)
                {
                    return components[index];
                }
            }
            return null;
        }

        private static bool IsTutorialCaptionAboveBoard(GameObject prefab)
        {
            Text caption = FindNamed<Text>(prefab.transform, "DemoCaptionText");
            Transform boardArea = FindNamed<Transform>(
                prefab.transform, "DemoBoardArea");
            if (caption == null || boardArea == null)
            {
                return false;
            }
            RectTransform boardRect = boardArea as RectTransform;
            return boardRect != null
                   && caption.rectTransform.anchoredPosition.y
                   > boardRect.anchoredPosition.y
                     + boardRect.sizeDelta.y * 0.5f;
        }
    }
}
#endif

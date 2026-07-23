using System;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    /// <summary>
    /// Current-rule modal plus a separate, record-free interactive tutorial overlay.
    /// </summary>
    public sealed class HardRuleGuidePanelController : MonoBehaviour
    {
        private enum TutorialTab
        {
            Basic,
            HardRules,
            Rewards
        }

        private const string BodyTopSpacer = "\n";
        private const float BodyBottomPadding = 36f;

        [SerializeField] private Text titleText;
        [SerializeField] private Text difficultyText;
        [SerializeField] private Text bodyText;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Button acknowledgeButton;
        [SerializeField] private Button closeButton;
        [Header("Interactive Rule Pages")]
        [SerializeField] private GameObject ruleListPage;
        [SerializeField] private Button basicMoveButton;
        [SerializeField] private Button blindRuleButton;
        [SerializeField] private Button fogRuleButton;
        [SerializeField] private Button undoRuleButton;
        [SerializeField] private Button rotationRuleButton;
        [SerializeField] private Button rewardTileButton;
        [SerializeField] private Button exchangeAbilityButton;
        [SerializeField] private Button jumpAbilityButton;
        [SerializeField] private Button fullTutorialButton;
        [SerializeField] private Button basicTabButton;
        [SerializeField] private Button hardRulesTabButton;
        [SerializeField] private Button rewardsTabButton;
        [SerializeField] private Button tutorialExitButton;
        [Header("4x4 Tutorial Practice Selector")]
        [SerializeField] private Button tutorialBlindPracticeButton;
        [SerializeField] private Button tutorialFogPracticeButton;
        [SerializeField] private Button tutorialUndoPracticeButton;
        [SerializeField] private Button tutorialRotationPracticeButton;
        [SerializeField] private Button tutorialRewardExchangePracticeButton;
        [SerializeField] private Button tutorialJumpPracticeButton;
        [SerializeField] private GameObject ruleDetailPage;
        [SerializeField] private HardRuleGuideDemoController demoController;
        [SerializeField] private Button backToRuleListButton;

        public event Action Acknowledged;
        public event Action Closed;

        public bool IsVisible => gameObject.activeSelf;
        public bool IsFullTutorialVisible => IsVisible && showingFullTutorial;

        private GameDifficulty currentDifficulty;
        private HardRuleModifier currentRules;
        private RuntimeHardModeConfig currentConfig;
        private bool currentAcknowledgementRequired;
        private string currentHeading;
        private int currentGridSize = StageCatalog.StageOneGridSize;
        private bool showingFullTutorial;
        private TutorialTab currentTab;

        private void Awake()
        {
            acknowledgeButton?.onClick.AddListener(HandleAcknowledged);
            closeButton?.onClick.AddListener(HandleClosed);
            tutorialExitButton?.onClick.AddListener(HandleClosed);
            fullTutorialButton?.onClick.AddListener(EnterFullTutorial);
            tutorialBlindPracticeButton?.onClick.AddListener(HandleBlindRuleSelected);
            tutorialFogPracticeButton?.onClick.AddListener(HandleFogRuleSelected);
            tutorialUndoPracticeButton?.onClick.AddListener(HandleUndoRuleSelected);
            tutorialRotationPracticeButton?.onClick.AddListener(
                HandleRotationRuleSelected);
            tutorialRewardExchangePracticeButton?.onClick.AddListener(
                HandleRewardTileSelected);
            tutorialJumpPracticeButton?.onClick.AddListener(HandleJumpSelected);
            basicMoveButton?.onClick.AddListener(HandleBasicMoveSelected);
            blindRuleButton?.onClick.AddListener(HandleBlindRuleSelected);
            fogRuleButton?.onClick.AddListener(HandleFogRuleSelected);
            undoRuleButton?.onClick.AddListener(HandleUndoRuleSelected);
            rotationRuleButton?.onClick.AddListener(HandleRotationRuleSelected);
            rewardTileButton?.onClick.AddListener(HandleRewardTileSelected);
            exchangeAbilityButton?.onClick.AddListener(HandleExchangeSelected);
            jumpAbilityButton?.onClick.AddListener(HandleJumpSelected);
            backToRuleListButton?.onClick.AddListener(ShowListPage);
        }

        private void OnDestroy()
        {
            acknowledgeButton?.onClick.RemoveListener(HandleAcknowledged);
            closeButton?.onClick.RemoveListener(HandleClosed);
            tutorialExitButton?.onClick.RemoveListener(HandleClosed);
            fullTutorialButton?.onClick.RemoveListener(EnterFullTutorial);
            tutorialBlindPracticeButton?.onClick.RemoveListener(
                HandleBlindRuleSelected);
            tutorialFogPracticeButton?.onClick.RemoveListener(HandleFogRuleSelected);
            tutorialUndoPracticeButton?.onClick.RemoveListener(HandleUndoRuleSelected);
            tutorialRotationPracticeButton?.onClick.RemoveListener(
                HandleRotationRuleSelected);
            tutorialRewardExchangePracticeButton?.onClick.RemoveListener(
                HandleRewardTileSelected);
            tutorialJumpPracticeButton?.onClick.RemoveListener(HandleJumpSelected);
            basicMoveButton?.onClick.RemoveListener(HandleBasicMoveSelected);
            blindRuleButton?.onClick.RemoveListener(HandleBlindRuleSelected);
            fogRuleButton?.onClick.RemoveListener(HandleFogRuleSelected);
            undoRuleButton?.onClick.RemoveListener(HandleUndoRuleSelected);
            rotationRuleButton?.onClick.RemoveListener(HandleRotationRuleSelected);
            rewardTileButton?.onClick.RemoveListener(HandleRewardTileSelected);
            exchangeAbilityButton?.onClick.RemoveListener(HandleExchangeSelected);
            jumpAbilityButton?.onClick.RemoveListener(HandleJumpSelected);
            backToRuleListButton?.onClick.RemoveListener(ShowListPage);
        }

        public void Show(
            GameDifficulty difficulty,
            HardRuleModifier rules,
            RuntimeHardModeConfig config,
            bool acknowledgementRequired,
            string heading = null,
            int gridSize = StageCatalog.StageOneGridSize)
        {
            CaptureContext(difficulty, rules, config, gridSize);
            currentAcknowledgementRequired = acknowledgementRequired;
            currentHeading = heading;
            showingFullTutorial = false;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            ShowListPage();
        }

        public void ShowTutorial(
            GameDifficulty difficulty,
            RuntimeHardModeConfig config,
            int gridSize = StageCatalog.StageOneGridSize)
        {
            CaptureContext(
                difficulty,
                HardRuleModifier.All,
                config,
                StageCatalog.StageTwoGridSize);
            currentAcknowledgementRequired = false;
            currentHeading = "4×4 체험 튜토리얼";
            showingFullTutorial = true;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            if (!TryShowTopic(PuzzleTutorialTopic.Blind))
            {
                HandleClosed();
            }
        }

        private void CaptureContext(
            GameDifficulty difficulty,
            HardRuleModifier rules,
            RuntimeHardModeConfig config,
            int gridSize)
        {
            currentDifficulty = difficulty;
            currentRules = rules & HardRuleModifier.All;
            currentConfig = config;
            currentGridSize = StageConfig.IsSupportedGridSize(gridSize)
                ? gridSize
                : StageCatalog.StageOneGridSize;
        }

        private void EnterFullTutorial()
        {
            currentGridSize = StageCatalog.StageTwoGridSize;
            showingFullTutorial = true;
            currentAcknowledgementRequired = false;
            TryShowTopic(PuzzleTutorialTopic.Blind);
        }

        private void ShowListPage()
        {
            if (showingFullTutorial)
            {
                TryShowTopic(PuzzleTutorialTopic.Blind);
                return;
            }

            demoController?.HideRule();
            ruleDetailPage?.SetActive(false);
            ruleListPage?.SetActive(true);
            SetTutorialPracticeButtons(false, PuzzleTutorialTopic.Blind);
            ShowCurrentRules();
            Canvas.ForceUpdateCanvases();
            ResetBodyLayoutToTop();
        }

        private void ShowCurrentRules()
        {
            if (titleText != null)
            {
                titleText.text = string.IsNullOrWhiteSpace(currentHeading)
                    ? (currentAcknowledgementRequired
                        ? "처음 만나는 하드 규칙"
                        : "현재 적용 규칙")
                    : currentHeading;
            }
            if (difficultyText != null)
            {
                difficultyText.text = GameDifficultyCatalog.GetDisplayName(currentDifficulty)
                                      + "\n"
                                      + (currentRules == HardRuleModifier.None
                                          ? "기본 슬라이딩 퍼즐"
                                          : HardRuleGuideCatalog.GetRuleNameSummary(currentRules));
            }
            if (bodyText != null)
            {
                bodyText.text = BodyTopSpacer
                                + "현재 게임에 적용되는 항목만 표시합니다. "
                                + "버튼을 누르면 실제 타일로 짧게 체험할 수 있습니다.";
            }

            SetActive(basicMoveButton, currentRules == HardRuleModifier.None);
            SetRuleButtonVisible(blindRuleButton, HardRuleModifier.Blind);
            SetRuleButtonVisible(fogRuleButton, HardRuleModifier.Fog);
            SetRuleButtonVisible(undoRuleButton, HardRuleModifier.ImmediateUndoLock);
            SetRuleButtonVisible(rotationRuleButton, HardRuleModifier.Rotation);
            SetActive(rewardTileButton, false);
            SetActive(exchangeAbilityButton, false);
            SetActive(jumpAbilityButton, false);
            SetActive(fullTutorialButton, true);
            SetActive(basicTabButton, false);
            SetActive(hardRulesTabButton, false);
            SetActive(rewardsTabButton, false);
            SetActive(tutorialExitButton, false);
            SetActive(closeButton, true);
            SetActive(acknowledgeButton, currentAcknowledgementRequired);

            if (closeButton != null)
            {
                Text label = closeButton.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = currentAcknowledgementRequired ? "나중에" : "돌아가기";
                }
            }
        }

        private void ShowTutorialTab(TutorialTab tab)
        {
            currentTab = tab;
            if (titleText != null) titleText.text = "체험형 튜토리얼";
            if (difficultyText != null)
            {
                difficultyText.text =
                    "독립 연습 보드 · 기록, 제한 시간, 이동 횟수에 영향 없음";
            }
            if (bodyText != null)
            {
                bodyText.text = BodyTopSpacer
                                + "기능 설명과 해야 할 행동을 확인한 뒤 "
                                + "실제 Tile.prefab 연습 보드를 직접 움직여 보세요.";
            }

            SetActive(basicTabButton, true);
            SetActive(hardRulesTabButton, true);
            SetActive(rewardsTabButton, true);
            SetSelected(basicTabButton, tab == TutorialTab.Basic);
            SetSelected(hardRulesTabButton, tab == TutorialTab.HardRules);
            SetSelected(rewardsTabButton, tab == TutorialTab.Rewards);
            SetActive(tutorialExitButton, true);
            SetActive(closeButton, false);
            SetActive(acknowledgeButton, false);
            SetActive(fullTutorialButton, false);

            SetActive(basicMoveButton, tab == TutorialTab.Basic);
            SetActive(blindRuleButton, tab == TutorialTab.HardRules);
            SetActive(fogRuleButton, tab == TutorialTab.HardRules);
            SetActive(undoRuleButton, tab == TutorialTab.HardRules);
            SetActive(rotationRuleButton, tab == TutorialTab.HardRules);
            SetActive(rewardTileButton, tab == TutorialTab.Rewards);
            SetActive(exchangeAbilityButton, tab == TutorialTab.Rewards);
            SetActive(jumpAbilityButton, tab == TutorialTab.Rewards);
        }

        public bool TryShowRuleDetail(HardRuleModifier rule)
        {
            if ((!showingFullTutorial && (currentRules & rule) == 0)
                || !HardRuleGuideDemoController.SupportsRule(rule))
            {
                return false;
            }
            return TryShowTopic(GetTopic(rule));
        }

        public bool TryShowTopic(PuzzleTutorialTopic topic)
        {
            if (demoController == null || ruleDetailPage == null)
            {
                return false;
            }

            ruleListPage?.SetActive(false);
            ruleDetailPage.SetActive(true);
            if (titleText != null)
            {
                titleText.text = showingFullTutorial
                    ? "4×4 체험 튜토리얼"
                    : GetTopicTitle(topic);
            }
            if (difficultyText != null)
            {
                difficultyText.text = showingFullTutorial
                    ? GetTopicTitle(topic) + " · " + GetTopicSummary(topic)
                    : GetTopicSummary(topic)
                      + $"\n{currentGridSize}×{currentGridSize} 독립 연습 보드";
            }
            SetActive(acknowledgeButton, false);
            SetActive(closeButton, !showingFullTutorial);
            SetActive(tutorialExitButton, showingFullTutorial);
            SetTutorialPracticeButtons(showingFullTutorial, topic);
            if (backToRuleListButton != null)
            {
                backToRuleListButton.gameObject.SetActive(!showingFullTutorial);
                backToRuleListButton.interactable = !showingFullTutorial;
                Text label = backToRuleListButton.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = "규칙 목록으로";
                }
            }

            Canvas.ForceUpdateCanvases();
            if (!demoController.ShowTopic(topic, currentConfig, currentGridSize))
            {
                ShowListPage();
                return false;
            }
            return true;
        }

        public bool TryHandleBackNavigation()
        {
            if (!IsVisible)
            {
                return false;
            }

            if (ruleDetailPage != null && ruleDetailPage.activeSelf)
            {
                if (showingFullTutorial)
                {
                    HandleClosed();
                    return true;
                }
                ShowListPage();
                return true;
            }

            HandleClosed();
            return true;
        }

        private void ResetBodyLayoutToTop()
        {
            if (bodyText == null)
            {
                return;
            }

            RectTransform bodyRect = bodyText.rectTransform;
            bodyRect.sizeDelta = new Vector2(
                bodyRect.sizeDelta.x,
                Mathf.Max(1f, Mathf.Ceil(bodyText.preferredHeight) + BodyBottomPadding));
            Canvas.ForceUpdateCanvases();

            if (scrollRect == null)
            {
                return;
            }

            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            demoController?.HideRule();
            showingFullTutorial = false;
            SetTutorialPracticeButtons(false, PuzzleTutorialTopic.Blind);
            gameObject.SetActive(false);
        }

        private void ShowBasicTab() => ShowTutorialTab(TutorialTab.Basic);
        private void ShowHardRulesTab() => ShowTutorialTab(TutorialTab.HardRules);
        private void ShowRewardsTab() => ShowTutorialTab(TutorialTab.Rewards);
        private void HandleBasicMoveSelected() =>
            TryShowTopic(PuzzleTutorialTopic.BasicMovement);
        private void HandleBlindRuleSelected() =>
            TryShowRuleDetail(HardRuleModifier.Blind);
        private void HandleFogRuleSelected() =>
            TryShowRuleDetail(HardRuleModifier.Fog);
        private void HandleUndoRuleSelected() =>
            TryShowRuleDetail(HardRuleModifier.ImmediateUndoLock);
        private void HandleRotationRuleSelected() =>
            TryShowRuleDetail(HardRuleModifier.Rotation);
        private void HandleRewardTileSelected() =>
            TryShowTopic(PuzzleTutorialTopic.RewardTile);
        private void HandleExchangeSelected() =>
            TryShowTopic(PuzzleTutorialTopic.NumberExchange);
        private void HandleJumpSelected() =>
            TryShowTopic(PuzzleTutorialTopic.Jump);

        private void HandleAcknowledged()
        {
            Hide();
            Acknowledged?.Invoke();
        }

        private void HandleClosed()
        {
            Hide();
            Closed?.Invoke();
        }

        private void SetTutorialPracticeButtons(
            bool visible,
            PuzzleTutorialTopic selectedTopic)
        {
            SetActive(tutorialBlindPracticeButton, visible);
            SetActive(tutorialFogPracticeButton, visible);
            SetActive(tutorialUndoPracticeButton, visible);
            SetActive(tutorialRotationPracticeButton, visible);
            SetActive(tutorialRewardExchangePracticeButton, visible);
            SetActive(tutorialJumpPracticeButton, visible);
            if (!visible)
            {
                return;
            }

            SetSelected(
                tutorialBlindPracticeButton,
                selectedTopic == PuzzleTutorialTopic.Blind);
            SetSelected(
                tutorialFogPracticeButton,
                selectedTopic == PuzzleTutorialTopic.Fog);
            SetSelected(
                tutorialUndoPracticeButton,
                selectedTopic == PuzzleTutorialTopic.ImmediateUndoLock);
            SetSelected(
                tutorialRotationPracticeButton,
                selectedTopic == PuzzleTutorialTopic.Rotation);
            SetSelected(
                tutorialRewardExchangePracticeButton,
                selectedTopic == PuzzleTutorialTopic.RewardTile
                || selectedTopic == PuzzleTutorialTopic.NumberExchange);
            SetSelected(
                tutorialJumpPracticeButton,
                selectedTopic == PuzzleTutorialTopic.Jump);
        }

        private void SetRuleButtonVisible(Button button, HardRuleModifier rule)
        {
            SetActive(button, (currentRules & rule) != 0);
        }

        private static void SetActive(Button button, bool visible)
        {
            if (button == null) return;
            button.gameObject.SetActive(visible);
            button.interactable = visible;
        }

        private static void SetSelected(Button button, bool selected)
        {
            if (button?.image == null) return;
            button.image.color = selected
                ? new Color(0.22f, 0.68f, 0.42f, 1f)
                : new Color(0.24f, 0.47f, 0.95f, 1f);
        }

        private static PuzzleTutorialTopic GetTopic(HardRuleModifier rule)
        {
            switch (rule)
            {
                case HardRuleModifier.Blind: return PuzzleTutorialTopic.Blind;
                case HardRuleModifier.Fog: return PuzzleTutorialTopic.Fog;
                case HardRuleModifier.ImmediateUndoLock:
                    return PuzzleTutorialTopic.ImmediateUndoLock;
                case HardRuleModifier.Rotation: return PuzzleTutorialTopic.Rotation;
                default: throw new ArgumentOutOfRangeException(nameof(rule));
            }
        }

        private static string GetTopicTitle(PuzzleTutorialTopic topic)
        {
            switch (topic)
            {
                case PuzzleTutorialTopic.BasicMovement: return "기본 타일 이동";
                case PuzzleTutorialTopic.Blind: return "블라인드";
                case PuzzleTutorialTopic.Fog: return "빈칸 주변 시야";
                case PuzzleTutorialTopic.ImmediateUndoLock:
                    return "즉시 되돌리기 제한";
                case PuzzleTutorialTopic.Rotation: return "보드 회전";
                case PuzzleTutorialTopic.RewardTile: return "노란 타일 + 숫자 교환";
                case PuzzleTutorialTopic.NumberExchange: return "숫자 교환";
                case PuzzleTutorialTopic.Jump: return "점프";
                default: return "튜토리얼";
            }
        }

        private static string GetTopicSummary(PuzzleTutorialTopic topic)
        {
            switch (topic)
            {
                case PuzzleTutorialTopic.BasicMovement:
                    return "빈칸과 인접한 타일을 눌러 이동합니다.";
                case PuzzleTutorialTopic.Blind:
                    return "가려진 숫자는 타일을 움직이면 잠시 공개됩니다.";
                case PuzzleTutorialTopic.Fog:
                    return "빈칸 주변 최대 3×3만 밝게 표시됩니다.";
                case PuzzleTutorialTopic.ImmediateUndoLock:
                    return "같은 타일의 즉시 반대 이동을 차단합니다.";
                case PuzzleTutorialTopic.Rotation:
                    return "화면만 0°와 90° 사이로 전환됩니다.";
                case PuzzleTutorialTopic.RewardTile:
                    return "노란 선물상자 타일을 맞힌 뒤 두 숫자를 직접 교환합니다.";
                case PuzzleTutorialTopic.NumberExchange:
                    return "두 숫자를 교환하며 해결 가능성을 유지합니다.";
                case PuzzleTutorialTopic.Jump:
                    return "해결 가능한 후보 하나를 현재 빈칸으로 바로 이동합니다.";
                default: return string.Empty;
            }
        }
    }
}

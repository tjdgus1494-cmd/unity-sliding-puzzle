using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class GameScreenController : MonoBehaviour
    {
        [SerializeField] private Text playerIdText;
        [SerializeField] private Text moveCountText;
        [SerializeField] private Text elapsedTimeText;
        [SerializeField] private Text guideText;
        [SerializeField] private Button restartButton;
        [SerializeField] private PuzzleBoardView boardView;
        [SerializeField] private Text hintStatusText;
        [FormerlySerializedAs("hintButtonText")]
        [SerializeField] private Text contextActionButtonText;
        [FormerlySerializedAs("hintButton")]
        [SerializeField] private Button contextActionButton;
        [SerializeField] private Button shuffleButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Hard Mode HUD")]
        [SerializeField] private GameObject hardModeHud;
        [SerializeField] private Text gameModeText;
        [SerializeField] private Text remainingTimeText;
        [SerializeField] private Text hardStatusText;
        [SerializeField] private Button exchangeButton;
        [SerializeField] private Button jumpButton;
        [SerializeField] private Button specialCancelButton;
        [SerializeField] private Button specialConfirmButton;
        [SerializeField] private Text ruleToastText;

        [Header("Hard Mode Start Perk")]
        [SerializeField] private bool enableBalanceTestUi;
        [SerializeField] private GameObject startPerkOverlay;
        [SerializeField] private Text hardDifficultyText;
        [SerializeField] private Text officialRulesText;
        [SerializeField] private Button fullBoardPreviewPerkButton;
        [SerializeField] private Button extraTimePerkButton;
        [FormerlySerializedAs("jumpChargePerkButton")]
        [FormerlySerializedAs("startBonusInfoButton")]
        [SerializeField] private Button rewardBoxInfoPanel;
        [SerializeField] private Button blindRuleButton;
        [SerializeField] private Button fogRuleButton;
        [SerializeField] private Button undoRuleButton;
        [SerializeField] private Button rotationRuleButton;
        [SerializeField] private Text balanceRuleTitleText;
        [SerializeField] private Text hardSetupSummaryText;
        [SerializeField] private Button hardSetupConfirmButton;
        [SerializeField] private Button balanceGuidePreviewButton;
        [SerializeField] private Button balanceGuideResetButton;

        [Header("Hard Rule Guide")]
        [SerializeField] private HardRuleGuidePanelController hardRuleGuidePanel;

        [Header("Back Navigation")]
        [SerializeField] private GameObject backConfirmationPanel;
        [SerializeField] private Button backConfirmButton;
        [SerializeField] private Button backCancelButton;

        public event Action<int> TileClicked;
        public event Action RestartRequested;
        public event Action HintRequested;
        public event Action ShuffleRequested;
        public event Action BackRequested;
        public event Action BackConfirmed;
        public event Action BackCancelled;
        public event Action<HardRuleModifier> HardRuleToggled;
        public event Action HardSetupConfirmed;
        public event Action ExchangeRequested;
        public event Action JumpRequested;
        public event Action SpecialSelectionCancelled;
        public event Action SpecialSelectionConfirmed;
        public event Action RuleGuideRequested;
        public event Action RuleGuideAcknowledged;
        public event Action RuleGuideClosed;
        public event Action BalanceGuidePreviewRequested;
        public event Action BalanceGuideResetRequested;

        private bool balanceTestUiActive;
        private bool currentModeIsHard;
        private bool ruleGuideActionVisible;
        private bool ruleGuideActionInteractable;
        private bool hintDetailsVisible;
        private readonly HardRuleGuideToastQueue ruleToastQueue =
            new HardRuleGuideToastQueue();
        private int currentGridSize = StageCatalog.StageOneGridSize;

        public bool BalanceTestUiAllowed => IsBalanceTestUiAllowed(
            enableBalanceTestUi, Application.isEditor, Debug.isDebugBuild);

        private void Awake()
        {
            restartButton?.onClick.AddListener(HandleRestartRequested);
            contextActionButton?.onClick.AddListener(HandleContextActionRequested);
            shuffleButton?.onClick.AddListener(HandleShuffleRequested);
            mainMenuButton?.onClick.AddListener(HandleBackRequested);
            backConfirmButton?.onClick.AddListener(HandleBackConfirmed);
            backCancelButton?.onClick.AddListener(HandleBackCancelled);
            blindRuleButton?.onClick.AddListener(HandleBlindRuleRequested);
            fogRuleButton?.onClick.AddListener(HandleFogRuleRequested);
            undoRuleButton?.onClick.AddListener(HandleUndoRuleRequested);
            rotationRuleButton?.onClick.AddListener(HandleRotationRuleRequested);
            hardSetupConfirmButton?.onClick.AddListener(HandleHardSetupConfirmed);
            exchangeButton?.onClick.AddListener(HandleExchangeRequested);
            jumpButton?.onClick.AddListener(HandleJumpRequested);
            specialCancelButton?.onClick.AddListener(HandleSpecialSelectionCancelled);
            specialConfirmButton?.onClick.AddListener(HandleSpecialSelectionConfirmed);
            balanceGuidePreviewButton?.onClick.AddListener(HandleBalanceGuidePreviewRequested);
            balanceGuideResetButton?.onClick.AddListener(HandleBalanceGuideResetRequested);
            if (hardRuleGuidePanel != null)
            {
                hardRuleGuidePanel.Acknowledged += HandleRuleGuideAcknowledged;
                hardRuleGuidePanel.Closed += HandleRuleGuideClosed;
                hardRuleGuidePanel.Hide();
            }
            if (boardView != null)
            {
                boardView.TileClicked += HandleTileClicked;
            }
            HideBackConfirmation();
        }

        private void OnDestroy()
        {
            restartButton?.onClick.RemoveListener(HandleRestartRequested);
            contextActionButton?.onClick.RemoveListener(HandleContextActionRequested);
            shuffleButton?.onClick.RemoveListener(HandleShuffleRequested);
            mainMenuButton?.onClick.RemoveListener(HandleBackRequested);
            backConfirmButton?.onClick.RemoveListener(HandleBackConfirmed);
            backCancelButton?.onClick.RemoveListener(HandleBackCancelled);
            blindRuleButton?.onClick.RemoveListener(HandleBlindRuleRequested);
            fogRuleButton?.onClick.RemoveListener(HandleFogRuleRequested);
            undoRuleButton?.onClick.RemoveListener(HandleUndoRuleRequested);
            rotationRuleButton?.onClick.RemoveListener(HandleRotationRuleRequested);
            hardSetupConfirmButton?.onClick.RemoveListener(HandleHardSetupConfirmed);
            exchangeButton?.onClick.RemoveListener(HandleExchangeRequested);
            jumpButton?.onClick.RemoveListener(HandleJumpRequested);
            specialCancelButton?.onClick.RemoveListener(HandleSpecialSelectionCancelled);
            specialConfirmButton?.onClick.RemoveListener(HandleSpecialSelectionConfirmed);
            balanceGuidePreviewButton?.onClick.RemoveListener(HandleBalanceGuidePreviewRequested);
            balanceGuideResetButton?.onClick.RemoveListener(HandleBalanceGuideResetRequested);
            if (hardRuleGuidePanel != null)
            {
                hardRuleGuidePanel.Acknowledged -= HandleRuleGuideAcknowledged;
                hardRuleGuidePanel.Closed -= HandleRuleGuideClosed;
            }
            if (boardView != null)
            {
                boardView.TileClicked -= HandleTileClicked;
            }
        }

        private void Update()
        {
            ruleToastQueue.Tick(Time.deltaTime);
            if (ruleToastText != null)
            {
                ruleToastText.gameObject.SetActive(ruleToastQueue.IsVisible);
                ruleToastText.text = ruleToastQueue.CurrentMessage;
            }
        }

        public bool Initialize(string playerId, int gridSize)
        {
            currentGridSize = gridSize;
            if (playerIdText != null)
            {
                playerIdText.text = $"ID: {playerId}";
            }
            RefreshContextActionButton();
            return boardView != null && boardView.Initialize(gridSize);
        }

        public void RefreshBoard(IReadOnlyList<int> board, bool inputEnabled)
        {
            boardView?.Refresh(board, inputEnabled);
        }

        public void RefreshBoardPresentation(
            IReadOnlyList<int> board,
            IReadOnlyList<TilePresentationState> presentation)
        {
            boardView?.RefreshPresentation(board, presentation);
        }

        public void RefreshBoardPresentation(
            IReadOnlyList<int> board,
            IReadOnlyList<TilePresentationState> presentation,
            int clockwiseQuarterTurns)
        {
            boardView?.RefreshPresentation(board, presentation, clockwiseQuarterTurns);
        }

        public void AnimateBoardClockwise(float duration)
        {
            AnimateBoardQuarterTurn(duration, true);
        }

        public void AnimateBoardQuarterTurn(float duration, bool clockwise)
        {
            boardView?.AnimateQuarterTurn(duration, clockwise);
        }

        public void PlayTileMoveFeedback(int logicalIndex)
        {
            boardView?.PlayMoveFeedback(logicalIndex);
        }

        public void PlayInvalidTileFeedback(int logicalIndex)
        {
            boardView?.PlayInvalidFeedback(logicalIndex);
        }

        public void DisableBoardInput()
        {
            boardView?.DisableInput();
        }

        public void SetBoardContentVisible(bool visible)
        {
            if (boardView != null)
            {
                boardView.gameObject.SetActive(visible);
            }
        }

        public void SetMoveCount(int moveCount)
        {
            if (moveCountText != null)
            {
                moveCountText.text = $"이동 횟수: {moveCount}";
            }
        }

        public void SetElapsedTime(float elapsedTime)
        {
            if (elapsedTimeText != null)
            {
                int seconds = Mathf.Max(0, Mathf.FloorToInt(elapsedTime));
                elapsedTimeText.text = $"진행 시간 {seconds / 60:00}:{seconds % 60:00}";
            }
        }

        public void SetGameMode(GameMode gameMode)
        {
            bool hard = gameMode == GameMode.Hard;
            currentModeIsHard = hard;
            hardModeHud?.SetActive(hard);
            if (elapsedTimeText != null)
            {
                elapsedTimeText.gameObject.SetActive(!hard);
            }
            if (gameModeText != null)
            {
                gameModeText.text = hard ? "모드: HARD" : "모드: NORMAL";
            }
            if (!hard)
            {
                startPerkOverlay?.SetActive(false);
                hardRuleGuidePanel?.Hide();
            }
            if (hard && hintStatusText != null)
            {
                hintStatusText.gameObject.SetActive(false);
            }
            RefreshContextActionButton();
        }

        public void SetGameDifficulty(GameDifficulty difficulty)
        {
            SetGameMode(GameDifficultyCatalog.GetGameMode(difficulty));
            if (gameModeText != null)
            {
                gameModeText.text = GameDifficultyCatalog.GetDisplayName(difficulty);
            }
        }

        public void ConfigureHardSetup(
            GameDifficulty difficulty,
            HardRuleModifier officialRules)
        {
            balanceTestUiActive = BalanceTestUiAllowed;
            if (hardDifficultyText != null)
            {
                hardDifficultyText.text = GameDifficultyCatalog.GetDisplayName(difficulty);
            }
            if (officialRulesText != null)
            {
                officialRulesText.text = balanceTestUiActive
                    ? "밸런스 테스트: 아래 규칙을 변경할 수 있습니다."
                    : $"자동 적용 규칙: {GetRuleSummary(officialRules)}";
            }

            SetRuleToggleVisibility(blindRuleButton, balanceTestUiActive);
            SetRuleToggleVisibility(fogRuleButton, balanceTestUiActive);
            SetRuleToggleVisibility(undoRuleButton, balanceTestUiActive);
            SetRuleToggleVisibility(rotationRuleButton, balanceTestUiActive);
            if (balanceRuleTitleText != null)
            {
                balanceRuleTitleText.gameObject.SetActive(balanceTestUiActive);
            }
            SetBalanceGuideToolsVisible(balanceTestUiActive);
        }

        public void ShowStartPerkSelection(bool visible)
        {
            if (startPerkOverlay != null)
            {
                ConfigureRewardBoxInfoPanel();
                startPerkOverlay.transform.SetAsLastSibling();
                startPerkOverlay.SetActive(visible);
            }
        }

        public void SetHardHud(float remainingTime)
        {
            if (remainingTimeText != null)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt(remainingTime));
                remainingTimeText.text = $"남은 시간 {seconds / 60:00}:{seconds % 60:00}";
            }
        }

        public void SetHardSetupSelection(
            HardRuleModifier selectedRules,
            HardRuleModifier availableRules,
            float calculatedTimeLimit)
        {
            ConfigureRewardBoxInfoPanel();
            SetRuleButton(blindRuleButton, HardRuleModifier.Blind,
                selectedRules, availableRules);
            SetRuleButton(fogRuleButton, HardRuleModifier.Fog,
                selectedRules, availableRules);
            SetRuleButton(undoRuleButton, HardRuleModifier.ImmediateUndoLock,
                selectedRules, availableRules);
            SetRuleButton(rotationRuleButton, HardRuleModifier.Rotation,
                selectedRules, availableRules);

            if (hardSetupSummaryText != null)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt(calculatedTimeLimit));
                hardSetupSummaryText.text =
                    $"{(balanceTestUiActive ? "테스트 규칙" : "적용 규칙")}: "
                    + $"{GetRuleSummary(selectedRules)}\n"
                    + $"제한 시간: {seconds / 60:00}:{seconds % 60:00}"
                    + "  |  시작 시 전체 5초 공개\n"
                    + "시작 보너스: 점프권 1회 제공";
            }
            if (hardSetupConfirmButton != null)
            {
                hardSetupConfirmButton.interactable = true;
            }
        }

        public void SetHardStatus(string message)
        {
            if (hardStatusText != null)
            {
                hardStatusText.text = message ?? string.Empty;
            }
        }

        public void SetRuleGuideButtonState(bool visible, bool interactable)
        {
            ruleGuideActionVisible = visible;
            ruleGuideActionInteractable = visible && interactable;
            RefreshContextActionButton();
        }

        public void SetBalanceGuideToolsVisible(bool visible)
        {
            bool allowed = visible && BalanceTestUiAllowed;
            if (balanceGuidePreviewButton != null)
            {
                balanceGuidePreviewButton.gameObject.SetActive(allowed);
                balanceGuidePreviewButton.interactable = allowed;
            }
            if (balanceGuideResetButton != null)
            {
                balanceGuideResetButton.gameObject.SetActive(allowed);
                balanceGuideResetButton.interactable = allowed;
            }
        }

        public void ShowRuleGuide(
            GameDifficulty difficulty,
            HardRuleModifier rules,
            RuntimeHardModeConfig config,
            bool acknowledgementRequired,
            string heading = null)
        {
            hardRuleGuidePanel?.Show(
                difficulty, rules, config, acknowledgementRequired, heading,
                currentGridSize);
        }

        public bool IsRuleGuideVisible => hardRuleGuidePanel != null
                                          && hardRuleGuidePanel.IsVisible;

        public bool IsBackConfirmationVisible => backConfirmationPanel != null
                                                   && backConfirmationPanel.activeSelf;

        public bool TryHandleRuleGuideBack()
        {
            return hardRuleGuidePanel != null
                   && hardRuleGuidePanel.TryHandleBackNavigation();
        }

        public void ShowBackConfirmation()
        {
            if (backConfirmationPanel == null)
            {
                BackConfirmed?.Invoke();
                return;
            }

            backConfirmationPanel.transform.SetAsLastSibling();
            backConfirmationPanel.SetActive(true);
        }

        public void HideBackConfirmation()
        {
            backConfirmationPanel?.SetActive(false);
        }

        public void CancelBackConfirmation()
        {
            if (!IsBackConfirmationVisible)
            {
                return;
            }

            HideBackConfirmation();
            BackCancelled?.Invoke();
        }

        public void EnqueueRuleToast(
            string message,
            HardRuleToastPriority priority,
            float duration = 2.5f)
        {
            ruleToastQueue.Enqueue(message, priority, duration);
        }

        public void ClearRuleToasts()
        {
            ruleToastQueue.Clear();
            if (ruleToastText != null)
            {
                ruleToastText.text = string.Empty;
                ruleToastText.gameObject.SetActive(false);
            }
        }

        public void SetSpecialActionState(
            bool exchangeInteractable,
            bool jumpInteractable,
            bool selectionActive,
            bool confirmInteractable,
            bool jumpSelectionActive = false)
        {
            if (exchangeButton != null)
            {
                bool visible = exchangeInteractable && !selectionActive;
                exchangeButton.gameObject.SetActive(visible);
                exchangeButton.interactable = visible;
            }
            if (jumpButton != null)
            {
                bool visible = (jumpInteractable && !selectionActive)
                               || jumpSelectionActive;
                jumpButton.gameObject.SetActive(visible);
                jumpButton.interactable =
                    jumpInteractable && !selectionActive;
                PuzzleUiTheme.ApplyJumpActionState(
                    jumpButton, jumpSelectionActive);
            }
            if (specialCancelButton != null)
            {
                specialCancelButton.gameObject.SetActive(selectionActive);
                specialCancelButton.interactable = selectionActive;
            }
            if (specialConfirmButton != null)
            {
                specialConfirmButton.gameObject.SetActive(selectionActive);
                specialConfirmButton.interactable = confirmInteractable;
            }
        }

        public void SetGuide(string message)
        {
            if (guideText != null)
            {
                guideText.text = message;
            }
        }

        public void SetHint(bool visible, string message)
        {
            hintDetailsVisible = visible;
            if (hintStatusText != null)
            {
                hintStatusText.gameObject.SetActive(
                    visible && !currentModeIsHard && currentGridSize == 3);
                hintStatusText.text = message;
            }
            RefreshContextActionButton();
        }

        private void RefreshContextActionButton()
        {
            bool showRules = ruleGuideActionVisible
                             && (currentModeIsHard || currentGridSize > 3);
            bool showHint = !currentModeIsHard && currentGridSize == 3;
            bool visible = showRules || showHint;

            if (contextActionButton != null)
            {
                contextActionButton.gameObject.SetActive(visible);
                contextActionButton.interactable = showRules
                    ? ruleGuideActionInteractable
                    : showHint;
            }
            if (contextActionButtonText != null)
            {
                contextActionButtonText.text = showRules
                    ? "규칙 보기"
                    : hintDetailsVisible ? "힌트 숨기기" : "힌트 보기";
            }
        }

        private void HandleTileClicked(int index) => TileClicked?.Invoke(index);
        private void HandleRestartRequested() => RestartRequested?.Invoke();
        private void HandleContextActionRequested()
        {
            if (ruleGuideActionVisible
                && (currentModeIsHard || currentGridSize > 3))
            {
                if (ruleGuideActionVisible && ruleGuideActionInteractable)
                {
                    RuleGuideRequested?.Invoke();
                }
                return;
            }

            if (currentGridSize == 3)
            {
                HintRequested?.Invoke();
            }
        }
        private void HandleShuffleRequested() => ShuffleRequested?.Invoke();
        private void HandleBackRequested() => BackRequested?.Invoke();
        private void HandleBackConfirmed()
        {
            HideBackConfirmation();
            BackConfirmed?.Invoke();
        }
        private void HandleBackCancelled() => CancelBackConfirmation();
        private void HandleBlindRuleRequested() =>
            HardRuleToggled?.Invoke(HardRuleModifier.Blind);
        private void HandleFogRuleRequested() =>
            HardRuleToggled?.Invoke(HardRuleModifier.Fog);
        private void HandleUndoRuleRequested() =>
            HardRuleToggled?.Invoke(HardRuleModifier.ImmediateUndoLock);
        private void HandleRotationRuleRequested() =>
            HardRuleToggled?.Invoke(HardRuleModifier.Rotation);
        private void HandleHardSetupConfirmed() => HardSetupConfirmed?.Invoke();
        private void HandleExchangeRequested() => ExchangeRequested?.Invoke();
        private void HandleJumpRequested() => JumpRequested?.Invoke();
        private void HandleSpecialSelectionCancelled() => SpecialSelectionCancelled?.Invoke();
        private void HandleSpecialSelectionConfirmed() => SpecialSelectionConfirmed?.Invoke();
        private void HandleRuleGuideAcknowledged() => RuleGuideAcknowledged?.Invoke();
        private void HandleRuleGuideClosed() => RuleGuideClosed?.Invoke();
        private void HandleBalanceGuidePreviewRequested() =>
            BalanceGuidePreviewRequested?.Invoke();
        private void HandleBalanceGuideResetRequested() =>
            BalanceGuideResetRequested?.Invoke();

        private static void SetRuleButton(
            Button button,
            HardRuleModifier rule,
            HardRuleModifier selectedRules,
            HardRuleModifier availableRules)
        {
            if (button == null) return;
            bool available = (availableRules & rule) != 0;
            button.interactable = available;
            SetButtonSelected(button, available && (selectedRules & rule) != 0);
        }

        private static void SetRuleToggleVisibility(Button button, bool visible)
        {
            if (button != null)
            {
                button.gameObject.SetActive(visible);
            }
        }

        private void ConfigureRewardBoxInfoPanel()
        {
            if (fullBoardPreviewPerkButton != null)
            {
                fullBoardPreviewPerkButton.gameObject.SetActive(false);
            }
            if (extraTimePerkButton != null)
            {
                extraTimePerkButton.gameObject.SetActive(false);
            }
            if (rewardBoxInfoPanel != null)
            {
                rewardBoxInfoPanel.gameObject.SetActive(true);
                rewardBoxInfoPanel.interactable = false;
                RectTransform infoRect =
                    rewardBoxInfoPanel.GetComponent<RectTransform>();
                if (infoRect != null)
                {
                    infoRect.anchoredPosition = new Vector2(0f, -65f);
                    infoRect.sizeDelta = new Vector2(740f, 105f);
                }
                Text infoText =
                    rewardBoxInfoPanel.GetComponentInChildren<Text>(true);
                if (infoText != null)
                {
                    infoText.text =
                        "노란 선물상자는 이동 후에도 상자 표시가 유지됩니다.\n"
                        + "정답 위치에 맞히면 숫자 교환 1회를 획득합니다.";
                    infoText.color = PuzzleUiTheme.DefaultPrimaryText;
                }
                ColorBlock colors = rewardBoxInfoPanel.colors;
                colors.disabledColor = PuzzleUiTheme.DefaultSecondaryBackground;
                rewardBoxInfoPanel.colors = colors;
            }

            Text title = startPerkOverlay != null
                ? startPerkOverlay.transform.Find("PerkTitleText")
                    ?.GetComponent<Text>()
                : null;
            if (title != null)
            {
                title.text = "노란 보상 상자";
            }
            if (hardSetupSummaryText != null)
            {
                hardSetupSummaryText.rectTransform.anchoredPosition =
                    new Vector2(0f, -190f);
            }
            if (hardSetupConfirmButton != null)
            {
                RectTransform confirmRect =
                    hardSetupConfirmButton.GetComponent<RectTransform>();
                if (confirmRect != null)
                {
                    confirmRect.anchoredPosition = new Vector2(0f, -325f);
                }
            }
        }

        public static bool IsBalanceTestUiAllowed(
            bool inspectorEnabled,
            bool isEditor,
            bool isDebugBuild)
        {
            return inspectorEnabled && (isEditor || isDebugBuild);
        }

        private static void SetButtonSelected(Button button, bool selected)
        {
            PuzzleUiTheme.ApplySegmentSelection(button, selected);
        }

        private static string GetRuleSummary(HardRuleModifier rules)
        {
            if (rules == HardRuleModifier.None) return "없음";
            var names = new List<string>();
            if ((rules & HardRuleModifier.Blind) != 0) names.Add("블라인드");
            if ((rules & HardRuleModifier.Fog) != 0) names.Add("시야 제한");
            if ((rules & HardRuleModifier.ImmediateUndoLock) != 0)
                names.Add("즉시 되돌리기 금지");
            if ((rules & HardRuleModifier.Rotation) != 0) names.Add("보드 회전");
            return string.Join(", ", names);
        }
    }
}

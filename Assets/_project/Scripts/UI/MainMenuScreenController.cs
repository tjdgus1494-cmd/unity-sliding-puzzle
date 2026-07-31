using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class MainMenuScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenuContent;
        [SerializeField] private Text playerIdText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button returnToLoginButton;
        [SerializeField] private GameObject gameSetupPanel;
        [SerializeField] private Button setupConfirmButton;
        [SerializeField] private Button setupBackButton;
        [SerializeField] private Button stage3Button;
        [SerializeField] private Button stage4Button;
        [SerializeField] private Button stage5Button;
        [SerializeField] private Text selectedStageText;
        [FormerlySerializedAs("normalModeButton")]
        [SerializeField] private Button difficulty1Button;
        [FormerlySerializedAs("hardModeButton")]
        [SerializeField] private Button difficulty2Button;
        [SerializeField] private Button difficulty3Button;
        [SerializeField] private Button difficulty4Button;
        [FormerlySerializedAs("selectedModeText")]
        [SerializeField] private Text selectedDifficultyText;
        [Header("Hard Rule Guide")]
        [SerializeField] private Button ruleDetailsButton;
        [SerializeField] private HardRuleGuidePanelController hardRuleGuidePanel;
        [SerializeField] private HardModeConfig guideHardModeConfig = new HardModeConfig();

        public event Action StartRequested;
        public event Action GameStartConfirmed;
        public event Action RankingRequested;
        public event Action ReturnToLoginRequested;
        public event Action<int> StageSelected;
        public event Action<GameDifficulty> DifficultySelected;

        private bool screenVisible;
        private bool setupVisible;
        private bool selectedDifficultyImplemented = true;
        private GameDifficulty selectedDifficulty = GameDifficulty.Difficulty1;
        private int selectedGridSize = StageCatalog.StageOneGridSize;

        private void Awake()
        {
            startButton?.onClick.AddListener(HandleStartRequested);
            tutorialButton?.onClick.AddListener(HandleTutorialRequested);
            setupConfirmButton?.onClick.AddListener(HandleGameStartConfirmed);
            setupBackButton?.onClick.AddListener(HandleSetupBackRequested);
            rankingButton?.onClick.AddListener(HandleRankingRequested);
            returnToLoginButton?.onClick.AddListener(HandleReturnToLoginRequested);
            stage3Button?.onClick.AddListener(HandleStage3Requested);
            stage4Button?.onClick.AddListener(HandleStage4Requested);
            stage5Button?.onClick.AddListener(HandleStage5Requested);
            difficulty1Button?.onClick.AddListener(HandleDifficulty1Requested);
            difficulty2Button?.onClick.AddListener(HandleDifficulty2Requested);
            difficulty3Button?.onClick.AddListener(HandleDifficulty3Requested);
            difficulty4Button?.onClick.AddListener(HandleDifficulty4Requested);
            ruleDetailsButton?.onClick.AddListener(HandleRuleDetailsRequested);
            hardRuleGuidePanel?.Hide();
        }

        private void OnDestroy()
        {
            startButton?.onClick.RemoveListener(HandleStartRequested);
            tutorialButton?.onClick.RemoveListener(HandleTutorialRequested);
            setupConfirmButton?.onClick.RemoveListener(HandleGameStartConfirmed);
            setupBackButton?.onClick.RemoveListener(HandleSetupBackRequested);
            rankingButton?.onClick.RemoveListener(HandleRankingRequested);
            returnToLoginButton?.onClick.RemoveListener(HandleReturnToLoginRequested);
            stage3Button?.onClick.RemoveListener(HandleStage3Requested);
            stage4Button?.onClick.RemoveListener(HandleStage4Requested);
            stage5Button?.onClick.RemoveListener(HandleStage5Requested);
            difficulty1Button?.onClick.RemoveListener(HandleDifficulty1Requested);
            difficulty2Button?.onClick.RemoveListener(HandleDifficulty2Requested);
            difficulty3Button?.onClick.RemoveListener(HandleDifficulty3Requested);
            difficulty4Button?.onClick.RemoveListener(HandleDifficulty4Requested);
            ruleDetailsButton?.onClick.RemoveListener(HandleRuleDetailsRequested);
        }

        public void SetContentVisible(bool visible)
        {
            screenVisible = visible;
            if (!visible)
            {
                setupVisible = false;
            }
            RefreshVisibility();
        }

        public void ShowGameSetup(bool visible)
        {
            setupVisible = screenVisible && visible;
            RefreshVisibility();
        }

        public bool TryHandleBackNavigation()
        {
            if (!screenVisible)
            {
                return false;
            }

            if (hardRuleGuidePanel != null && hardRuleGuidePanel.IsVisible)
            {
                return hardRuleGuidePanel.TryHandleBackNavigation();
            }

            if (setupVisible)
            {
                ShowGameSetup(false);
                return true;
            }

            ReturnToLoginRequested?.Invoke();
            return true;
        }

        public void SetPlayerId(string playerId)
        {
            if (playerIdText != null)
            {
                playerIdText.text = $"ID: {playerId}";
            }
        }

        public void SetSelectedStage(RuntimeStageConfig stage)
        {
            selectedGridSize = stage.GridSize;
            if (selectedStageText != null)
            {
                selectedStageText.text = $"선택한 스테이지: {stage.DisplayName}";
            }

            SetStageButtonColor(
                stage3Button, stage.GridSize == StageCatalog.StageOneGridSize);
            SetStageButtonColor(
                stage4Button, stage.GridSize == StageCatalog.StageTwoGridSize);
            SetStageButtonColor(
                stage5Button, stage.GridSize == StageCatalog.StageThreeGridSize);
        }

        public void SetSelectedDifficulty(GameDifficulty difficulty)
        {
            selectedDifficulty = difficulty;
            selectedDifficultyImplemented = GameDifficultyCatalog.IsImplemented(difficulty);
            if (selectedDifficultyText != null)
            {
                HardRuleModifier rules = GameDifficultyCatalog.GetOfficialHardRules(difficulty);
                selectedDifficultyText.text = $"{GameDifficultyCatalog.GetDisplayName(difficulty)}\n"
                                              + $"{HardRuleGuideCatalog.GetRuleNameSummary(rules)}\n"
                                              + GameDifficultyCatalog.GetShortDescription(difficulty);
            }

            SetStageButtonColor(difficulty1Button, difficulty == GameDifficulty.Difficulty1);
            SetStageButtonColor(difficulty2Button, difficulty == GameDifficulty.Difficulty2);
            SetStageButtonColor(difficulty3Button, difficulty == GameDifficulty.Difficulty3);
            SetStageButtonColor(difficulty4Button, difficulty == GameDifficulty.Difficulty4);
            RefreshActionButtons();
        }

        public void SetSelectedGameMode(GameMode gameMode)
        {
            SetSelectedDifficulty(GameDifficultyCatalog.FromLegacyGameMode(gameMode));
        }

        private static void SetStageButtonColor(Button button, bool selected)
        {
            PuzzleUiTheme.ApplySegmentSelection(button, selected);
        }

        private void HandleStartRequested()
        {
            StartRequested?.Invoke();
        }

        private void HandleGameStartConfirmed()
        {
            if (selectedDifficultyImplemented)
            {
                GameStartConfirmed?.Invoke();
            }
        }

        private void HandleSetupBackRequested()
        {
            TryHandleBackNavigation();
        }

        private void HandleRankingRequested()
        {
            RankingRequested?.Invoke();
        }

        private void HandleTutorialRequested()
        {
            HandleRuleDetailsRequested();
        }

        private void HandleReturnToLoginRequested()
        {
            TryHandleBackNavigation();
        }

        private void HandleStage3Requested() =>
            StageSelected?.Invoke(StageCatalog.StageOneGridSize);
        private void HandleStage4Requested() =>
            StageSelected?.Invoke(StageCatalog.StageTwoGridSize);
        private void HandleStage5Requested() =>
            StageSelected?.Invoke(StageCatalog.StageThreeGridSize);
        private void HandleDifficulty1Requested() =>
            DifficultySelected?.Invoke(GameDifficulty.Difficulty1);
        private void HandleDifficulty2Requested() =>
            DifficultySelected?.Invoke(GameDifficulty.Difficulty2);
        private void HandleDifficulty3Requested() =>
            DifficultySelected?.Invoke(GameDifficulty.Difficulty3);
        private void HandleDifficulty4Requested() =>
            DifficultySelected?.Invoke(GameDifficulty.Difficulty4);

        private void HandleRuleDetailsRequested()
        {
            if (hardRuleGuidePanel == null)
            {
                return;
            }

            RuntimeHardModeConfig config = (guideHardModeConfig ?? new HardModeConfig())
                .CreateRuntimeSnapshot();
            hardRuleGuidePanel.ShowTutorial(
                selectedDifficulty, config, selectedGridSize);
        }

        private void RefreshVisibility()
        {
            bool mainMenuVisible = screenVisible && !setupVisible;
            bool setupIsVisible = screenVisible && setupVisible;
            mainMenuContent?.SetActive(mainMenuVisible);
            gameSetupPanel?.SetActive(setupIsVisible);

            if (startButton != null)
            {
                startButton.interactable = mainMenuVisible;
                Text label = startButton.GetComponentInChildren<Text>(true);
                if (label != null) label.text = "게임 시작";
            }
            if (tutorialButton != null)
            {
                tutorialButton.gameObject.SetActive(mainMenuVisible);
                tutorialButton.interactable = mainMenuVisible;
            }
            if (rankingButton != null) rankingButton.interactable = mainMenuVisible;
            if (returnToLoginButton != null) returnToLoginButton.interactable = mainMenuVisible;
            if (stage3Button != null) stage3Button.interactable = setupIsVisible;
            if (stage4Button != null) stage4Button.interactable = setupIsVisible;
            if (stage5Button != null) stage5Button.interactable = setupIsVisible;
            if (difficulty1Button != null) difficulty1Button.interactable = setupIsVisible;
            if (difficulty2Button != null) difficulty2Button.interactable = setupIsVisible;
            if (difficulty3Button != null) difficulty3Button.interactable = setupIsVisible;
            if (difficulty4Button != null) difficulty4Button.interactable = setupIsVisible;
            if (ruleDetailsButton != null)
            {
                bool showRuleDetails = setupIsVisible;
                ruleDetailsButton.gameObject.SetActive(showRuleDetails);
                ruleDetailsButton.interactable = showRuleDetails;
            }
            if (setupConfirmButton != null)
            {
                setupConfirmButton.interactable = setupIsVisible && selectedDifficultyImplemented;
            }
            if (setupBackButton != null) setupBackButton.interactable = setupIsVisible;
        }

        private void RefreshActionButtons()
        {
            RefreshVisibility();
        }
    }
}

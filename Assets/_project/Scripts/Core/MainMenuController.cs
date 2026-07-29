using UnityEngine;

namespace TilePuzzle
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MainMenuScreenController mainMenuScreen;
        [SerializeField] private PlayerEntryPanelController playerEntryPanel;
        [SerializeField] private RankingScreenController rankingScreen;
        [SerializeField] private StageConfig rankingStageConfig = new StageConfig();

        private RuntimeStageConfig selectedStage;
        private GameMode selectedGameMode;
        private GameDifficulty selectedDifficulty;
        private bool eventsSubscribed;
        private bool accountOperationInProgress;

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void Start()
        {
            if (mainMenuScreen == null || playerEntryPanel == null || rankingScreen == null)
            {
                Debug.LogError("MainMenuController has a missing Inspector reference.");
                enabled = false;
                return;
            }

            rankingScreen.CloseWithoutNotification();
            InitializeStageSelection();
            MainMenuReturnTarget returnTarget =
                BackNavigationSession.ConsumeMainMenuTarget();

            if (PlayerSession.IsAuthenticatedThisRun && PlayerSession.HasValidPlayerId)
            {
                ShowAuthenticatedMenu(returnTarget == MainMenuReturnTarget.GameSetup);
            }
            else
            {
                mainMenuScreen.SetContentVisible(false);
                playerEntryPanel.Show(PlayerSession.PlayerId, PlayerSession.HasValidPlayerId);
            }
        }

        private void Update()
        {
            if (!BackNavigationInput.WasPressedThisFrame())
            {
                return;
            }

            if (rankingScreen != null && rankingScreen.IsVisible)
            {
                rankingScreen.Close();
                return;
            }

            mainMenuScreen?.TryHandleBackNavigation();
        }

        private void SubscribeEvents()
        {
            if (eventsSubscribed || mainMenuScreen == null
                || playerEntryPanel == null || rankingScreen == null)
            {
                return;
            }

            playerEntryPanel.LoginRequested += HandleSavedIdLogin;
            playerEntryPanel.NewIdRequested += HandleNewId;
            playerEntryPanel.LogoutRequested += HandleLogout;
            mainMenuScreen.StartRequested += OpenGameSetup;
            mainMenuScreen.GameStartConfirmed += HandleGameStartConfirmed;
            mainMenuScreen.RankingRequested += OpenRanking;
            mainMenuScreen.ReturnToLoginRequested += ReturnToLoginScreen;
            mainMenuScreen.StageSelected += HandleStageSelected;
            mainMenuScreen.DifficultySelected += HandleDifficultySelected;
            eventsSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!eventsSubscribed)
            {
                return;
            }

            if (playerEntryPanel != null)
            {
                playerEntryPanel.LoginRequested -= HandleSavedIdLogin;
                playerEntryPanel.NewIdRequested -= HandleNewId;
                playerEntryPanel.LogoutRequested -= HandleLogout;
            }
            if (mainMenuScreen != null)
            {
                mainMenuScreen.StartRequested -= OpenGameSetup;
                mainMenuScreen.GameStartConfirmed -= HandleGameStartConfirmed;
                mainMenuScreen.RankingRequested -= OpenRanking;
                mainMenuScreen.ReturnToLoginRequested -= ReturnToLoginScreen;
                mainMenuScreen.StageSelected -= HandleStageSelected;
                mainMenuScreen.DifficultySelected -= HandleDifficultySelected;
            }
            eventsSubscribed = false;
        }

        private void HandleSavedIdLogin()
        {
            if (accountOperationInProgress)
            {
                return;
            }
            accountOperationInProgress = true;
            playerEntryPanel.SetBusy(true);
            playerEntryPanel.SetStatus("로그인 정보를 확인하고 있습니다...");
            TilePuzzleNetworkRuntime.Instance.Accounts.Login(
                HandleLoginCompleted);
        }

        private void HandleNewId(bool confirmedIdentityReset)
        {
            if (accountOperationInProgress)
            {
                return;
            }
            accountOperationInProgress = true;
            playerEntryPanel.SetBusy(true);
            playerEntryPanel.SetStatus("새 ID를 발급하고 있습니다...");
            TilePuzzleNetworkRuntime.Instance.Accounts.Register(
                confirmedIdentityReset,
                HandleRegistrationCompleted);
        }

        private void HandleLoginCompleted(AccountOperationResult result)
        {
            if (this == null)
            {
                return;
            }
            accountOperationInProgress = false;
            playerEntryPanel.SetBusy(false);
            if (result != null && result.Success)
            {
                ShowAuthenticatedMenu();
                TilePuzzleNetworkRuntime.Instance.OnAccountAuthenticated();
                return;
            }
            playerEntryPanel.SetStatus(
                result?.Message ?? "로그인을 완료할 수 없습니다.");
        }

        private void HandleRegistrationCompleted(AccountOperationResult result)
        {
            if (this == null)
            {
                return;
            }
            accountOperationInProgress = false;
            ShowPlayerEntry();
            playerEntryPanel.SetBusy(false);
            playerEntryPanel.SetStatus(
                result?.Message ?? "ID를 발급할 수 없습니다.");
        }

        private void ShowAuthenticatedMenu(bool showGameSetup = false)
        {
            playerEntryPanel.Hide();
            mainMenuScreen.SetPlayerId(PlayerSession.PlayerId);
            mainMenuScreen.SetSelectedStage(selectedStage);
            mainMenuScreen.SetSelectedDifficulty(selectedDifficulty);
            mainMenuScreen.SetContentVisible(true);
            mainMenuScreen.ShowGameSetup(showGameSetup);
        }

        private void InitializeStageSelection()
        {
            if (!StageSelectionSession.HasSelection)
            {
                int fallbackGridSize = rankingStageConfig != null
                    ? rankingStageConfig.GridSize
                    : StageCatalog.DefaultStage.GridSize;
                if (!StageSelectionSession.TrySelectGridSize(fallbackGridSize))
                {
                    StageSelectionSession.TrySelectGridSize(StageCatalog.DefaultStage.GridSize);
                }
            }

            selectedStage = StageSelectionSession.Current;
            selectedGameMode = StageSelectionSession.CurrentGameMode;
            selectedDifficulty = StageSelectionSession.CurrentDifficulty;
            mainMenuScreen.SetSelectedStage(selectedStage);
            mainMenuScreen.SetSelectedDifficulty(selectedDifficulty);
        }

        private void HandleStageSelected(int gridSize)
        {
            if (!StageSelectionSession.TrySelectGridSize(gridSize))
            {
                Debug.LogError($"Unsupported stage grid size: {gridSize}.");
                return;
            }

            selectedStage = StageSelectionSession.Current;
            mainMenuScreen.SetSelectedStage(selectedStage);
        }

        private void HandleDifficultySelected(GameDifficulty difficulty)
        {
            if (!StageSelectionSession.TrySelectDifficulty(difficulty))
            {
                Debug.LogError($"Unsupported difficulty: {difficulty}.");
                return;
            }

            selectedDifficulty = StageSelectionSession.CurrentDifficulty;
            selectedGameMode = StageSelectionSession.CurrentGameMode;
            mainMenuScreen.SetSelectedDifficulty(selectedDifficulty);
        }

        private void OpenGameSetup()
        {
            if (!PlayerSession.IsAuthenticatedThisRun || !PlayerSession.HasValidPlayerId)
            {
                return;
            }

            mainMenuScreen.SetSelectedStage(selectedStage);
            mainMenuScreen.SetSelectedDifficulty(selectedDifficulty);
            mainMenuScreen.ShowGameSetup(true);
        }

        private void HandleGameStartConfirmed()
        {
            if (!PlayerSession.IsAuthenticatedThisRun || !PlayerSession.HasValidPlayerId)
            {
                return;
            }
            if (!GameDifficultyCatalog.IsImplemented(selectedDifficulty))
            {
                return;
            }

            mainMenuScreen.ShowGameSetup(false);
            SceneNavigator.LoadGame();
        }

        private void OpenRanking()
        {
            rankingScreen.OpenForStage(
                selectedStage.StageNumber,
                selectedStage.GridSize,
                selectedDifficulty);
        }

        private void HandleLogout()
        {
            accountOperationInProgress = false;
            PlayerSession.LogoutRuntimeOnly();
            ShowPlayerEntry();
            playerEntryPanel.SetStatus(
                "로그아웃했습니다. 저장된 ID로 다시 로그인할 수 있습니다.");
        }

        private void ReturnToLoginScreen()
        {
            PlayerSession.ClearRuntimeAuthentication();
            ShowPlayerEntry();
        }

        private void ShowPlayerEntry()
        {
            rankingScreen.CloseWithoutNotification();
            mainMenuScreen.SetContentVisible(false);
            playerEntryPanel.Show(PlayerSession.PlayerId, PlayerSession.HasValidPlayerId);
            playerEntryPanel.SetBusy(accountOperationInProgress);
        }
    }
}

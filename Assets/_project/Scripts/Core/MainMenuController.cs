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
            if (PlayerSession.AuthenticateWithSavedId())
            {
                ShowAuthenticatedMenu();
            }
        }

        private void HandleNewId()
        {
            PlayerSession.CreateAndSaveNewId();
            ShowPlayerEntry();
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
            PlayerSession.LogoutAndClearSavedId();
            ShowPlayerEntry();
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
        }
    }
}

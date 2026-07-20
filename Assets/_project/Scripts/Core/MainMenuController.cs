using UnityEngine;

namespace TilePuzzle
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private MainMenuScreenController mainMenuScreen;
        [SerializeField] private PlayerEntryPanelController playerEntryPanel;
        [SerializeField] private RankingScreenController rankingScreen;
        [SerializeField] private StageConfig rankingStageConfig = new StageConfig();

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

            if (PlayerSession.IsAuthenticatedThisRun && PlayerSession.HasValidPlayerId)
            {
                ShowAuthenticatedMenu();
            }
            else
            {
                mainMenuScreen.SetContentVisible(false);
                playerEntryPanel.Show(PlayerSession.PlayerId, PlayerSession.HasValidPlayerId);
            }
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
            mainMenuScreen.StartRequested += SceneNavigator.LoadGame;
            mainMenuScreen.RankingRequested += OpenRanking;
            mainMenuScreen.ReturnToLoginRequested += ReturnToLoginScreen;
            mainMenuScreen.LogoutRequested += HandleLogout;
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
            }
            if (mainMenuScreen != null)
            {
                mainMenuScreen.StartRequested -= SceneNavigator.LoadGame;
                mainMenuScreen.RankingRequested -= OpenRanking;
                mainMenuScreen.ReturnToLoginRequested -= ReturnToLoginScreen;
                mainMenuScreen.LogoutRequested -= HandleLogout;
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
            PlayerSession.CreateAndAuthenticateNewId();
            ShowAuthenticatedMenu();
        }

        private void ShowAuthenticatedMenu()
        {
            playerEntryPanel.Hide();
            mainMenuScreen.SetPlayerId(PlayerSession.PlayerId);
            mainMenuScreen.SetContentVisible(true);
        }

        private void OpenRanking()
        {
            rankingScreen.OpenForStage(
                rankingStageConfig.StageNumber,
                rankingStageConfig.GridSize);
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

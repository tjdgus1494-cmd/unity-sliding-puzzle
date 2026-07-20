using System;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class MainMenuScreenController : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenuContent;
        [SerializeField] private Text playerIdText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button returnToLoginButton;
        [SerializeField] private Button logoutButton;

        public event Action StartRequested;
        public event Action RankingRequested;
        public event Action ReturnToLoginRequested;
        public event Action LogoutRequested;

        private void Awake()
        {
            startButton?.onClick.AddListener(HandleStartRequested);
            rankingButton?.onClick.AddListener(HandleRankingRequested);
            returnToLoginButton?.onClick.AddListener(HandleReturnToLoginRequested);
            logoutButton?.onClick.AddListener(HandleLogoutRequested);
        }

        private void OnDestroy()
        {
            startButton?.onClick.RemoveListener(HandleStartRequested);
            rankingButton?.onClick.RemoveListener(HandleRankingRequested);
            returnToLoginButton?.onClick.RemoveListener(HandleReturnToLoginRequested);
            logoutButton?.onClick.RemoveListener(HandleLogoutRequested);
        }

        public void SetContentVisible(bool visible)
        {
            mainMenuContent?.SetActive(visible);
            if (startButton != null) startButton.interactable = visible;
            if (rankingButton != null) rankingButton.interactable = visible;
            if (returnToLoginButton != null) returnToLoginButton.interactable = visible;
            if (logoutButton != null) logoutButton.interactable = visible;
        }

        public void SetPlayerId(string playerId)
        {
            if (playerIdText != null)
            {
                playerIdText.text = $"ID: {playerId}";
            }
        }

        private void HandleStartRequested()
        {
            StartRequested?.Invoke();
        }

        private void HandleRankingRequested()
        {
            RankingRequested?.Invoke();
        }

        private void HandleReturnToLoginRequested()
        {
            ReturnToLoginRequested?.Invoke();
        }

        private void HandleLogoutRequested()
        {
            LogoutRequested?.Invoke();
        }
    }
}

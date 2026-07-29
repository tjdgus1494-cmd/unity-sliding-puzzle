using System;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class PlayerEntryPanelController : MonoBehaviour
    {
        [SerializeField] private Text savedIdText;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button newIdButton;
        [SerializeField] private Button logoutButton;
        [SerializeField] private Text statusText;

        public event Action LoginRequested;
        public event Action NewIdRequested;
        public event Action LogoutRequested;

        private void Awake()
        {
            loginButton?.onClick.AddListener(HandleLoginRequested);
            newIdButton?.onClick.AddListener(HandleNewIdRequested);
            logoutButton?.onClick.AddListener(HandleLogoutRequested);
        }

        private void OnDestroy()
        {
            loginButton?.onClick.RemoveListener(HandleLoginRequested);
            newIdButton?.onClick.RemoveListener(HandleNewIdRequested);
            logoutButton?.onClick.RemoveListener(HandleLogoutRequested);
        }

        public void Show(string savedId, bool canLogin)
        {
            gameObject.SetActive(true);
            if (savedIdText != null)
            {
                savedIdText.text = canLogin ? savedId : "저장된 ID 없음";
            }
            if (loginButton != null)
            {
                loginButton.interactable = canLogin;
            }
            if (logoutButton != null)
            {
                logoutButton.interactable = canLogin;
            }
            if (statusText != null)
            {
                statusText.text = canLogin
                    ? "저장된 ID를 확인한 뒤 로그인 버튼을 눌러 주세요."
                    : "새 ID를 발급해 주세요.";
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void SetBusy(bool busy)
        {
            if (loginButton != null)
            {
                loginButton.interactable = !busy && PlayerSession.HasValidPlayerId;
            }
            if (newIdButton != null)
            {
                newIdButton.interactable = !busy;
            }
            if (logoutButton != null)
            {
                logoutButton.interactable = !busy && PlayerSession.HasValidPlayerId;
            }
        }

        public void SetStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message ?? string.Empty;
            }
        }

        private void HandleLoginRequested()
        {
            LoginRequested?.Invoke();
        }

        private void HandleNewIdRequested()
        {
            NewIdRequested?.Invoke();
        }

        private void HandleLogoutRequested()
        {
            LogoutRequested?.Invoke();
        }
    }
}

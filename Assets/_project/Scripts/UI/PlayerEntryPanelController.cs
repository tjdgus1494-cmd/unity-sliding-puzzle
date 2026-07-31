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
        private Text newIdButtonLabel;
        private bool identityResetConfirmationPending;

        public event Action LoginRequested;
        public event Action<bool> NewIdRequested;
        public event Action LogoutRequested;
        public bool IsIdentityResetConfirmationPending =>
            identityResetConfirmationPending;

        private void Awake()
        {
            newIdButtonLabel =
                newIdButton?.GetComponentInChildren<Text>(true);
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
            CancelIdentityResetConfirmation();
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
            RefreshNewIdButtonLabel();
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
            CancelIdentityResetConfirmation();
            LoginRequested?.Invoke();
        }

        private void HandleNewIdRequested()
        {
            bool hasExistingIdentity = PlayerSession.HasPersistentIdentity;
            if (hasExistingIdentity
                && !identityResetConfirmationPending)
            {
                identityResetConfirmationPending = true;
                RefreshNewIdButtonLabel();
                SetStatus(
                    "현재 계정은 이메일·비밀번호 복구가 없습니다. 새 ID로 "
                    + "초기화하면 기존 계정에 다시 접근할 수 없습니다. "
                    + "계속하려면 초기화 확인 버튼을 한 번 더 눌러 주세요.");
                return;
            }

            bool confirmedReset =
                hasExistingIdentity && identityResetConfirmationPending;
            identityResetConfirmationPending = false;
            RefreshNewIdButtonLabel();
            NewIdRequested?.Invoke(confirmedReset);
        }

        private void HandleLogoutRequested()
        {
            CancelIdentityResetConfirmation();
            LogoutRequested?.Invoke();
        }

        private void CancelIdentityResetConfirmation()
        {
            identityResetConfirmationPending = false;
            RefreshNewIdButtonLabel();
        }

        private void RefreshNewIdButtonLabel()
        {
            if (newIdButtonLabel == null && newIdButton != null)
            {
                newIdButtonLabel =
                    newIdButton.GetComponentInChildren<Text>(true);
            }
            if (newIdButtonLabel == null)
            {
                return;
            }

            if (identityResetConfirmationPending)
            {
                newIdButtonLabel.text = "초기화 확인";
            }
            else
            {
                newIdButtonLabel.text = PlayerSession.HasPersistentIdentity
                    ? "새 ID로 초기화"
                    : "새 ID 발급";
            }
        }
    }
}

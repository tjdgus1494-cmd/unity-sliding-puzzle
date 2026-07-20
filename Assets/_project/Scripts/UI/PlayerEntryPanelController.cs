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
        [SerializeField] private Text statusText;

        public event Action LoginRequested;
        public event Action NewIdRequested;

        private void Awake()
        {
            loginButton?.onClick.AddListener(HandleLoginRequested);
            newIdButton?.onClick.AddListener(HandleNewIdRequested);
        }

        private void OnDestroy()
        {
            loginButton?.onClick.RemoveListener(HandleLoginRequested);
            newIdButton?.onClick.RemoveListener(HandleNewIdRequested);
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
            if (statusText != null)
            {
                statusText.text = canLogin
                    ? "저장된 ID로 로그인하거나 새 ID를 발급할 수 있습니다."
                    : "새 ID를 발급해 주세요.";
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void HandleLoginRequested()
        {
            LoginRequested?.Invoke();
        }

        private void HandleNewIdRequested()
        {
            NewIdRequested?.Invoke();
        }
    }
}

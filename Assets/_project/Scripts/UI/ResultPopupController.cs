using System;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class ResultPopupController : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private Text playerIdText;
        [SerializeField] private Text moveCountText;
        [SerializeField] private Text clearTimeText;
        [SerializeField] private Text rankingStatusText;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button mainMenuButton;

        public event Action RestartRequested;
        public event Action RankingRequested;
        public event Action MainMenuRequested;

        private void Awake()
        {
            restartButton?.onClick.AddListener(HandleRestartRequested);
            rankingButton?.onClick.AddListener(HandleRankingRequested);
            mainMenuButton?.onClick.AddListener(HandleMainMenuRequested);
        }

        private void OnDestroy()
        {
            restartButton?.onClick.RemoveListener(HandleRestartRequested);
            rankingButton?.onClick.RemoveListener(HandleRankingRequested);
            mainMenuButton?.onClick.RemoveListener(HandleMainMenuRequested);
        }

        public void Show(GameRecord record, bool registeredForRanking)
        {
            if (titleText != null) titleText.text = "퍼즐 완성!";
            if (playerIdText != null) playerIdText.text = $"ID: {record.playerId}";
            if (moveCountText != null) moveCountText.text = $"이동 횟수: {record.moveCount}";
            if (clearTimeText != null)
            {
                int seconds = Mathf.Max(0, Mathf.FloorToInt(record.clearTime));
                clearTimeText.text = $"클리어 시간: {seconds / 60:00}:{seconds % 60:00}";
            }
            if (rankingStatusText != null)
            {
                rankingStatusText.text = registeredForRanking
                    ? "순위표에 기록되었습니다."
                    : "힌트를 사용하여 순위에 등록되지 않습니다.";
            }
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void HandleRestartRequested() => RestartRequested?.Invoke();
        private void HandleRankingRequested() => RankingRequested?.Invoke();
        private void HandleMainMenuRequested() => MainMenuRequested?.Invoke();
    }
}

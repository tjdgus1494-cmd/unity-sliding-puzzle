using System;
using System.Collections.Generic;
using UnityEngine;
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
        [SerializeField] private Button rankingButton;
        [SerializeField] private PuzzleBoardView boardView;
        [SerializeField] private Text hintStatusText;
        [SerializeField] private Text hintButtonText;
        [SerializeField] private Button hintButton;
        [SerializeField] private Button shuffleButton;
        [SerializeField] private Button mainMenuButton;

        public event Action<int> TileClicked;
        public event Action RestartRequested;
        public event Action RankingRequested;
        public event Action HintRequested;
        public event Action ShuffleRequested;
        public event Action MainMenuRequested;

        private void Awake()
        {
            restartButton?.onClick.AddListener(HandleRestartRequested);
            rankingButton?.onClick.AddListener(HandleRankingRequested);
            hintButton?.onClick.AddListener(HandleHintRequested);
            shuffleButton?.onClick.AddListener(HandleShuffleRequested);
            mainMenuButton?.onClick.AddListener(HandleMainMenuRequested);
            if (boardView != null)
            {
                boardView.TileClicked += HandleTileClicked;
            }
        }

        private void OnDestroy()
        {
            restartButton?.onClick.RemoveListener(HandleRestartRequested);
            rankingButton?.onClick.RemoveListener(HandleRankingRequested);
            hintButton?.onClick.RemoveListener(HandleHintRequested);
            shuffleButton?.onClick.RemoveListener(HandleShuffleRequested);
            mainMenuButton?.onClick.RemoveListener(HandleMainMenuRequested);
            if (boardView != null)
            {
                boardView.TileClicked -= HandleTileClicked;
            }
        }

        public bool Initialize(string playerId, int gridSize)
        {
            if (playerIdText != null)
            {
                playerIdText.text = $"ID: {playerId}";
            }
            return boardView != null && boardView.Initialize(gridSize);
        }

        public void RefreshBoard(IReadOnlyList<int> board, bool inputEnabled)
        {
            boardView?.Refresh(board, inputEnabled);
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
                elapsedTimeText.text = $"진행시간 {seconds / 60:00}:{seconds % 60:00}";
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
            if (hintStatusText != null)
            {
                hintStatusText.gameObject.SetActive(visible);
                hintStatusText.text = message;
            }
            if (hintButtonText != null)
            {
                hintButtonText.text = visible ? "힌트 숨기기" : "힌트 보기";
            }
        }

        private void HandleTileClicked(int index)
        {
            TileClicked?.Invoke(index);
        }

        private void HandleRestartRequested() => RestartRequested?.Invoke();
        private void HandleRankingRequested() => RankingRequested?.Invoke();
        private void HandleHintRequested() => HintRequested?.Invoke();
        private void HandleShuffleRequested() => ShuffleRequested?.Invoke();
        private void HandleMainMenuRequested() => MainMenuRequested?.Invoke();
    }
}

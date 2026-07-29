using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class RankingScreenController : MonoBehaviour
    {
        private enum SortMode { MoveCount, ClearTime }

        [SerializeField] private Text currentPlayerIdText;
        [SerializeField] private Button moveSortButton;
        [SerializeField] private Button timeSortButton;
        [SerializeField] private RectTransform content;
        [SerializeField] private RankingRowView rankingRowPrefab;
        [SerializeField] private Text emptyMessageText;
        [SerializeField] private Button backButton;
        private readonly HardModeConfig hardModeConfig = new HardModeConfig();

        private readonly List<RankingRowView> rows = new List<RankingRowView>();
        private SortMode sortMode;
        private int currentStageNumber = 1;
        private int currentGridSize = 3;
        private GameDifficulty currentDifficulty = GameDifficulty.Difficulty1;
        private int requestVersion;
        private string sourceLabel = "로컬 기록";

        public event Action Closed;
        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            moveSortButton?.onClick.AddListener(ShowMoveRanking);
            timeSortButton?.onClick.AddListener(ShowTimeRanking);
            backButton?.onClick.AddListener(Close);
        }

        private void OnDestroy()
        {
            moveSortButton?.onClick.RemoveListener(ShowMoveRanking);
            timeSortButton?.onClick.RemoveListener(ShowTimeRanking);
            backButton?.onClick.RemoveListener(Close);
        }

        public void Open()
        {
            OpenForStage(currentStageNumber, currentGridSize, currentDifficulty);
        }

        public void OpenForStage(int stageNumber, int gridSize)
        {
            OpenForStage(stageNumber, gridSize, GameMode.Normal);
        }

        public void OpenForStage(int stageNumber, int gridSize, GameMode gameMode)
        {
            OpenForStage(
                stageNumber, gridSize,
                GameDifficultyCatalog.FromLegacyGameMode(gameMode));
        }

        public void OpenForStage(
            int stageNumber,
            int gridSize,
            GameDifficulty difficulty)
        {
            if (!GameDifficultyCatalog.IsImplemented(difficulty))
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
            currentStageNumber = Mathf.Max(1, stageNumber);
            currentGridSize = Mathf.Max(2, gridSize);
            currentDifficulty = difficulty;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            requestVersion++;
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        public void CloseWithoutNotification()
        {
            requestVersion++;
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            UpdateHeader();
            RebuildRows();
        }

        private void ShowMoveRanking()
        {
            sortMode = SortMode.MoveCount;
            RebuildRows();
        }

        private void ShowTimeRanking()
        {
            sortMode = SortMode.ClearTime;
            RebuildRows();
        }

        private void RebuildRows()
        {
            ClearRows();
            UpdateSortButtons();
            int version = ++requestVersion;
            if (TilePuzzleNetworkRuntime.Instance.Leaderboards.IsConfigured)
            {
                sourceLabel = "온라인 불러오는 중";
                UpdateHeader();
                SetEmptyMessage(true, "온라인 순위를 불러오는 중...");
                int ruleVersion = hardModeConfig.CreateRuntimeSnapshot()
                    .RuleSetVersion;
                TilePuzzleNetworkRuntime.Instance.Leaderboards.Fetch(
                    currentStageNumber,
                    currentGridSize,
                    currentDifficulty,
                    sortMode == SortMode.MoveCount,
                    ruleVersion,
                    result => HandleRemoteResult(version, result));
                return;
            }

            ShowLocalFallback("오프라인 기록");
        }

        private void HandleRemoteResult(
            int version,
            ApiCallResult<LeaderboardResponseDto> result)
        {
            if (this == null || !IsVisible || version != requestVersion)
            {
                return;
            }
            if (result != null && result.IsSuccess)
            {
                sourceLabel = "온라인 순위";
                UpdateHeader();
                DisplayRemoteRows(result.Value?.rows);
                return;
            }
            ShowLocalFallback("서버 연결 실패 · 오프라인 기록");
        }

        private void ShowLocalFallback(string label)
        {
            sourceLabel = label;
            UpdateHeader();
            List<GameRecord> bestByPlayer = SelectBestRecordsForStage(
                GameRecordRepository.LoadRecords(),
                currentStageNumber,
                currentGridSize,
                currentDifficulty,
                sortMode == SortMode.ClearTime);

            SetEmptyMessage(bestByPlayer.Count == 0, "표시할 기록이 없습니다.");
            if (rankingRowPrefab == null || content == null)
            {
                return;
            }

            for (int index = 0; index < bestByPlayer.Count; index++)
            {
                GameRecord record = bestByPlayer[index];
                RankingRowView row = Instantiate(rankingRowPrefab, content);
                bool isCurrent = string.Equals(
                    record.playerId, PlayerSession.PlayerId, StringComparison.OrdinalIgnoreCase);
                row.SetData(index + 1, record, isCurrent, index % 2 == 1);
                rows.Add(row);
            }
            content.anchoredPosition = Vector2.zero;
        }

        private void DisplayRemoteRows(List<LeaderboardRowDto> remoteRows)
        {
            ClearRows();
            int count = remoteRows?.Count ?? 0;
            SetEmptyMessage(count == 0, "온라인 순위 기록이 없습니다.");
            if (rankingRowPrefab == null || content == null)
            {
                return;
            }

            for (int index = 0; index < count; index++)
            {
                LeaderboardRowDto remote = remoteRows[index];
                GameRecord record = new GameRecord
                {
                    stageNumber = currentStageNumber,
                    gridSize = currentGridSize,
                    playerId = remote.playerCode,
                    moveCount = remote.moveCount,
                    clearTime = Mathf.Max(0, remote.clearTimeMs) / 1000f,
                    completedAt = remote.completedAtUtc,
                    gameDifficulty = currentDifficulty
                };
                RankingRowView row = Instantiate(rankingRowPrefab, content);
                bool isCurrent = string.Equals(
                    record.playerId,
                    PlayerSession.PlayerId,
                    StringComparison.OrdinalIgnoreCase);
                row.SetData(
                    remote.rank > 0 ? remote.rank : index + 1,
                    record,
                    isCurrent,
                    index % 2 == 1);
                rows.Add(row);
            }
            content.anchoredPosition = Vector2.zero;
        }

        private void SetEmptyMessage(bool visible, string message)
        {
            if (emptyMessageText == null)
            {
                return;
            }
            emptyMessageText.text = message;
            emptyMessageText.gameObject.SetActive(visible);
        }

        private void UpdateHeader()
        {
            if (currentPlayerIdText == null)
            {
                return;
            }
            string filter =
                $"{currentGridSize}×{currentGridSize} · "
                + GameDifficultyCatalog.GetDisplayName(currentDifficulty);
            currentPlayerIdText.text = PlayerSession.HasValidPlayerId
                ? $"{filter}\n내 ID: {PlayerSession.PlayerId} · {sourceLabel}"
                : $"{filter}\n로그인이 필요합니다. · {sourceLabel}";
        }

        public static List<GameRecord> SelectBestRecordsForStage(
            IEnumerable<GameRecord> records,
            int stageNumber,
            int gridSize,
            bool sortByTime)
        {
            return SelectBestRecordsForStage(
                records, stageNumber, gridSize, GameMode.Normal, sortByTime);
        }

        public static List<GameRecord> SelectBestRecordsForStage(
            IEnumerable<GameRecord> records,
            int stageNumber,
            int gridSize,
            GameMode gameMode,
            bool sortByTime)
        {
            return SelectBestRecordsForStage(
                records, stageNumber, gridSize,
                GameDifficultyCatalog.FromLegacyGameMode(gameMode), sortByTime);
        }

        public static List<GameRecord> SelectBestRecordsForStage(
            IEnumerable<GameRecord> records,
            int stageNumber,
            int gridSize,
            GameDifficulty difficulty,
            bool sortByTime)
        {
            IEnumerable<GameRecord> filtered = (records ?? Enumerable.Empty<GameRecord>())
                .Where(record => record != null
                                 && record.stageNumber == stageNumber
                                 && record.gridSize == gridSize
                                 && record.gameDifficulty == difficulty
                                 && !record.isCustomHardSetup
                                 && record.eligibleForLeaderboard
                                 && !record.usedOptimalHint
                                 && !string.IsNullOrWhiteSpace(record.playerId));
            IEnumerable<GameRecord> bestByPlayer = Sort(filtered, sortByTime)
                .GroupBy(record => record.playerId, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First());
            return Sort(bestByPlayer, sortByTime).ToList();
        }

        private static IOrderedEnumerable<GameRecord> Sort(
            IEnumerable<GameRecord> records,
            bool sortByTime)
        {
            return sortByTime
                ? records.OrderBy(record => record.clearTime).ThenBy(record => record.moveCount)
                : records.OrderBy(record => record.moveCount).ThenBy(record => record.clearTime);
        }

        private void ClearRows()
        {
            for (int index = 0; index < rows.Count; index++)
            {
                if (rows[index] != null)
                {
                    rows[index].gameObject.SetActive(false);
                    Destroy(rows[index].gameObject);
                }
            }
            rows.Clear();
        }

        private void UpdateSortButtons()
        {
            Color selected = new Color32(64, 125, 255, 255);
            Color normal = new Color32(53, 67, 91, 255);
            if (moveSortButton != null && moveSortButton.image != null)
            {
                moveSortButton.image.color =
                    sortMode == SortMode.MoveCount ? selected : normal;
            }
            if (timeSortButton != null && timeSortButton.image != null)
            {
                timeSortButton.image.color =
                    sortMode == SortMode.ClearTime ? selected : normal;
            }
        }
    }
}

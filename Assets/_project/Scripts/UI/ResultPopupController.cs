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
        [SerializeField] private Text progressionText;
        [SerializeField] private Button nextStageButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button mainMenuButton;

        public event Action RestartRequested;
        public event Action RankingRequested;
        public event Action BackRequested;
        public event Action NextStageRequested;
        public bool IsVisible => gameObject.activeSelf;

        private void Awake()
        {
            restartButton?.onClick.AddListener(HandleRestartRequested);
            rankingButton?.onClick.AddListener(HandleRankingRequested);
            mainMenuButton?.onClick.AddListener(HandleMainMenuRequested);
            nextStageButton?.onClick.AddListener(HandleNextStageRequested);
        }

        private void OnDestroy()
        {
            restartButton?.onClick.RemoveListener(HandleRestartRequested);
            rankingButton?.onClick.RemoveListener(HandleRankingRequested);
            mainMenuButton?.onClick.RemoveListener(HandleMainMenuRequested);
            nextStageButton?.onClick.RemoveListener(HandleNextStageRequested);
        }

        public void Show(GameRecord record, bool registeredForRanking)
        {
            Show(record, registeredForRanking, StageCatalog.DefaultStage);
        }

        public void Show(
            GameRecord record,
            bool registeredForRanking,
            RuntimeStageConfig currentStage)
        {
            if (record == null)
            {
                Debug.LogError("ResultPopupController received a null record.");
                return;
            }

            if (restartButton != null) restartButton.gameObject.SetActive(true);
            if (rankingButton != null) rankingButton.gameObject.SetActive(true);
            if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(true);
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
                rankingStatusText.text = record.isCustomHardSetup
                    ? "밸런스 테스트 기록은 공식 순위표에 저장되지 않습니다."
                    : registeredForRanking
                        ? "순위표에 기록되었습니다."
                        : "힌트를 사용하여 순위표에 기록되지 않습니다.";
            }
            ConfigureProgression(currentStage, record);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void ShowFailure(
            string playerId,
            RuntimeStageConfig currentStage,
            GameMode gameMode)
        {
            ShowFailure(
                playerId, currentStage,
                GameDifficultyCatalog.FromLegacyGameMode(gameMode));
        }

        public void ShowFailure(
            string playerId,
            RuntimeStageConfig currentStage,
            GameDifficulty difficulty)
        {
            if (titleText != null) titleText.text = "시간 초과";
            if (playerIdText != null) playerIdText.text = $"ID: {playerId}";
            if (moveCountText != null) moveCountText.text = $"스테이지: {currentStage.DisplayName}";
            if (clearTimeText != null) clearTimeText.text = "남은 시간: 00:00";
            if (rankingStatusText != null)
            {
                rankingStatusText.text = "실패 기록은 순위표에 저장되지 않습니다.";
            }
            if (progressionText != null)
            {
                progressionText.text = GameDifficultyCatalog.IsHard(difficulty)
                    ? "재시작하면 시작 능력부터 다시 선택합니다."
                    : string.Empty;
            }
            if (nextStageButton != null) nextStageButton.gameObject.SetActive(false);
            if (rankingButton != null) rankingButton.gameObject.SetActive(false);
            if (restartButton != null) restartButton.gameObject.SetActive(true);
            if (mainMenuButton != null) mainMenuButton.gameObject.SetActive(true);
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void HandleRestartRequested() => RestartRequested?.Invoke();
        private void HandleRankingRequested() => RankingRequested?.Invoke();
        private void HandleMainMenuRequested() => BackRequested?.Invoke();
        private void HandleNextStageRequested() => NextStageRequested?.Invoke();

        private void ConfigureProgression(
            RuntimeStageConfig currentStage,
            GameRecord record)
        {
            bool hasNextStage = StageCatalog.TryGetNextStage(
                currentStage, out RuntimeStageConfig nextStage);
            string nextStageMessage = hasNextStage
                ? $"{nextStage.DisplayName} 스테이지로 이어갈까요?"
                : "모든 스테이지를 완료했습니다!";

            if (progressionText != null)
            {
                if (record.gameMode == GameMode.Hard)
                {
                    string exchange = record.numberExchangeUsed ? "사용" : "미사용";
                    string jump = record.jumpUsed ? "사용" : "미사용";
                    progressionText.text =
                        $"{GameDifficultyCatalog.GetDisplayName(record.gameDifficulty)}\n"
                        + $"하드 규칙: {GetRuleSummary(record.selectedHardRules)}\n"
                        + $"시작 보너스: {GetPerkName(record.selectedStartPerk)} | "
                        + $"교환 {exchange} | 점프 {jump}\n{nextStageMessage}";
                }
                else
                {
                    progressionText.text = nextStageMessage;
                }
            }

            if (nextStageButton == null) return;
            nextStageButton.gameObject.SetActive(hasNextStage);
            if (!hasNextStage) return;

            Text label = nextStageButton.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = $"{nextStage.DisplayName} 도전";
            }
        }

        private static string GetPerkName(HardStartPerk perk)
        {
            switch (perk)
            {
                case HardStartPerk.FullBoardPreview: return "추가 보너스 없음";
                case HardStartPerk.ExtraTime: return "시간 +15초";
                case HardStartPerk.JumpCharge: return "점프권 1회";
                default: return "없음";
            }
        }

        private static string GetRuleSummary(HardRuleModifier rules)
        {
            if (rules == HardRuleModifier.None) return "없음";
            var names = new System.Collections.Generic.List<string>();
            if ((rules & HardRuleModifier.Blind) != 0) names.Add("블라인드");
            if ((rules & HardRuleModifier.Fog) != 0) names.Add("시야 제한");
            if ((rules & HardRuleModifier.ImmediateUndoLock) != 0)
                names.Add("되돌리기 금지");
            if ((rules & HardRuleModifier.Rotation) != 0) names.Add("회전");
            return string.Join(", ", names);
        }
    }
}

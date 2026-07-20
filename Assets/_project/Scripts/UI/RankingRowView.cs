using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class RankingRowView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private Outline currentPlayerOutline;
        [SerializeField] private Text rankText;
        [SerializeField] private Text moveCountText;
        [SerializeField] private Text clearTimeText;
        [SerializeField] private Text playerIdText;

        private static readonly Color NormalColor = Color.white;
        private static readonly Color AlternateColor = new Color32(247, 248, 251, 255);
        private static readonly Color GoldColor = new Color32(255, 232, 142, 255);
        private static readonly Color SilverColor = new Color32(224, 229, 236, 255);
        private static readonly Color BronzeColor = new Color32(222, 177, 135, 255);
        private static readonly Color TextColor = new Color32(22, 28, 42, 255);

        public void SetData(int rank, GameRecord record, bool isCurrentPlayer, bool alternate)
        {
            if (rankText != null)
            {
                rankText.text = rank switch
                {
                    1 => "1위 금",
                    2 => "2위 은",
                    3 => "3위 동",
                    _ => $"{rank}위"
                };
                rankText.color = TextColor;
            }
            if (moveCountText != null)
            {
                moveCountText.text = record.moveCount.ToString();
                moveCountText.color = TextColor;
            }
            if (clearTimeText != null)
            {
                int seconds = Mathf.Max(0, Mathf.FloorToInt(record.clearTime));
                clearTimeText.text = $"{seconds / 60:00}:{seconds % 60:00}";
                clearTimeText.color = TextColor;
            }
            if (playerIdText != null)
            {
                playerIdText.text = record.playerId;
                playerIdText.fontStyle = isCurrentPlayer ? FontStyle.Bold : FontStyle.Normal;
                playerIdText.color = TextColor;
            }
            if (background != null)
            {
                background.color = rank switch
                {
                    1 => GoldColor,
                    2 => SilverColor,
                    3 => BronzeColor,
                    _ => alternate ? AlternateColor : NormalColor
                };
            }
            if (currentPlayerOutline != null)
            {
                currentPlayerOutline.enabled = isCurrentPlayer;
            }
        }
    }
}

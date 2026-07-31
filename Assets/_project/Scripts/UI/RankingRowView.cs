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

        private static readonly Color NormalColor = PuzzleUiTheme.DefaultSurface;
        private static readonly Color AlternateColor =
            PuzzleUiTheme.DefaultSecondaryBackground;
        private static readonly Color CurrentPlayerColor =
            new Color32(231, 239, 226, 255);
        private static readonly Color TextColor = PuzzleUiTheme.DefaultPrimaryText;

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
                playerIdText.fontStyle = FontStyle.Normal;
                playerIdText.color = TextColor;
            }
            if (background != null)
            {
                background.color = isCurrentPlayer
                    ? CurrentPlayerColor
                    : alternate ? AlternateColor : NormalColor;
            }
            if (currentPlayerOutline != null)
            {
                currentPlayerOutline.enabled = isCurrentPlayer;
                currentPlayerOutline.effectColor = PuzzleUiTheme.DefaultAccent;
                currentPlayerOutline.effectDistance = new Vector2(3f, 0f);
            }
        }
    }
}

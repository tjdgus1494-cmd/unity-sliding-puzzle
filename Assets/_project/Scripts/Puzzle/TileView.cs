using System;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class TileView : MonoBehaviour
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Text numberText;
        [SerializeField] private Button button;

        private int cellIndex;
        private Color normalColor = Color.white;
        private bool hasPresentation;
        private int renderedValue;
        private TilePresentationState renderedState;

        public event Action<int> Clicked;
        public int PresentationRevision { get; private set; }

        private void Awake()
        {
            if (backgroundImage != null)
            {
                normalColor = backgroundImage.color;
            }
            if (button != null)
            {
                button.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClicked);
            }
        }

        public void Initialize(int index)
        {
            cellIndex = index;
        }

        public void SetValue(int value, bool inputEnabled)
        {
            SetPresentation(value, TilePresentationState.Normal(inputEnabled));
        }

        public void SetPresentation(int value, TilePresentationState state)
        {
            if (hasPresentation && renderedValue == value && renderedState == state)
            {
                return;
            }

            hasPresentation = true;
            renderedValue = value;
            renderedState = state;
            PresentationRevision++;
            bool isEmpty = value == 0;
            if (backgroundImage != null)
            {
                backgroundImage.enabled = !isEmpty;
                Color color = normalColor;
                if (state.Dimmed)
                {
                    color = new Color(color.r * 0.28f, color.g * 0.28f, color.b * 0.28f, 0.45f);
                }
                if (state.RewardHighlighted)
                {
                    color = new Color32(255, 193, 7, 255);
                }
                if (state.ImmediateUndoBlocked)
                {
                    color = new Color32(198, 40, 40, 255);
                }
                if (state.ExchangeCorrectionPreview)
                {
                    color = new Color32(123, 31, 162, 255);
                }
                if (state.ValidCandidate)
                {
                    color = new Color32(38, 198, 218, 255);
                }
                if (state.Selected)
                {
                    color = new Color32(255, 152, 0, 255);
                }
                backgroundImage.color = color;
            }
            if (numberText != null)
            {
                numberText.text = isEmpty || !state.ShowNumber
                    ? string.Empty
                    : state.RewardHighlighted
                        ? $"↔ {value}"
                        : value.ToString();
            }
            if (button != null)
            {
                button.interactable = state.InputEnabled && !isEmpty;
            }
        }

        public void DisableInput()
        {
            if (button != null && button.interactable)
            {
                button.interactable = false;
            }
            hasPresentation = false;
        }

        private void HandleClicked()
        {
            Clicked?.Invoke(cellIndex);
        }
    }
}

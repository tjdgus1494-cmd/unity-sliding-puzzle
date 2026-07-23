using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class TileView : MonoBehaviour, IPointerDownHandler, ISubmitHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Text numberText;
        [SerializeField] private Button button;
        [SerializeField] private GameObject rewardGiftBackground;

        private int cellIndex;
        private Color normalColor = Color.white;
        private Color normalTextColor = Color.white;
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
            if (numberText != null)
            {
                normalTextColor = numberText.color;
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
                    color = new Color32(255, 216, 64, 255);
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
                    : value.ToString();
                numberText.color = state.RewardHighlighted
                    ? new Color32(74, 44, 0, 255)
                    : normalTextColor;
            }
            if (rewardGiftBackground != null)
            {
                rewardGiftBackground.SetActive(
                    !isEmpty && state.RewardHighlighted);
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

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null
                && eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            DispatchClick();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            DispatchClick();
        }

        private void DispatchClick()
        {
            if (button == null || !button.IsActive() || !button.IsInteractable())
            {
                return;
            }
            Clicked?.Invoke(cellIndex);
        }
    }
}

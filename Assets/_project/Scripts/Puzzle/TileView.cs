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

        public event Action<int> Clicked;

        private void Awake()
        {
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
            bool isEmpty = value == 0;
            if (backgroundImage != null)
            {
                backgroundImage.enabled = !isEmpty;
            }
            if (numberText != null)
            {
                numberText.text = isEmpty ? string.Empty : value.ToString();
            }
            if (button != null)
            {
                button.interactable = inputEnabled && !isEmpty;
            }
        }

        private void HandleClicked()
        {
            Clicked?.Invoke(cellIndex);
        }
    }
}

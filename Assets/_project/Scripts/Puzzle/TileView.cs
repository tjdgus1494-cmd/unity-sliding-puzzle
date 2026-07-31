using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TilePuzzle
{
    public sealed class TileView : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler, ISubmitHandler
    {
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Text numberText;
        [SerializeField] private Button button;
        [SerializeField] private GameObject rewardGiftBackground;
        [SerializeField] private Image tileHighlightImage;
        [SerializeField] private Image fogOverlay;
        [SerializeField] private Outline stateOutline;
        [SerializeField] private Outline undoLockOutline;
        [SerializeField] private Shadow tileShadow;
        [SerializeField] private Text stateMarkerText;
        [SerializeField] private Text undoLockMarkerText;

        private int cellIndex;
        private Color normalColor = Color.white;
        private Color normalTextColor = Color.white;
        private bool hasPresentation;
        private int renderedValue;
        private TilePresentationState renderedState;
        private Coroutine feedbackCoroutine;
        private Coroutine numberFadeCoroutine;
        private Coroutine rewardGlossCoroutine;
        private int configuredGridSize = 3;
        private static readonly Vector3 PressedScale =
            new Vector3(0.975f, 0.975f, 1f);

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

        public void ConfigureForGridSize(int gridSize)
        {
            int safeGridSize = Mathf.Clamp(gridSize, 3, 5);
            configuredGridSize = safeGridSize;
            if (numberText != null)
            {
                numberText.resizeTextForBestFit = true;
                numberText.resizeTextMinSize = safeGridSize == 3
                    ? 50
                    : safeGridSize == 4 ? 42 : 36;
                numberText.resizeTextMaxSize = safeGridSize == 3
                    ? 72
                    : safeGridSize == 4 ? 58 : 44;
            }
            ConfigureStateMarker(stateMarkerText, safeGridSize);
            ConfigureStateMarker(undoLockMarkerText, safeGridSize);
            if (tileShadow != null)
            {
                tileShadow.effectDistance = safeGridSize == 3
                    ? new Vector2(0f, -4f)
                    : safeGridSize == 4
                        ? new Vector2(0f, -3f)
                        : new Vector2(0f, -2f);
            }
            if (tileHighlightImage != null)
            {
                RectTransform highlightRect = tileHighlightImage.rectTransform;
                float height = safeGridSize == 3
                    ? 0.12f
                    : safeGridSize == 4 ? 0.09f : 0.065f;
                highlightRect.anchorMin = new Vector2(0.06f, 1f - height);
                highlightRect.anchorMax = new Vector2(0.94f, 0.96f);
                highlightRect.offsetMin = Vector2.zero;
                highlightRect.offsetMax = Vector2.zero;
            }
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

            bool hadPresentation = hasPresentation;
            int previousValue = renderedValue;
            TilePresentationState previousState = renderedState;
            hasPresentation = true;
            renderedValue = value;
            renderedState = state;
            PresentationRevision++;
            bool isEmpty = value == 0;
            if (backgroundImage != null)
            {
                backgroundImage.enabled = !isEmpty;
                backgroundImage.color = normalColor;
            }
            if (numberText != null)
            {
                numberText.color = normalTextColor;
                bool animateVisibility =
                    hadPresentation
                    && previousValue == value
                    && !isEmpty
                    && previousState.ShowNumber != state.ShowNumber;
                if (animateVisibility
                    && Application.isPlaying
                    && isActiveAndEnabled)
                {
                    StartNumberFade(value, state.ShowNumber);
                }
                else
                {
                    StopNumberFade();
                    numberText.text = isEmpty || !state.ShowNumber
                        ? string.Empty
                        : value.ToString();
                }
            }
            if (rewardGiftBackground != null)
            {
                rewardGiftBackground.SetActive(
                    !isEmpty && state.RewardHighlighted);
            }
            if (tileHighlightImage != null)
            {
                tileHighlightImage.gameObject.SetActive(!isEmpty);
            }
            if (fogOverlay != null)
            {
                fogOverlay.gameObject.SetActive(!isEmpty && state.Dimmed);
                fogOverlay.color = PuzzleUiTheme.DefaultFog;
            }
            ApplyStateDecoration(isEmpty, state);
            if (hadPresentation
                && previousValue == value
                && previousState.RewardHighlighted
                && !state.RewardHighlighted
                && !isEmpty)
            {
                StartRewardGloss();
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
            RestoreTransform();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null
                && eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }
            transform.localScale = PressedScale;
            DispatchClick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            RestoreTransform();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            RestoreTransform();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            DispatchClick();
        }

        public void PlayMoveFeedback()
        {
            StartFeedback(SettleFeedback());
        }

        public void PlayInvalidFeedback()
        {
            StartFeedback(InvalidFeedback());
        }

        private void OnDisable()
        {
            if (feedbackCoroutine != null)
            {
                StopCoroutine(feedbackCoroutine);
                feedbackCoroutine = null;
            }
            StopNumberFade();
            if (rewardGlossCoroutine != null)
            {
                StopCoroutine(rewardGlossCoroutine);
                rewardGlossCoroutine = null;
            }
            RestoreTransform();
        }

        private void DispatchClick()
        {
            if (button == null || !button.IsActive() || !button.IsInteractable())
            {
                return;
            }
            Clicked?.Invoke(cellIndex);
        }

        private void ApplyStateDecoration(
            bool isEmpty,
            TilePresentationState state)
        {
            Color outlineColor = PuzzleUiTheme.DefaultBorder;
            Vector2 outlineDistance = ResponsiveOutlineDistance(
                1.5f, 1.25f, 1f);
            string marker = string.Empty;

            if (state.RewardHighlighted)
            {
                outlineColor = PuzzleUiTheme.DefaultReward;
                outlineDistance = ResponsiveOutlineDistance(3f, 2.5f, 2f);
                marker = "↔";
            }
            if (state.ValidCandidate)
            {
                outlineColor = PuzzleUiTheme.DefaultJump;
                outlineDistance = ResponsiveOutlineDistance(3f, 2.5f, 2f);
            }
            if (state.Selected)
            {
                outlineColor = PuzzleUiTheme.DefaultAccent;
                outlineDistance = ResponsiveOutlineDistance(4f, 3.5f, 3f);
                marker = state.SelectionOrder > 0
                    ? state.SelectionOrder.ToString()
                    : "●";
            }
            if (state.ExchangeCorrectionPreview)
            {
                outlineColor = PuzzleUiTheme.DefaultReward;
                outlineDistance = ResponsiveOutlineDistance(4f, 3.5f, 3f);
                marker = "↔";
            }
            if (state.JumpCandidate)
            {
                outlineColor = PuzzleUiTheme.DefaultJump;
                outlineDistance = ResponsiveOutlineDistance(4f, 3.5f, 3f);
                marker = "↑";
            }
            if (state.JumpSelected)
            {
                outlineColor = PuzzleUiTheme.DefaultJumpActive;
                outlineDistance = ResponsiveOutlineDistance(5f, 4.5f, 4f);
                marker = "↑ ●";
            }

            if (backgroundImage != null && !isEmpty)
            {
                if (state.JumpSelected)
                {
                    backgroundImage.color = Color.Lerp(
                        normalColor, PuzzleUiTheme.DefaultJump, 0.18f);
                }
                else if (state.JumpCandidate)
                {
                    backgroundImage.color = Color.Lerp(
                        normalColor, PuzzleUiTheme.DefaultJump, 0.08f);
                }
            }
            if (tileHighlightImage != null)
            {
                Color highlightColor = PuzzleUiTheme.DefaultTileHighlight;
                if (state.JumpSelected)
                {
                    highlightColor = PuzzleUiTheme.DefaultJump;
                    highlightColor.a = 0.42f;
                }
                else if (state.JumpCandidate)
                {
                    highlightColor = PuzzleUiTheme.DefaultJump;
                    highlightColor.a = 0.24f;
                }
                tileHighlightImage.color = highlightColor;
            }

            if (stateOutline != null)
            {
                stateOutline.enabled = !isEmpty;
                stateOutline.effectColor = outlineColor;
                stateOutline.effectDistance = outlineDistance;
                stateOutline.useGraphicAlpha = false;
            }
            if (stateMarkerText != null)
            {
                stateMarkerText.gameObject.SetActive(
                    !isEmpty && !string.IsNullOrEmpty(marker));
                stateMarkerText.text = marker;
                stateMarkerText.color = outlineColor;
            }
            if (undoLockOutline != null)
            {
                undoLockOutline.enabled =
                    !isEmpty && state.ImmediateUndoBlocked;
                undoLockOutline.effectColor = PuzzleUiTheme.DefaultWarning;
                undoLockOutline.effectDistance = ResponsiveOutlineDistance(
                    7f, 6f, 5f);
                undoLockOutline.useGraphicAlpha = false;
            }
            if (undoLockMarkerText != null)
            {
                undoLockMarkerText.gameObject.SetActive(
                    !isEmpty && state.ImmediateUndoBlocked);
                undoLockMarkerText.text =
                    state.ImmediateUndoBlocked ? "⊘" : string.Empty;
                undoLockMarkerText.color = PuzzleUiTheme.DefaultWarning;
            }
        }

        private static void ConfigureStateMarker(Text marker, int gridSize)
        {
            if (marker == null) return;
            marker.resizeTextForBestFit = true;
            marker.resizeTextMinSize = gridSize == 3
                ? 18
                : gridSize == 4 ? 16 : 14;
            marker.resizeTextMaxSize = gridSize == 3
                ? 28
                : gridSize == 4 ? 22 : 17;
        }

        private Vector2 ResponsiveOutlineDistance(
            float size3x3,
            float size4x4,
            float size5x5)
        {
            float size = configuredGridSize == 3
                ? size3x3
                : configuredGridSize == 4 ? size4x4 : size5x5;
            return new Vector2(size, -size);
        }

        private void StartFeedback(IEnumerator routine)
        {
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                RestoreTransform();
                return;
            }
            if (feedbackCoroutine != null)
            {
                StopCoroutine(feedbackCoroutine);
            }
            feedbackCoroutine = StartCoroutine(routine);
        }

        private void StartNumberFade(int value, bool reveal)
        {
            StopNumberFade();
            numberFadeCoroutine = StartCoroutine(
                FadeNumberVisibility(value, reveal));
        }

        private void StopNumberFade()
        {
            if (numberFadeCoroutine != null)
            {
                StopCoroutine(numberFadeCoroutine);
                numberFadeCoroutine = null;
            }
            if (numberText != null)
            {
                Color color = numberText.color;
                color.a = normalTextColor.a;
                numberText.color = color;
            }
        }

        private IEnumerator FadeNumberVisibility(int value, bool reveal)
        {
            numberText.text = value.ToString();
            float startAlpha = reveal ? 0f : normalTextColor.a;
            float endAlpha = reveal ? normalTextColor.a : 0f;
            float elapsed = 0f;
            const float duration = 0.14f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                Color color = normalTextColor;
                color.a = Mathf.Lerp(startAlpha, endAlpha, progress);
                numberText.color = color;
                yield return null;
            }
            numberText.text = reveal ? value.ToString() : string.Empty;
            numberText.color = normalTextColor;
            numberFadeCoroutine = null;
        }

        private void StartRewardGloss()
        {
            if (tileHighlightImage == null
                || !Application.isPlaying
                || !isActiveAndEnabled)
            {
                return;
            }
            if (rewardGlossCoroutine != null)
            {
                StopCoroutine(rewardGlossCoroutine);
            }
            rewardGlossCoroutine = StartCoroutine(RewardGloss());
        }

        private IEnumerator RewardGloss()
        {
            Color baseColor = PuzzleUiTheme.DefaultTileHighlight;
            float elapsed = 0f;
            const float duration = 0.34f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(progress * Mathf.PI);
                Color color = Color.Lerp(
                    baseColor, PuzzleUiTheme.DefaultReward, pulse * 0.72f);
                color.a = Mathf.Lerp(baseColor.a, 0.92f, pulse);
                tileHighlightImage.color = color;
                yield return null;
            }
            tileHighlightImage.color = baseColor;
            rewardGlossCoroutine = null;
        }

        private IEnumerator SettleFeedback()
        {
            transform.localRotation = Quaternion.identity;
            transform.localScale = new Vector3(0.95f, 0.95f, 1f);
            float elapsed = 0f;
            const float duration = 0.12f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(
                    new Vector3(0.95f, 0.95f, 1f),
                    Vector3.one,
                    progress * progress * (3f - 2f * progress));
                yield return null;
            }
            feedbackCoroutine = null;
            RestoreTransform();
        }

        private IEnumerator InvalidFeedback()
        {
            transform.localScale = Vector3.one;
            float elapsed = 0f;
            const float duration = 0.14f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float angle = Mathf.Sin(progress * Mathf.PI * 4f)
                              * (1f - progress) * 2.5f;
                transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            feedbackCoroutine = null;
            RestoreTransform();
        }

        private void RestoreTransform()
        {
            transform.localScale = Vector3.one;
            transform.localRotation = Quaternion.identity;
        }
    }
}

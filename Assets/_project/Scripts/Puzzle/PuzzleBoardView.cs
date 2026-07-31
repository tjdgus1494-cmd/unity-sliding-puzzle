using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace TilePuzzle
{
    /// <summary>Board presentation only. Movement rules belong to PuzzleBoardModel.</summary>
    public sealed class PuzzleBoardView : MonoBehaviour
    {
        [SerializeField] private RectTransform boardPanel;
        [SerializeField] private GridLayoutGroup gridLayout;
        [SerializeField] private TileView tilePrefab;
        [FormerlySerializedAs("boardSize")]
        [SerializeField, Min(1f)] private float maximumBoardPixelSize = 780f;
        [SerializeField] private float padding = 24f;
        [SerializeField] private float spacing = 14f;

        private readonly List<TileView> tiles = new List<TileView>();
        private int gridSize;
        private Vector2 lastAvailableAreaSize = new Vector2(float.NaN, float.NaN);
        private bool layoutInitialized;
        private bool configuringLayout;
        private Coroutine rotationAnimation;
        private int[] renderedValues = Array.Empty<int>();
        private int[] renderedLogicalIndices = Array.Empty<int>();
        private TilePresentationState[] renderedStates =
            Array.Empty<TilePresentationState>();
        private bool[] renderedCells = Array.Empty<bool>();

        public event Action<int> TileClicked;
        public int LayoutRevision { get; private set; }
        public int VisualUpdateCount { get; private set; }
        public int SpawnedTileCount => tiles.Count;
        public bool IsAnimating => rotationAnimation != null;
        public Vector2 LastAvailableAreaSize => lastAvailableAreaSize;

        public bool Initialize(int requestedGridSize)
        {
            if (!StageConfig.IsSupportedGridSize(requestedGridSize))
            {
                Debug.LogWarning(
                    $"PuzzleBoardView requires a {StageConfig.MinimumGridSize}x{StageConfig.MinimumGridSize} "
                    + $"to {StageConfig.MaximumGridSize}x{StageConfig.MaximumGridSize} product grid.");
                return false;
            }

            if (boardPanel == null || gridLayout == null || tilePrefab == null)
            {
                Debug.LogError("PuzzleBoardView is missing a serialized reference.");
                return false;
            }

            gridSize = requestedGridSize;
            ResetVisualRotation();
            Canvas.ForceUpdateCanvases();
            boardPanel.ForceUpdateRectTransforms();
            if (!ConfigureLayout())
            {
                layoutInitialized = false;
                return false;
            }
            EnsureTileCount(PuzzleGridDimensions.GetCellCount(gridSize));
            InvalidateRenderingCache();
            layoutInitialized = true;
            return true;
        }

        public void Refresh(IReadOnlyList<int> board, bool inputEnabled)
        {
            int requiredCount = PuzzleGridDimensions.GetCellCount(gridSize);
            if (board == null || board.Count != requiredCount || tiles.Count < requiredCount)
            {
                Debug.LogError("PuzzleBoardView received invalid board data.");
                return;
            }

            EnsureRenderingCache(requiredCount);
            TilePresentationState state = TilePresentationState.Normal(inputEnabled);
            for (int index = 0; index < board.Count; index++)
            {
                ApplyCell(index, index, board[index], state);
            }
        }

        public void RefreshPresentation(
            IReadOnlyList<int> board,
            IReadOnlyList<TilePresentationState> presentation)
        {
            RefreshPresentation(board, presentation, 0);
        }

        public void RefreshPresentation(
            IReadOnlyList<int> board,
            IReadOnlyList<TilePresentationState> presentation,
            int clockwiseQuarterTurns)
        {
            int requiredCount = PuzzleGridDimensions.GetCellCount(gridSize);
            if (board == null || presentation == null
                || board.Count != requiredCount
                || presentation.Count != requiredCount
                || tiles.Count < requiredCount)
            {
                Debug.LogError("PuzzleBoardView received invalid presentation data.");
                return;
            }

            EnsureRenderingCache(requiredCount);
            for (int logicalIndex = 0; logicalIndex < requiredCount; logicalIndex++)
            {
                int displayIndex = BoardDisplayMapper.LogicalToDisplay(
                    logicalIndex, gridSize, clockwiseQuarterTurns);
                ApplyCell(
                    displayIndex,
                    logicalIndex,
                    board[logicalIndex],
                    presentation[logicalIndex]);
            }
        }

        public void AnimateClockwiseQuarterTurn(float duration)
        {
            AnimateQuarterTurn(duration, true);
        }

        public void AnimateQuarterTurn(float duration, bool clockwise)
        {
            if (boardPanel == null)
            {
                return;
            }
            if (rotationAnimation != null)
            {
                StopCoroutine(rotationAnimation);
            }
            rotationAnimation = StartCoroutine(RotateBoard(duration, clockwise));
        }

        public void DisableInput()
        {
            for (int index = 0; index < tiles.Count; index++)
            {
                if (tiles[index] != null && tiles[index].gameObject.activeSelf)
                {
                    tiles[index].DisableInput();
                }
            }
            InvalidateRenderingCache();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (!isActiveAndEnabled || !layoutInitialized || configuringLayout)
            {
                return;
            }

            Vector2 currentAvailableSize = GetAvailableAreaSize();
            if (Approximately(currentAvailableSize, lastAvailableAreaSize))
            {
                return;
            }

            ConfigureLayout();
        }

        private bool ConfigureLayout()
        {
            if (configuringLayout)
            {
                return true;
            }

            configuringLayout = true;
            try
            {
                float panelSize = ResolveBoardPixelSize();
                float safePadding = Mathf.Max(0f, padding);
                float safeSpacing = Mathf.Max(0f, spacing);
                int roundedPadding = Mathf.RoundToInt(safePadding);
                float available = panelSize - (roundedPadding * 2f)
                                            - (safeSpacing * (gridSize - 1));
                if (available <= 0f)
                {
                    Debug.LogError("PuzzleBoardView has no usable space for its tile layout.");
                    return false;
                }

                boardPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, panelSize);
                boardPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panelSize);
                float cellSize = available / gridSize;
                gridLayout.padding = new RectOffset(
                    roundedPadding, roundedPadding, roundedPadding, roundedPadding);
                gridLayout.spacing = new Vector2(safeSpacing, safeSpacing);
                gridLayout.cellSize = new Vector2(cellSize, cellSize);
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = gridSize;
                gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
                gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
                gridLayout.childAlignment = TextAnchor.MiddleCenter;
                lastAvailableAreaSize = GetAvailableAreaSize();
                LayoutRevision++;
                return true;
            }
            finally
            {
                configuringLayout = false;
            }
        }

        private float ResolveBoardPixelSize()
        {
            float resolvedSize = Mathf.Max(1f, maximumBoardPixelSize);
            Vector2 availableSize = GetAvailableAreaSize();
            if (availableSize.x > 0f)
            {
                resolvedSize = Mathf.Min(resolvedSize, availableSize.x);
            }
            if (availableSize.y > 0f)
            {
                resolvedSize = Mathf.Min(resolvedSize, availableSize.y);
            }
            return Mathf.Max(1f, resolvedSize);
        }

        private Vector2 GetAvailableAreaSize()
        {
            RectTransform availableArea = boardPanel != null
                ? boardPanel.parent as RectTransform
                : null;
            return availableArea != null
                ? availableArea.rect.size
                : new Vector2(maximumBoardPixelSize, maximumBoardPixelSize);
        }

        private static bool Approximately(Vector2 first, Vector2 second)
        {
            return Mathf.Abs(first.x - second.x) < 0.01f
                   && Mathf.Abs(first.y - second.y) < 0.01f;
        }

        private void EnsureTileCount(int requiredCount)
        {
            while (tiles.Count < requiredCount)
            {
                TileView tile = Instantiate(tilePrefab, boardPanel);
                tile.Initialize(tiles.Count);
                tile.Clicked += HandleTileClicked;
                tiles.Add(tile);
            }

            for (int index = 0; index < tiles.Count; index++)
            {
                TileView tile = tiles[index];
                bool isRequired = index < requiredCount;
                tile.gameObject.SetActive(isRequired);
                if (isRequired)
                {
                    tile.Initialize(index);
                    tile.ConfigureForGridSize(gridSize);
                }
            }
        }

        private void EnsureRenderingCache(int requiredCount)
        {
            if (renderedValues.Length == requiredCount)
            {
                return;
            }

            renderedValues = new int[requiredCount];
            renderedLogicalIndices = new int[requiredCount];
            renderedStates = new TilePresentationState[requiredCount];
            renderedCells = new bool[requiredCount];
        }

        private void ApplyCell(
            int displayIndex,
            int logicalIndex,
            int value,
            TilePresentationState state)
        {
            if (renderedCells[displayIndex]
                && renderedValues[displayIndex] == value
                && renderedLogicalIndices[displayIndex] == logicalIndex
                && renderedStates[displayIndex] == state)
            {
                return;
            }

            TileView tile = tiles[displayIndex];
            tile.Initialize(logicalIndex);
            tile.SetPresentation(value, state);
            renderedCells[displayIndex] = true;
            renderedValues[displayIndex] = value;
            renderedLogicalIndices[displayIndex] = logicalIndex;
            renderedStates[displayIndex] = state;
            VisualUpdateCount++;
        }

        private void InvalidateRenderingCache()
        {
            if (renderedCells.Length > 0)
            {
                Array.Clear(renderedCells, 0, renderedCells.Length);
            }
        }

        private void HandleTileClicked(int index)
        {
            TileClicked?.Invoke(index);
        }

        public void PlayMoveFeedback(int logicalIndex)
        {
            FindRenderedTile(logicalIndex)?.PlayMoveFeedback();
        }

        public void PlayInvalidFeedback(int logicalIndex)
        {
            FindRenderedTile(logicalIndex)?.PlayInvalidFeedback();
        }

        private TileView FindRenderedTile(int logicalIndex)
        {
            for (int displayIndex = 0;
                 displayIndex < renderedLogicalIndices.Length
                 && displayIndex < tiles.Count;
                 displayIndex++)
            {
                if (renderedCells[displayIndex]
                    && renderedLogicalIndices[displayIndex] == logicalIndex)
                {
                    return tiles[displayIndex];
                }
            }
            return null;
        }

        private IEnumerator RotateBoard(float duration, bool clockwise)
        {
            float safeDuration = Mathf.Max(0f, duration);
            if (safeDuration <= 0f)
            {
                boardPanel.localRotation = Quaternion.identity;
                rotationAnimation = null;
                yield break;
            }

            float elapsed = 0f;
            float targetAngle = clockwise ? -90f : 90f;
            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / safeDuration);
                float eased = progress * progress * (3f - 2f * progress);
                boardPanel.localRotation = Quaternion.Euler(
                    0f, 0f, targetAngle * eased);
                yield return null;
            }

            boardPanel.localRotation = Quaternion.identity;
            rotationAnimation = null;
        }

        private void ResetVisualRotation()
        {
            if (rotationAnimation != null)
            {
                StopCoroutine(rotationAnimation);
                rotationAnimation = null;
            }
            if (boardPanel != null)
            {
                boardPanel.localRotation = Quaternion.identity;
            }
        }
    }
}

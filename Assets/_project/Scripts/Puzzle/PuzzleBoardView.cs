using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TilePuzzle
{
    /// <summary>Board presentation only. Movement rules belong to PuzzleBoardModel.</summary>
    public sealed class PuzzleBoardView : MonoBehaviour
    {
        [SerializeField] private RectTransform boardPanel;
        [SerializeField] private GridLayoutGroup gridLayout;
        [SerializeField] private TileView tilePrefab;
        [SerializeField] private float boardSize = 780f;
        [SerializeField] private float padding = 24f;
        [SerializeField] private float spacing = 14f;

        private readonly List<TileView> tiles = new List<TileView>();
        private int gridSize;

        public event Action<int> TileClicked;

        public bool Initialize(int requestedGridSize)
        {
            if (requestedGridSize < 2 || boardPanel == null || gridLayout == null || tilePrefab == null)
            {
                Debug.LogError("PuzzleBoardView is missing a serialized reference.");
                return false;
            }

            gridSize = requestedGridSize;
            ConfigureLayout();
            EnsureTileCount(gridSize * gridSize);
            return true;
        }

        public void Refresh(IReadOnlyList<int> board, bool inputEnabled)
        {
            int requiredCount = gridSize * gridSize;
            if (board == null || board.Count != requiredCount || tiles.Count < requiredCount)
            {
                Debug.LogError("PuzzleBoardView received invalid board data.");
                return;
            }

            for (int index = 0; index < board.Count; index++)
            {
                tiles[index].SetValue(board[index], inputEnabled);
            }
        }

        private void ConfigureLayout()
        {
            boardPanel.sizeDelta = new Vector2(boardSize, boardSize);
            float available = boardSize - (padding * 2f) - (spacing * (gridSize - 1));
            float cellSize = available / gridSize;
            int roundedPadding = Mathf.RoundToInt(padding);
            gridLayout.padding = new RectOffset(
                roundedPadding, roundedPadding, roundedPadding, roundedPadding);
            gridLayout.spacing = new Vector2(spacing, spacing);
            gridLayout.cellSize = new Vector2(cellSize, cellSize);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = gridSize;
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
                }
            }
        }

        private void HandleTileClicked(int index)
        {
            TileClicked?.Invoke(index);
        }
    }
}

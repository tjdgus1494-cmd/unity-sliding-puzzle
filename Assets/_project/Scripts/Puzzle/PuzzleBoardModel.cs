using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    /// <summary>
    /// Pure sliding-puzzle state and movement model for any square grid of size 2 or greater.
    /// Product limits such as the current game's 3x3-to-5x5 range belong to application/UI code.
    /// </summary>
    public sealed class PuzzleBoardModel
    {
        private int[] tiles = Array.Empty<int>();

        public int GridSize { get; private set; }
        public int CellCount => tiles.Length;
        public int EmptyIndex { get; private set; } = -1;
        public IReadOnlyList<int> Tiles => tiles;

        public void Load(int gridSize, int[] source)
        {
            int expectedCount = PuzzleGridDimensions.GetCellCount(gridSize);
            if (source == null || source.Length != expectedCount)
            {
                throw new ArgumentException("Board data does not match the grid size.", nameof(source));
            }

            bool[] seenValues = new bool[expectedCount];
            int emptyIndex = -1;
            for (int index = 0; index < source.Length; index++)
            {
                int value = source[index];
                if (value < 0 || value >= expectedCount || seenValues[value])
                {
                    throw new ArgumentException(
                        "Board data must contain each value exactly once.", nameof(source));
                }

                seenValues[value] = true;
                if (value == 0)
                {
                    emptyIndex = index;
                }
            }

            GridSize = gridSize;
            tiles = new int[expectedCount];
            Array.Copy(source, tiles, expectedCount);
            EmptyIndex = emptyIndex;

            if (EmptyIndex < 0)
            {
                throw new ArgumentException("Board data must contain one empty cell.", nameof(source));
            }
        }

        public bool TryMove(int tileIndex)
        {
            if (!IsAdjacentToEmpty(tileIndex))
            {
                return false;
            }

            tiles[EmptyIndex] = tiles[tileIndex];
            tiles[tileIndex] = 0;
            EmptyIndex = tileIndex;
            return true;
        }

        public bool IsAdjacentToEmpty(int tileIndex)
        {
            if (tileIndex < 0 || tileIndex >= CellCount || tileIndex == EmptyIndex)
            {
                return false;
            }

            int row = tileIndex / GridSize;
            int column = tileIndex % GridSize;
            int emptyRow = EmptyIndex / GridSize;
            int emptyColumn = EmptyIndex % GridSize;
            return Math.Abs(row - emptyRow) + Math.Abs(column - emptyColumn) == 1;
        }

        public bool IsSolved()
        {
            if (GridSize < 2 || CellCount != GridSize * GridSize)
            {
                return false;
            }

            for (int index = 0; index < CellCount; index++)
            {
                int expectedValue = index == CellCount - 1 ? 0 : index + 1;
                if (tiles[index] != expectedValue)
                {
                    return false;
                }
            }

            return true;
        }

        public int[] CopyTiles()
        {
            int[] copy = new int[CellCount];
            Array.Copy(tiles, copy, CellCount);
            return copy;
        }
    }
}

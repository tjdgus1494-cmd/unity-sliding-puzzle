using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    /// <summary>Pure puzzle state and movement rules with no Unity UI dependency.</summary>
    public sealed class PuzzleBoardModel
    {
        private int[] tiles = Array.Empty<int>();

        public int GridSize { get; private set; }
        public int CellCount => tiles.Length;
        public int EmptyIndex { get; private set; } = -1;
        public IReadOnlyList<int> Tiles => tiles;

        public void Load(int gridSize, int[] source)
        {
            if (gridSize < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(gridSize));
            }

            int expectedCount = gridSize * gridSize;
            if (source == null || source.Length != expectedCount)
            {
                throw new ArgumentException("Board data does not match the grid size.", nameof(source));
            }

            GridSize = gridSize;
            tiles = new int[expectedCount];
            Array.Copy(source, tiles, expectedCount);
            EmptyIndex = Array.IndexOf(tiles, 0);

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
            for (int index = 0; index < CellCount - 1; index++)
            {
                if (tiles[index] != index + 1)
                {
                    return false;
                }
            }

            return CellCount > 0 && tiles[CellCount - 1] == 0;
        }

        public int[] CopyTiles()
        {
            int[] copy = new int[CellCount];
            Array.Copy(tiles, copy, CellCount);
            return copy;
        }
    }
}

using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    /// <summary>General N x N solvability rules for the goal [1..N²-1, 0].</summary>
    public static class PuzzleSolvability
    {
        public static bool IsSolvable(IReadOnlyList<int> board, int gridSize)
        {
            if (!IsValidBoard(board, gridSize, out int emptyIndex))
            {
                return false;
            }

            int count = board.Count;
            int inversions = 0;
            for (int first = 0; first < count; first++)
            {
                if (board[first] == 0) continue;
                for (int second = first + 1; second < count; second++)
                {
                    if (board[second] != 0 && board[first] > board[second])
                    {
                        inversions++;
                    }
                }
            }

            if ((gridSize & 1) == 1)
            {
                return (inversions & 1) == 0;
            }

            int emptyRowFromBottom = gridSize - (emptyIndex / gridSize);
            return ((inversions + emptyRowFromBottom) & 1) == 1;
        }

        public static bool IsValidBoard(IReadOnlyList<int> board, int gridSize)
        {
            return IsValidBoard(board, gridSize, out _);
        }

        private static bool IsValidBoard(
            IReadOnlyList<int> board,
            int gridSize,
            out int emptyIndex)
        {
            emptyIndex = -1;
            int count;
            try
            {
                count = PuzzleGridDimensions.GetCellCount(gridSize);
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }

            if (board == null || board.Count != count)
            {
                return false;
            }

            var seen = new bool[count];
            for (int index = 0; index < count; index++)
            {
                int value = board[index];
                if (value < 0 || value >= count || seen[value])
                {
                    return false;
                }
                seen[value] = true;
                if (value == 0) emptyIndex = index;
            }
            return emptyIndex >= 0;
        }
    }
}

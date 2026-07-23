using System;

namespace TilePuzzle
{
    /// <summary>
    /// Creates solvable square puzzles of logical size 2 or greater using only legal moves.
    /// Product limits such as the current game's 3x3-to-5x5 range belong to application/UI code.
    /// </summary>
    public sealed class PuzzleGenerator
    {
        private readonly Random random = new Random();

        public int[] Generate(int gridSize, int requestedMoves)
        {
            int cellCount = PuzzleGridDimensions.GetCellCount(gridSize);
            int[] board = CreateSolved(gridSize);
            int emptyIndex = cellCount - 1;
            int previousEmptyIndex = -1;
            int[] candidates = new int[4];
            int moveCount = Math.Max(10, requestedMoves);

            for (int move = 0; move < moveCount; move++)
            {
                int candidateCount = CollectCandidates(
                    gridSize, emptyIndex, previousEmptyIndex, candidates);
                int tileIndex = candidates[random.Next(candidateCount)];
                Swap(board, emptyIndex, tileIndex);
                previousEmptyIndex = emptyIndex;
                emptyIndex = tileIndex;
            }

            if (IsSolved(board))
            {
                int tileIndex = CollectCandidates(gridSize, emptyIndex, -1, candidates) > 0
                    ? candidates[0]
                    : emptyIndex - 1;
                Swap(board, emptyIndex, tileIndex);
            }

            return board;
        }

        public static int[] CreateSolved(int gridSize)
        {
            int[] board = new int[PuzzleGridDimensions.GetCellCount(gridSize)];
            for (int index = 0; index < board.Length - 1; index++)
            {
                board[index] = index + 1;
            }
            return board;
        }

        private static int CollectCandidates(
            int gridSize, int emptyIndex, int excludedIndex, int[] candidates)
        {
            int count = 0;
            int row = emptyIndex / gridSize;
            int column = emptyIndex % gridSize;
            Add(row > 0 ? emptyIndex - gridSize : -1, excludedIndex, candidates, ref count);
            Add(row < gridSize - 1 ? emptyIndex + gridSize : -1, excludedIndex, candidates, ref count);
            Add(column > 0 ? emptyIndex - 1 : -1, excludedIndex, candidates, ref count);
            Add(column < gridSize - 1 ? emptyIndex + 1 : -1, excludedIndex, candidates, ref count);
            return count;
        }

        private static void Add(int index, int excludedIndex, int[] candidates, ref int count)
        {
            if (index < 0 || index == excludedIndex)
            {
                return;
            }
            candidates[count++] = index;
        }

        private static bool IsSolved(int[] board)
        {
            if (board == null || board.Length == 0)
            {
                return false;
            }

            for (int index = 0; index < board.Length - 1; index++)
            {
                if (board[index] != index + 1)
                {
                    return false;
                }
            }
            return board[board.Length - 1] == 0;
        }

        private static void Swap(int[] board, int first, int second)
        {
            int value = board[first];
            board[first] = board[second];
            board[second] = value;
        }
    }
}

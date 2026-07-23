using System;

namespace TilePuzzle
{
    /// <summary>Pure dimension rules shared by puzzle-domain classes.</summary>
    public static class PuzzleGridDimensions
    {
        public const int MinimumLogicalGridSize = 2;

        public static int GetCellCount(int gridSize)
        {
            if (gridSize < MinimumLogicalGridSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(gridSize), gridSize,
                    "A sliding puzzle requires a grid size of at least 2.");
            }

            return checked(gridSize * gridSize);
        }
    }
}

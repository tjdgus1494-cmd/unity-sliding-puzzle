using System;

namespace TilePuzzle
{
    /// <summary>Maps logical cells to visual grid slots for clockwise quarter turns.</summary>
    public static class BoardDisplayMapper
    {
        public static int NormalizeQuarterTurns(int quarterTurns)
        {
            int normalized = quarterTurns % 4;
            return normalized < 0 ? normalized + 4 : normalized;
        }

        public static int LogicalToDisplay(int logicalIndex, int gridSize, int quarterTurns)
        {
            int count = PuzzleGridDimensions.GetCellCount(gridSize);
            if (logicalIndex < 0 || logicalIndex >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(logicalIndex));
            }

            int row = logicalIndex / gridSize;
            int column = logicalIndex % gridSize;
            switch (NormalizeQuarterTurns(quarterTurns))
            {
                case 1: return column * gridSize + (gridSize - 1 - row);
                case 2: return (gridSize - 1 - row) * gridSize + (gridSize - 1 - column);
                case 3: return (gridSize - 1 - column) * gridSize + row;
                default: return logicalIndex;
            }
        }

        public static int DisplayToLogical(int displayIndex, int gridSize, int quarterTurns)
        {
            return LogicalToDisplay(
                displayIndex, gridSize, 4 - NormalizeQuarterTurns(quarterTurns));
        }
    }
}

using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    /// <summary>Builds hard-mode visuals from logical state without mutating the board.</summary>
    public static class HardModePresentationBuilder
    {
        public static TilePresentationState[] Build(
            IReadOnlyList<int> board,
            int gridSize,
            int emptyIndex,
            HardModeRuntime runtime,
            bool inputEnabled)
        {
            return Build(
                board, gridSize, emptyIndex, runtime, inputEnabled,
                false, null, null, null, false);
        }

        public static TilePresentationState[] Build(
            IReadOnlyList<int> board,
            int gridSize,
            int emptyIndex,
            HardModeRuntime runtime,
            bool inputEnabled,
            bool specialSelectionActive,
            ICollection<int> selectedTileValues,
            ICollection<int> correctionPreviewValues,
            ICollection<int> validLogicalCandidates,
            bool restrictInputToCandidates,
            int firstSelectedValue = 0,
            int secondSelectedValue = 0,
            bool jumpSelectionActive = false)
        {
            int cellCount = PuzzleGridDimensions.GetCellCount(gridSize);
            if (board == null || board.Count != cellCount)
            {
                throw new ArgumentException("Board data does not match the grid size.", nameof(board));
            }
            if (runtime == null)
            {
                throw new ArgumentNullException(nameof(runtime));
            }

            var result = new TilePresentationState[cellCount];
            int emptyRow = emptyIndex / gridSize;
            int emptyColumn = emptyIndex % gridSize;
            bool revealAll = runtime.IsFullBoardRevealActive || specialSelectionActive;

            for (int logicalIndex = 0; logicalIndex < cellCount; logicalIndex++)
            {
                int value = board[logicalIndex];
                if (value == 0)
                {
                    result[logicalIndex] = new TilePresentationState(
                        false, false, false);
                    continue;
                }

                int row = logicalIndex / gridSize;
                int column = logicalIndex % gridSize;
                bool insideFog = !runtime.FogEnabled
                                 || (Math.Abs(row - emptyRow) <= runtime.VisibleRadius
                                     && Math.Abs(column - emptyColumn) <= runtime.VisibleRadius);
                bool blindHidden = runtime.IsBlindValue(value)
                                   && !runtime.IsBlindValueTemporarilyRevealed(value);
                bool showNumber = revealAll || (insideFog && !blindHidden);
                bool dimmed = !revealAll && !insideFog;
                bool selected = selectedTileValues != null
                                && selectedTileValues.Contains(value);
                bool validCandidate = validLogicalCandidates != null
                                      && validLogicalCandidates.Contains(logicalIndex);
                bool correctionPreview = correctionPreviewValues != null
                                         && correctionPreviewValues.Contains(value);
                int selectionOrder = value == firstSelectedValue
                    ? 1
                    : value == secondSelectedValue ? 2 : 0;
                bool tileInputEnabled = inputEnabled
                                        && (!restrictInputToCandidates || validCandidate);
                result[logicalIndex] = new TilePresentationState(
                    showNumber,
                    dimmed,
                    tileInputEnabled,
                    value == runtime.RewardTileValue && !runtime.RewardGranted,
                    selected,
                    validCandidate,
                    (runtime.SelectedRules & HardRuleModifier.ImmediateUndoLock) != 0
                    && value == runtime.ImmediateUndoBlockedTileValue,
                    correctionPreview,
                    selectionOrder,
                    jumpSelectionActive && validCandidate,
                    jumpSelectionActive && selected);
            }

            return result;
        }
    }
}

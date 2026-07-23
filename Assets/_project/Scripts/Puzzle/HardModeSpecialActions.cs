using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    public readonly struct NumberExchangeResult
    {
        public NumberExchangeResult(int[] board, int correctionFirst, int correctionSecond)
        {
            Board = board;
            CorrectionFirst = correctionFirst;
            CorrectionSecond = correctionSecond;
        }

        public int[] Board { get; }
        public int CorrectionFirst { get; }
        public int CorrectionSecond { get; }
        public bool UsedCorrection => CorrectionFirst > 0 && CorrectionSecond > 0;
    }

    /// <summary>Atomic, solvability-preserving hard-mode board mutations.</summary>
    public static class HardModeSpecialActions
    {
        public static List<int> GetSolvableJumpCandidates(
            IReadOnlyList<int> board,
            int gridSize,
            bool requireProgressImprovement = true)
        {
            var result = new List<int>();
            if (!TryCopyValidBoard(board, gridSize, out int[] source, out int emptyIndex))
            {
                return result;
            }
            int[] original = (int[])source.Clone();

            for (int index = 0; index < source.Length; index++)
            {
                if (source[index] == 0)
                {
                    continue;
                }

                Swap(source, index, emptyIndex);
                bool valid = PuzzleSolvability.IsSolvable(source, gridSize)
                             && (!requireProgressImprovement
                                 || ImprovesProgress(original, source, gridSize));
                Swap(source, index, emptyIndex);
                if (valid) result.Add(index);
            }
            return result;
        }

        public static bool TryApplyJump(
            IReadOnlyList<int> board,
            int gridSize,
            int selectedLogicalIndex,
            out int[] result,
            bool requireProgressImprovement = true)
        {
            result = null;
            if (!TryCopyValidBoard(board, gridSize, out int[] copy, out int emptyIndex)
                || selectedLogicalIndex < 0
                || selectedLogicalIndex >= copy.Length
                || copy[selectedLogicalIndex] == 0)
            {
                return false;
            }

            int[] source = (int[])copy.Clone();
            Swap(copy, selectedLogicalIndex, emptyIndex);
            if (!PuzzleSolvability.IsSolvable(copy, gridSize)
                || (requireProgressImprovement
                    && !ImprovesProgress(source, copy, gridSize)))
            {
                return false;
            }

            result = copy;
            return true;
        }

        public static bool TryExchangeValues(
            IReadOnlyList<int> board,
            int gridSize,
            int firstValue,
            int secondValue,
            int rewardTileValue,
            out NumberExchangeResult result,
            bool requireProgressImprovement = true)
        {
            result = default;
            if (firstValue <= 0 || secondValue <= 0 || firstValue == secondValue
                || !TryCopyValidBoard(board, gridSize, out int[] copy, out _))
            {
                return false;
            }

            int firstIndex = Array.IndexOf(copy, firstValue);
            int secondIndex = Array.IndexOf(copy, secondValue);
            if (firstIndex < 0 || secondIndex < 0)
            {
                return false;
            }

            int[] source = (int[])copy.Clone();
            Swap(copy, firstIndex, secondIndex);
            if (PuzzleSolvability.IsSolvable(copy, gridSize))
            {
                if (requireProgressImprovement
                    && !ImprovesProgress(source, copy, gridSize))
                {
                    return false;
                }
                result = new NumberExchangeResult(copy, 0, 0);
                return true;
            }

            int bestFirst = 0;
            int bestSecond = 0;
            int bestPenalty = int.MaxValue;
            int bestDistanceDelta = int.MaxValue;

            for (int valueA = 1; valueA < copy.Length; valueA++)
            {
                if (valueA == firstValue || valueA == secondValue) continue;
                for (int valueB = valueA + 1; valueB < copy.Length; valueB++)
                {
                    if (valueB == firstValue || valueB == secondValue) continue;
                    int indexA = Array.IndexOf(copy, valueA);
                    int indexB = Array.IndexOf(copy, valueB);
                    if (indexA < 0 || indexB < 0) continue;

                    int penalty = 0;
                    if (valueA == rewardTileValue || valueB == rewardTileValue) penalty += 10000;
                    if (indexA == valueA - 1) penalty += 100;
                    if (indexB == valueB - 1) penalty += 100;

                    int beforeDistance = Manhattan(valueA, indexA, gridSize)
                                         + Manhattan(valueB, indexB, gridSize);
                    int afterDistance = Manhattan(valueA, indexB, gridSize)
                                        + Manhattan(valueB, indexA, gridSize);
                    int distanceDelta = afterDistance - beforeDistance;

                    if (penalty < bestPenalty
                        || (penalty == bestPenalty && distanceDelta < bestDistanceDelta)
                        || (penalty == bestPenalty && distanceDelta == bestDistanceDelta
                            && (bestFirst == 0 || valueA < bestFirst
                                || (valueA == bestFirst && valueB < bestSecond))))
                    {
                        bestPenalty = penalty;
                        bestDistanceDelta = distanceDelta;
                        bestFirst = valueA;
                        bestSecond = valueB;
                    }
                }
            }

            if (bestFirst == 0)
            {
                return false;
            }

            Swap(copy, Array.IndexOf(copy, bestFirst), Array.IndexOf(copy, bestSecond));
            if (!PuzzleSolvability.IsSolvable(copy, gridSize))
            {
                return false;
            }
            if (requireProgressImprovement
                && !ImprovesProgress(source, copy, gridSize))
            {
                return false;
            }

            result = new NumberExchangeResult(copy, bestFirst, bestSecond);
            return true;
        }

        private static bool ImprovesProgress(
            IReadOnlyList<int> before,
            IReadOnlyList<int> after,
            int gridSize)
        {
            int beforeCorrect = 0;
            int afterCorrect = 0;
            int beforeDistance = 0;
            int afterDistance = 0;
            for (int index = 0; index < before.Count; index++)
            {
                int beforeValue = before[index];
                int afterValue = after[index];
                if (beforeValue > 0)
                {
                    if (beforeValue == index + 1) beforeCorrect++;
                    beforeDistance += Manhattan(beforeValue, index, gridSize);
                }
                if (afterValue > 0)
                {
                    if (afterValue == index + 1) afterCorrect++;
                    afterDistance += Manhattan(afterValue, index, gridSize);
                }
            }

            return afterCorrect > beforeCorrect
                   || (afterCorrect == beforeCorrect
                       && afterDistance < beforeDistance);
        }

        private static bool TryCopyValidBoard(
            IReadOnlyList<int> board,
            int gridSize,
            out int[] copy,
            out int emptyIndex)
        {
            copy = null;
            emptyIndex = -1;
            if (!PuzzleSolvability.IsSolvable(board, gridSize))
            {
                return false;
            }

            copy = new int[board.Count];
            for (int index = 0; index < board.Count; index++)
            {
                copy[index] = board[index];
                if (copy[index] == 0) emptyIndex = index;
            }
            return emptyIndex >= 0;
        }

        private static int Manhattan(int value, int index, int gridSize)
        {
            int goal = value - 1;
            return Math.Abs(index / gridSize - goal / gridSize)
                   + Math.Abs(index % gridSize - goal % gridSize);
        }

        private static void Swap(int[] board, int first, int second)
        {
            int value = board[first];
            board[first] = board[second];
            board[second] = value;
        }
    }
}

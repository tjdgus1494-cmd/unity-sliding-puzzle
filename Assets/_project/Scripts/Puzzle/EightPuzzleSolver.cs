using System.Collections.Generic;

namespace TilePuzzle
{
    public enum PuzzleHintStatus
    {
        Success,
        Solved,
        Unsupported,
        NoSolution
    }

    public readonly struct PuzzleHint
    {
        public PuzzleHint(PuzzleHintStatus status, int remainingMoves, int nextTile)
        {
            Status = status;
            RemainingMoves = remainingMoves;
            NextTile = nextTile;
        }

        public PuzzleHintStatus Status { get; }
        public bool HasSolution => Status == PuzzleHintStatus.Success
                                   || Status == PuzzleHintStatus.Solved;
        public int RemainingMoves { get; }
        public int NextTile { get; }
    }

    /// <summary>
    /// Finds an exact shortest path for a 3 x 3 sliding puzzle with A*.
    /// Manhattan distance is admissible, so the returned move count is optimal.
    /// </summary>
    public static class EightPuzzleSolver
    {
        private static readonly int[][] EmptyNeighbors =
        {
            new[] { 1, 3 },
            new[] { 0, 2, 4 },
            new[] { 1, 5 },
            new[] { 0, 4, 6 },
            new[] { 1, 3, 5, 7 },
            new[] { 2, 4, 8 },
            new[] { 3, 7 },
            new[] { 4, 6, 8 },
            new[] { 5, 7 }
        };

        private static readonly ulong GoalState = Encode(new[]
        {
            1, 2, 3,
            4, 5, 6,
            7, 8, 0
        });

        public static PuzzleHint GetOptimalHint(int[] board)
        {
            if (board == null || board.Length != 9)
            {
                return new PuzzleHint(PuzzleHintStatus.NoSolution, 0, 0);
            }

            ulong startState = Encode(board);
            if (startState == GoalState)
            {
                return new PuzzleHint(PuzzleHintStatus.Solved, 0, 0);
            }

            int emptyIndex = FindEmptyIndex(board);
            if (emptyIndex < 0)
            {
                return new PuzzleHint(PuzzleHintStatus.NoSolution, 0, 0);
            }

            MinHeap open = new MinHeap();
            Dictionary<ulong, int> bestCosts = new Dictionary<ulong, int>(4096);

            int startHeuristic = CalculateManhattanDistance(startState);
            open.Enqueue(new SearchNode(
                startState,
                emptyIndex,
                0,
                startHeuristic,
                0));
            bestCosts[startState] = 0;

            while (open.Count > 0)
            {
                SearchNode current = open.Dequeue();
                if (bestCosts.TryGetValue(current.State, out int knownCost) == false
                    || knownCost != current.MoveCost)
                {
                    continue;
                }

                if (current.State == GoalState)
                {
                    return new PuzzleHint(
                        PuzzleHintStatus.Success,
                        current.MoveCost,
                        current.FirstTile);
                }

                int[] neighbors = EmptyNeighbors[current.EmptyIndex];
                for (int index = 0; index < neighbors.Length; index++)
                {
                    int tileIndex = neighbors[index];
                    int movedTile = GetTile(current.State, tileIndex);
                    ulong nextState = SwapTiles(
                        current.State,
                        current.EmptyIndex,
                        tileIndex);

                    int nextMoveCost = current.MoveCost + 1;
                    if (bestCosts.TryGetValue(nextState, out int previousCost)
                        && previousCost <= nextMoveCost)
                    {
                        continue;
                    }

                    int firstTile = current.MoveCost == 0
                        ? movedTile
                        : current.FirstTile;

                    int heuristic = CalculateManhattanDistance(nextState);
                    bestCosts[nextState] = nextMoveCost;
                    open.Enqueue(new SearchNode(
                        nextState,
                        tileIndex,
                        nextMoveCost,
                        heuristic,
                        firstTile));
                }
            }

            return new PuzzleHint(PuzzleHintStatus.NoSolution, 0, 0);
        }

        private static ulong Encode(int[] board)
        {
            ulong state = 0;
            for (int index = 0; index < board.Length; index++)
            {
                state |= ((ulong)board[index] & 0xFUL) << (index * 4);
            }

            return state;
        }

        private static int FindEmptyIndex(int[] board)
        {
            for (int index = 0; index < board.Length; index++)
            {
                if (board[index] == 0)
                {
                    return index;
                }
            }

            return -1;
        }

        private static int GetTile(ulong state, int index)
        {
            return (int)((state >> (index * 4)) & 0xFUL);
        }

        private static ulong SwapTiles(ulong state, int firstIndex, int secondIndex)
        {
            int firstShift = firstIndex * 4;
            int secondShift = secondIndex * 4;
            ulong firstTile = (state >> firstShift) & 0xFUL;
            ulong secondTile = (state >> secondShift) & 0xFUL;
            ulong clearMask = ~((0xFUL << firstShift) | (0xFUL << secondShift));

            state &= clearMask;
            state |= firstTile << secondShift;
            state |= secondTile << firstShift;
            return state;
        }

        private static int CalculateManhattanDistance(ulong state)
        {
            int total = 0;
            for (int index = 0; index < 9; index++)
            {
                int tile = GetTile(state, index);
                if (tile == 0)
                {
                    continue;
                }

                int goalIndex = tile - 1;
                int row = index / 3;
                int column = index % 3;
                int goalRow = goalIndex / 3;
                int goalColumn = goalIndex % 3;

                total += System.Math.Abs(row - goalRow)
                         + System.Math.Abs(column - goalColumn);
            }

            return total;
        }

        private readonly struct SearchNode
        {
            public SearchNode(
                ulong state,
                int emptyIndex,
                int moveCost,
                int heuristic,
                int firstTile)
            {
                State = state;
                EmptyIndex = emptyIndex;
                MoveCost = moveCost;
                Heuristic = heuristic;
                FirstTile = firstTile;
            }

            public ulong State { get; }
            public int EmptyIndex { get; }
            public int MoveCost { get; }
            public int Heuristic { get; }
            public int FirstTile { get; }
            public int TotalCost => MoveCost + Heuristic;
        }

        private sealed class MinHeap
        {
            private readonly List<SearchNode> items = new List<SearchNode>(4096);

            public int Count => items.Count;

            public void Enqueue(SearchNode node)
            {
                items.Add(node);
                int index = items.Count - 1;

                while (index > 0)
                {
                    int parentIndex = (index - 1) / 2;
                    if (ComesBefore(items[parentIndex], items[index]))
                    {
                        break;
                    }

                    Swap(index, parentIndex);
                    index = parentIndex;
                }
            }

            public SearchNode Dequeue()
            {
                SearchNode root = items[0];
                int lastIndex = items.Count - 1;
                SearchNode last = items[lastIndex];
                items.RemoveAt(lastIndex);

                if (items.Count == 0)
                {
                    return root;
                }

                items[0] = last;
                int index = 0;

                while (true)
                {
                    int leftIndex = (index * 2) + 1;
                    if (leftIndex >= items.Count)
                    {
                        break;
                    }

                    int rightIndex = leftIndex + 1;
                    int bestChild = rightIndex < items.Count
                                    && ComesBefore(items[rightIndex], items[leftIndex])
                        ? rightIndex
                        : leftIndex;

                    if (ComesBefore(items[index], items[bestChild]))
                    {
                        break;
                    }

                    Swap(index, bestChild);
                    index = bestChild;
                }

                return root;
            }

            private static bool ComesBefore(SearchNode first, SearchNode second)
            {
                if (first.TotalCost != second.TotalCost)
                {
                    return first.TotalCost < second.TotalCost;
                }

                if (first.Heuristic != second.Heuristic)
                {
                    return first.Heuristic < second.Heuristic;
                }

                return first.State < second.State;
            }

            private void Swap(int firstIndex, int secondIndex)
            {
                SearchNode temp = items[firstIndex];
                items[firstIndex] = items[secondIndex];
                items[secondIndex] = temp;
            }
        }
    }
}

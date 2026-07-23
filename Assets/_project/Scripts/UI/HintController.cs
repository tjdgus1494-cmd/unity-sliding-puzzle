using UnityEngine;

namespace TilePuzzle
{
    public sealed class HintController : MonoBehaviour
    {
        public bool UsedAssist { get; private set; }

        public void ResetAssist()
        {
            UsedAssist = false;
        }

        public PuzzleHint RequestHint(int[] board, int gridSize)
        {
            if (gridSize != 3)
            {
                return new PuzzleHint(PuzzleHintStatus.Unsupported, 0, 0);
            }

            PuzzleHint hint = EightPuzzleSolver.GetOptimalHint(board);
            if (hint.Status == PuzzleHintStatus.Success
                || hint.Status == PuzzleHintStatus.Solved)
            {
                UsedAssist = true;
            }
            return hint;
        }
    }
}

#if UNITY_EDITOR
using UnityEngine;

namespace TilePuzzle.Editor
{
    public static class FullRegressionValidator
    {
        public static void ValidateFromCommandLine()
        {
            ProjectStructureValidator.ValidateFromCommandLine();
            HardModeImplementationValidator.ValidateFromCommandLine();
            HardRuleGuideValidator.ValidateFromCommandLine();
            PuzzleInputPerformanceValidator.ValidateFromCommandLine();
            BackendMigrationValidator.ValidateFromCommandLine();
            Debug.Log(
                "[FullRegressionValidator] PASS: project structure, Hard/Normal, "
                + "tutorial guide, UI input performance, and backend validators passed.");
        }
    }
}
#endif

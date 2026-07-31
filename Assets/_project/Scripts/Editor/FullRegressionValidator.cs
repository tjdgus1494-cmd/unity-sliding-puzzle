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
            UiVisualDesignValidator.ValidateFromCommandLine();
            BackendMigrationValidator.ValidateFromCommandLine();
            Debug.Log("[FullRegressionValidator] PASS: all project validators passed.");
        }
    }
}
#endif

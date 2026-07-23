using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace TilePuzzle
{
    [Serializable]
    public sealed class StageConfig
    {
        public const int MinimumGridSize = 3;
        public const int MaximumGridSize = 5;

        [SerializeField] private int stageNumber = StageCatalog.StageOneNumber;
        [Range(MinimumGridSize, MaximumGridSize)]
        [SerializeField] private int gridSize = StageCatalog.StageOneGridSize;
        [FormerlySerializedAs("minimumMoveCount")]
        [SerializeField] private int shuffleMoveCount = StageCatalog.StageOneShuffleMoves;

        public int StageNumber => Mathf.Max(1, stageNumber);
        public int GridSize => Mathf.Clamp(gridSize, MinimumGridSize, MaximumGridSize);
        public int ShuffleMoveCount => Mathf.Max(10, shuffleMoveCount);
        public bool SupportsOptimalHint => GridSize == StageCatalog.StageOneGridSize;

        public RuntimeStageConfig CreateRuntimeSnapshot()
        {
            return new RuntimeStageConfig(StageNumber, GridSize, ShuffleMoveCount);
        }

        public static bool IsSupportedGridSize(int requestedGridSize)
        {
            return requestedGridSize >= MinimumGridSize
                   && requestedGridSize <= MaximumGridSize;
        }
    }
}

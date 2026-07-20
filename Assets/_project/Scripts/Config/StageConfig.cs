using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace TilePuzzle
{
    [Serializable]
    public sealed class StageConfig
    {
        [SerializeField] private int stageNumber = 1;
        [SerializeField] private int gridSize = 3;
        [FormerlySerializedAs("minimumMoveCount")]
        [SerializeField] private int shuffleMoveCount = 20;

        public int StageNumber => Mathf.Max(1, stageNumber);
        public int GridSize => Mathf.Max(2, gridSize);
        public int ShuffleMoveCount => Mathf.Max(10, shuffleMoveCount);
        public bool SupportsOptimalHint => GridSize == 3;
    }
}

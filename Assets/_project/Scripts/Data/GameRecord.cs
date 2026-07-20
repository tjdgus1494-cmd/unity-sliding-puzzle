using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    [Serializable]
    public sealed class GameRecord
    {
        public const int CurrentSchemaVersion = 2;

        public int schemaVersion = CurrentSchemaVersion;
        public int stageNumber = 1;
        public int gridSize = 3;
        public string playerId;
        public int moveCount;
        public float clearTime;
        public string completedAt;
    }

    [Serializable]
    public sealed class GameRecordCollection
    {
        public List<GameRecord> records = new List<GameRecord>();
    }
}

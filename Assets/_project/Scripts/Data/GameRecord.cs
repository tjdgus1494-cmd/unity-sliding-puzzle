using System;
using System.Collections.Generic;

namespace TilePuzzle
{
    [Serializable]
    public sealed class GameRecord
    {
        public const int CurrentSchemaVersion = 6;

        public int schemaVersion = CurrentSchemaVersion;
        public string recordUuid;
        public int stageNumber = 1;
        public int gridSize = 3;
        public string playerId;
        public int moveCount;
        public float clearTime;
        public string completedAt;
        public GameMode gameMode = GameMode.Normal;
        public GameDifficulty gameDifficulty = GameDifficulty.Difficulty1;
        public bool isCustomHardSetup;
        public int hardRuleSetVersion;
        public HardStartPerk selectedStartPerk = HardStartPerk.None;
        public HardRuleModifier selectedHardRules = HardRuleModifier.None;
        public float initialTimeLimit;
        public float remainingTime;
        public bool numberExchangeUsed;
        public bool jumpUsed;
        public int assistActionCount;
        public int boardSeed;
        public int hardRuleSeed;
        public bool usedOptimalHint;
        public bool eligibleForLeaderboard = true;
        public string clientVersion;
    }

    [Serializable]
    public sealed class GameRecordCollection
    {
        public List<GameRecord> records = new List<GameRecord>();
    }
}

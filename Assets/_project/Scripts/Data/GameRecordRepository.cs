using System.Collections.Generic;
using System;
using System.IO;
using UnityEngine;

namespace TilePuzzle
{
    /// <summary>
    /// Persists every completed local game as JSON.
    /// </summary>
    public static class GameRecordRepository
    {
        private const string FileName = "tile_puzzle_records.json";
        private static bool lastLoadSucceeded = true;

        public static string FilePath => Path.Combine(
            Application.persistentDataPath,
            FileName);

        public static List<GameRecord> LoadRecords()
        {
            if (File.Exists(FilePath) == false)
            {
                lastLoadSucceeded = true;
                return new List<GameRecord>();
            }

            try
            {
                string json = File.ReadAllText(FilePath);
                GameRecordCollection collection =
                    JsonUtility.FromJson<GameRecordCollection>(json);

                if (collection == null || collection.records == null)
                {
                    lastLoadSucceeded = false;
                    Debug.LogWarning(
                        "Ranking record JSON is invalid; the existing file was preserved.");
                    return new List<GameRecord>();
                }

                List<GameRecord> normalizedRecords = new List<GameRecord>(
                    collection.records.Count);
                bool changed = false;
                for (int index = 0; index < collection.records.Count; index++)
                {
                    GameRecord record = collection.records[index];
                    if (record == null)
                    {
                        Debug.LogWarning($"Skipped null ranking record at index {index}.");
                        changed = true;
                        continue;
                    }

                    changed |= NormalizeRecordForCurrentSchema(record);
                    normalizedRecords.Add(record);
                }

                if (changed)
                {
                    SaveRecords(normalizedRecords);
                }
                lastLoadSucceeded = true;
                return normalizedRecords;
            }
            catch (System.Exception exception)
            {
                lastLoadSucceeded = false;
                Debug.LogWarning($"Failed to load ranking records: {exception.Message}");
                return new List<GameRecord>();
            }
        }

        public static bool AddRecord(GameRecord record)
        {
            if (record == null)
            {
                Debug.LogWarning("Cannot save a null ranking record.");
                return false;
            }

            NormalizeRecordForCurrentSchema(record);
            List<GameRecord> records = LoadRecords();
            if (!lastLoadSucceeded)
            {
                Debug.LogError(
                    "The new record was not written because the existing "
                    + "local record file could not be read safely.");
                return false;
            }
            records.Add(record);
            return SaveRecords(records);
        }

        public static void RemapPlayerId(
            string previousPlayerId,
            string currentPlayerId)
        {
            if (!PlayerSession.IsValidPlayerId(previousPlayerId)
                || !PlayerSession.IsValidPlayerId(currentPlayerId)
                || string.Equals(
                    previousPlayerId,
                    currentPlayerId,
                    StringComparison.Ordinal))
            {
                return;
            }

            List<GameRecord> records = LoadRecords();
            bool changed = false;
            for (int index = 0; index < records.Count; index++)
            {
                if (!string.Equals(
                        records[index].playerId,
                        previousPlayerId,
                        StringComparison.Ordinal))
                {
                    continue;
                }
                records[index].playerId = currentPlayerId;
                changed = true;
            }
            if (changed)
            {
                SaveRecords(records);
            }
        }

        /// <summary>
        /// Applies non-destructive defaults to records written before schema version 2.
        /// Returns true when the record was changed.
        /// </summary>
        public static bool NormalizeRecordForCurrentSchema(GameRecord record)
        {
            if (record == null)
            {
                return false;
            }

            bool changed = false;
            int sourceSchemaVersion = record.schemaVersion;
            if (string.IsNullOrWhiteSpace(record.recordUuid))
            {
                record.recordUuid = Guid.NewGuid().ToString();
                changed = true;
            }
            if (record.stageNumber <= 0)
            {
                record.stageNumber = 1;
                changed = true;
            }
            if (record.gridSize <= 0)
            {
                record.gridSize = 3;
                changed = true;
            }
            if (!System.Enum.IsDefined(typeof(GameMode), record.gameMode))
            {
                record.gameMode = GameMode.Normal;
                changed = true;
            }
            if (!System.Enum.IsDefined(typeof(HardStartPerk), record.selectedStartPerk))
            {
                record.selectedStartPerk = HardStartPerk.None;
                changed = true;
            }
            if (sourceSchemaVersion < 4)
            {
                record.selectedHardRules = record.gameMode == GameMode.Hard
                    ? HardRuleModifier.All
                    : HardRuleModifier.None;
                changed = true;
            }
            else
            {
                HardRuleModifier normalizedRules =
                    record.selectedHardRules & HardRuleModifier.All;
                if (normalizedRules != record.selectedHardRules)
                {
                    record.selectedHardRules = normalizedRules;
                    changed = true;
                }
                if (record.gameMode == GameMode.Normal
                    && record.selectedHardRules != HardRuleModifier.None)
                {
                    record.selectedHardRules = HardRuleModifier.None;
                    changed = true;
                }
            }
            if (sourceSchemaVersion < 5)
            {
                MigrateDifficulty(record);
                changed = true;
            }
            else
            {
                changed |= NormalizeDifficulty(record);
            }
            if (sourceSchemaVersion < 6)
            {
                // Before schema 6 only leaderboard-eligible completions were persisted.
                record.usedOptimalHint = false;
                record.eligibleForLeaderboard = true;
                changed = true;
            }
            if (string.IsNullOrWhiteSpace(record.clientVersion))
            {
                record.clientVersion = Application.version;
                changed = true;
            }
            if (record.schemaVersion < GameRecord.CurrentSchemaVersion)
            {
                record.schemaVersion = GameRecord.CurrentSchemaVersion;
                changed = true;
            }
            return changed;
        }

        private static void MigrateDifficulty(GameRecord record)
        {
            if (record.gameMode == GameMode.Normal)
            {
                record.gameDifficulty = GameDifficulty.Difficulty1;
                record.isCustomHardSetup = false;
                record.selectedHardRules = HardRuleModifier.None;
                return;
            }

            if (TryGetOfficialHardDifficulty(
                    record.selectedHardRules, out GameDifficulty difficulty))
            {
                record.gameDifficulty = difficulty;
                record.isCustomHardSetup = false;
            }
            else
            {
                record.gameDifficulty = GameDifficulty.Difficulty4;
                record.isCustomHardSetup = true;
            }
        }

        private static bool NormalizeDifficulty(GameRecord record)
        {
            bool changed = false;
            if (!GameDifficultyCatalog.IsImplemented(record.gameDifficulty))
            {
                MigrateDifficulty(record);
                return true;
            }

            if (record.gameMode == GameMode.Normal)
            {
                if (record.gameDifficulty != GameDifficulty.Difficulty1)
                {
                    record.gameDifficulty = GameDifficulty.Difficulty1;
                    changed = true;
                }
                if (record.isCustomHardSetup)
                {
                    record.isCustomHardSetup = false;
                    changed = true;
                }
                return changed;
            }

            if (record.gameDifficulty == GameDifficulty.Difficulty1)
            {
                if (TryGetOfficialHardDifficulty(
                        record.selectedHardRules, out GameDifficulty inferred))
                {
                    record.gameDifficulty = inferred;
                    record.isCustomHardSetup = false;
                }
                else
                {
                    record.gameDifficulty = GameDifficulty.Difficulty4;
                    record.isCustomHardSetup = true;
                }
                return true;
            }

            bool official = GameDifficultyCatalog.IsOfficialRuleSet(
                record.gameDifficulty, record.selectedHardRules);
            if (!official && !record.isCustomHardSetup)
            {
                record.isCustomHardSetup = true;
                changed = true;
            }
            return changed;
        }

        private static bool TryGetOfficialHardDifficulty(
            HardRuleModifier rules,
            out GameDifficulty difficulty)
        {
            for (int value = (int)GameDifficulty.Difficulty2;
                 value <= (int)GameDifficulty.Difficulty4;
                 value++)
            {
                GameDifficulty candidate = (GameDifficulty)value;
                if (!GameDifficultyCatalog.IsOfficialRuleSet(candidate, rules))
                {
                    continue;
                }

                difficulty = candidate;
                return true;
            }

            difficulty = GameDifficulty.Difficulty4;
            return false;
        }

        private static bool SaveRecords(List<GameRecord> records)
        {
            try
            {
                GameRecordCollection collection = new GameRecordCollection
                {
                    records = records
                };

                string json = JsonUtility.ToJson(collection, true);
                AtomicFileStorage.WriteAllText(FilePath, json);
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"Failed to save ranking record: {exception.Message}");
                return false;
            }
        }
    }
}

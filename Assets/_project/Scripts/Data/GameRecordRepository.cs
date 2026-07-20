using System.Collections.Generic;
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

        public static string FilePath => Path.Combine(
            Application.persistentDataPath,
            FileName);

        public static List<GameRecord> LoadRecords()
        {
            if (File.Exists(FilePath) == false)
            {
                return new List<GameRecord>();
            }

            try
            {
                string json = File.ReadAllText(FilePath);
                GameRecordCollection collection =
                    JsonUtility.FromJson<GameRecordCollection>(json);

                if (collection == null || collection.records == null)
                {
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
                return normalizedRecords;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"Failed to load ranking records: {exception.Message}");
                return new List<GameRecord>();
            }
        }

        public static void AddRecord(GameRecord record)
        {
            if (record == null)
            {
                Debug.LogWarning("Cannot save a null ranking record.");
                return;
            }

            NormalizeRecordForCurrentSchema(record);
            List<GameRecord> records = LoadRecords();
            records.Add(record);
            SaveRecords(records);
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
            if (record.schemaVersion < GameRecord.CurrentSchemaVersion)
            {
                record.schemaVersion = GameRecord.CurrentSchemaVersion;
                changed = true;
            }
            return changed;
        }

        private static void SaveRecords(List<GameRecord> records)
        {
            try
            {
                GameRecordCollection collection = new GameRecordCollection
                {
                    records = records
                };

                string json = JsonUtility.ToJson(collection, true);
                File.WriteAllText(FilePath, json);
            }
            catch (System.Exception exception)
            {
                Debug.LogError($"Failed to save ranking record: {exception.Message}");
            }
        }
    }
}

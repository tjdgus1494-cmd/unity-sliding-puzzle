using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TilePuzzle
{
    public enum GameRecordSyncState
    {
        Pending,
        Uploading,
        Synced,
        Rejected
    }

    [Serializable]
    public sealed class GameRecordSyncEntry
    {
        public string recordUuid;
        public string state = "pending";
        public int attemptCount;
        public string lastAttemptAtUtc;
        public string lastErrorCode;

        public GameRecordSyncState GetState()
        {
            switch ((state ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "uploading": return GameRecordSyncState.Uploading;
                case "synced": return GameRecordSyncState.Synced;
                case "rejected": return GameRecordSyncState.Rejected;
                default: return GameRecordSyncState.Pending;
            }
        }

        public void SetState(GameRecordSyncState value)
        {
            state = value.ToString().ToLowerInvariant();
        }
    }

    [Serializable]
    public sealed class GameRecordSyncCollection
    {
        public List<GameRecordSyncEntry> records =
            new List<GameRecordSyncEntry>();
    }

    public static class GameRecordSyncStateRepository
    {
        private const string FileName = "tile_puzzle_sync_state.json";
        private static readonly object Gate = new object();

        public static string FilePath => Path.Combine(
            Application.persistentDataPath, FileName);

        public static List<GameRecordSyncEntry> Load()
        {
            lock (Gate)
            {
                return LoadUnlocked(true);
            }
        }

        public static void Enqueue(string recordUuid)
        {
            if (string.IsNullOrWhiteSpace(recordUuid))
            {
                return;
            }

            lock (Gate)
            {
                List<GameRecordSyncEntry> entries = LoadUnlocked(true);
                if (Find(entries, recordUuid) != null)
                {
                    return;
                }
                entries.Add(new GameRecordSyncEntry
                {
                    recordUuid = recordUuid,
                    state = "pending"
                });
                SaveUnlocked(entries);
            }
        }

        public static void EnsureTracked(IEnumerable<GameRecord> records)
        {
            if (records == null)
            {
                return;
            }

            lock (Gate)
            {
                List<GameRecordSyncEntry> entries = LoadUnlocked(true);
                bool changed = false;
                foreach (GameRecord record in records)
                {
                    if (record == null
                        || string.IsNullOrWhiteSpace(record.recordUuid)
                        || Find(entries, record.recordUuid) != null)
                    {
                        continue;
                    }
                    entries.Add(new GameRecordSyncEntry
                    {
                        recordUuid = record.recordUuid,
                        state = "pending"
                    });
                    changed = true;
                }
                if (changed)
                {
                    SaveUnlocked(entries);
                }
            }
        }

        public static List<string> MarkNextBatchUploading(int maximumCount)
        {
            List<string> result = new List<string>();
            lock (Gate)
            {
                List<GameRecordSyncEntry> entries = LoadUnlocked(true);
                string attemptedAt = DateTime.UtcNow.ToString("O");
                for (int index = 0;
                     index < entries.Count && result.Count < maximumCount;
                     index++)
                {
                    GameRecordSyncEntry entry = entries[index];
                    if (entry.GetState() != GameRecordSyncState.Pending)
                    {
                        continue;
                    }
                    entry.SetState(GameRecordSyncState.Uploading);
                    entry.attemptCount++;
                    entry.lastAttemptAtUtc = attemptedAt;
                    entry.lastErrorCode = null;
                    result.Add(entry.recordUuid);
                }
                if (result.Count > 0)
                {
                    SaveUnlocked(entries);
                }
            }
            return result;
        }

        public static void ApplyServerResults(
            IEnumerable<RecordUploadResultDto> results)
        {
            if (results == null)
            {
                return;
            }

            lock (Gate)
            {
                List<GameRecordSyncEntry> entries = LoadUnlocked(false);
                foreach (RecordUploadResultDto result in results)
                {
                    GameRecordSyncEntry entry = Find(
                        entries, result?.recordUuid);
                    if (entry == null)
                    {
                        continue;
                    }
                    ApplyResultToEntry(entry, result);
                }
                SaveUnlocked(entries);
            }
        }

        public static void ReturnUploadingToPending(string errorCode)
        {
            FinishUploading(errorCode, false);
        }

        public static void RejectUploading(string errorCode)
        {
            FinishUploading(errorCode, true);
        }

        public static void Reject(string recordUuid, string errorCode)
        {
            lock (Gate)
            {
                List<GameRecordSyncEntry> entries = LoadUnlocked(false);
                GameRecordSyncEntry entry = Find(entries, recordUuid);
                if (entry == null)
                {
                    return;
                }
                entry.SetState(GameRecordSyncState.Rejected);
                entry.lastErrorCode = errorCode;
                SaveUnlocked(entries);
            }
        }

        private static void FinishUploading(string errorCode, bool rejected)
        {
            lock (Gate)
            {
                List<GameRecordSyncEntry> entries = LoadUnlocked(false);
                bool changed = false;
                for (int index = 0; index < entries.Count; index++)
                {
                    GameRecordSyncEntry entry = entries[index];
                    if (entry.GetState() != GameRecordSyncState.Uploading)
                    {
                        continue;
                    }
                    if (rejected)
                    {
                        entry.SetState(GameRecordSyncState.Rejected);
                        entry.lastErrorCode = errorCode;
                    }
                    else
                    {
                        ApplyTransientFailureToEntry(entry, errorCode);
                    }
                    changed = true;
                }
                if (changed)
                {
                    SaveUnlocked(entries);
                }
            }
        }

        private static List<GameRecordSyncEntry> LoadUnlocked(
            bool recoverUploading)
        {
            if (!File.Exists(FilePath))
            {
                return new List<GameRecordSyncEntry>();
            }

            try
            {
                GameRecordSyncCollection collection =
                    JsonUtility.FromJson<GameRecordSyncCollection>(
                        File.ReadAllText(FilePath));
                List<GameRecordSyncEntry> entries =
                    collection?.records ?? new List<GameRecordSyncEntry>();
                bool changed = false;
                for (int index = entries.Count - 1; index >= 0; index--)
                {
                    GameRecordSyncEntry entry = entries[index];
                    if (entry == null
                        || string.IsNullOrWhiteSpace(entry.recordUuid))
                    {
                        entries.RemoveAt(index);
                        changed = true;
                        continue;
                    }
                    if (recoverUploading
                        && entry.GetState() == GameRecordSyncState.Uploading)
                    {
                        RecoverUploadingEntry(entry);
                        changed = true;
                    }
                }
                if (changed)
                {
                    SaveUnlocked(entries);
                }
                return entries;
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    $"Failed to load record sync state: {exception.Message}");
                return new List<GameRecordSyncEntry>();
            }
        }

        private static void SaveUnlocked(List<GameRecordSyncEntry> entries)
        {
            GameRecordSyncCollection collection = new GameRecordSyncCollection
            {
                records = entries ?? new List<GameRecordSyncEntry>()
            };
            AtomicFileStorage.WriteAllText(
                FilePath, JsonUtility.ToJson(collection, true));
        }

        private static GameRecordSyncEntry Find(
            List<GameRecordSyncEntry> entries,
            string recordUuid)
        {
            if (string.IsNullOrWhiteSpace(recordUuid))
            {
                return null;
            }
            for (int index = 0; index < entries.Count; index++)
            {
                if (string.Equals(
                        entries[index]?.recordUuid,
                        recordUuid,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return entries[index];
                }
            }
            return null;
        }

        public static void RecoverUploadingEntry(GameRecordSyncEntry entry)
        {
            if (entry != null
                && entry.GetState() == GameRecordSyncState.Uploading)
            {
                entry.SetState(GameRecordSyncState.Pending);
            }
        }

        public static void ApplyResultToEntry(
            GameRecordSyncEntry entry,
            RecordUploadResultDto result)
        {
            if (entry == null || result == null)
            {
                return;
            }
            if (string.Equals(
                    result.status, "accepted",
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    result.status, "duplicate",
                    StringComparison.OrdinalIgnoreCase))
            {
                entry.SetState(GameRecordSyncState.Synced);
                entry.lastErrorCode = null;
                return;
            }
            entry.SetState(GameRecordSyncState.Rejected);
            entry.lastErrorCode = string.IsNullOrWhiteSpace(result.reason)
                ? "rejected"
                : result.reason;
        }

        public static void ApplyTransientFailureToEntry(
            GameRecordSyncEntry entry,
            string errorCode)
        {
            if (entry == null)
            {
                return;
            }
            entry.SetState(GameRecordSyncState.Pending);
            entry.lastErrorCode = errorCode;
        }
    }
}

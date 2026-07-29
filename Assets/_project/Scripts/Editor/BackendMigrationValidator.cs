#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TilePuzzle.Editor
{
    public static class BackendMigrationValidator
    {
        private const string SettingsPath =
            "Assets/_project/Resources/ApiSettings.asset";
        private static int errorCount;

        [MenuItem("Tools/Tile Puzzle/Validate Backend Migration")]
        public static void ValidateFromMenu()
        {
            Validate();
        }

        public static void ValidateFromCommandLine()
        {
            Validate();
            if (errorCount > 0)
            {
                throw new InvalidOperationException(
                    $"Backend migration validation failed with {errorCount} error(s).");
            }
        }

        private static void Validate()
        {
            errorCount = 0;
            ValidateSchemaMigration();
            ValidateDtoMapping();
            ValidateSyncStateTransitions();
            ValidateLocalLeaderboardFallback();
            ValidateAtomicWrite();
            ValidateApiSettings();

            if (errorCount == 0)
            {
                Debug.Log(
                    "[BackendMigrationValidator] PASS: schema 6, stable UUID, "
                    + "milliseconds, DTO mapping, sync recovery/results, atomic write, "
                    + "API settings, and local leaderboard fallback are valid.");
            }
            else
            {
                Debug.LogError(
                    $"[BackendMigrationValidator] FAIL: {errorCount} error(s).");
            }
        }

        private static void ValidateSchemaMigration()
        {
            for (int schema = 1; schema <= 5; schema++)
            {
                GameRecord record = CreateRecord(schema, "12345678");
                record.recordUuid = null;
                bool changed =
                    GameRecordRepository.NormalizeRecordForCurrentSchema(record);
                string migratedUuid = record.recordUuid;
                bool changedAgain =
                    GameRecordRepository.NormalizeRecordForCurrentSchema(record);
                Require(changed, $"schema-{schema}", "Migration did not report a change.");
                Require(record.schemaVersion == 6, $"schema-{schema}",
                    "Record was not migrated to schema 6.");
                Require(Guid.TryParse(migratedUuid, out _), $"schema-{schema}",
                    "Migration did not create a UUID.");
                Require(!changedAgain && record.recordUuid == migratedUuid,
                    $"schema-{schema}",
                    "A second normalization changed the stable UUID.");
                Require(!record.usedOptimalHint && record.eligibleForLeaderboard,
                    $"schema-{schema}",
                    "Legacy leaderboard eligibility defaults are incorrect.");
            }
        }

        private static void ValidateDtoMapping()
        {
            GameRecord record = CreateRecord(6, "12345678");
            record.clearTime = 90.4214f;
            record.gameMode = GameMode.Hard;
            record.gameDifficulty = GameDifficulty.Difficulty3;
            record.selectedHardRules =
                GameDifficultyCatalog.GetOfficialHardRules(
                    GameDifficulty.Difficulty3);
            GameRecordRepository.NormalizeRecordForCurrentSchema(record);
            GameRecordUploadDto dto = GameRecordApiMapper.ToUploadDto(record);
            Require(dto != null && dto.clearTimeMs == 90421,
                "DTO/time", "Seconds were not safely converted to milliseconds.");
            Require(dto != null && dto.gameDifficulty == 3,
                "DTO/difficulty", "Unity zero-based difficulty mapping is incorrect.");
            Require(GameRecordApiMapper.SecondsToMilliseconds(float.NaN) == 0
                    && GameRecordApiMapper.SecondsToMilliseconds(float.PositiveInfinity) == 0
                    && GameRecordApiMapper.SecondsToMilliseconds(float.MaxValue) == int.MaxValue,
                "DTO/time-guard", "NaN, infinity, or overflow guards are missing.");
        }

        private static void ValidateSyncStateTransitions()
        {
            GameRecordSyncEntry entry = new GameRecordSyncEntry
            {
                recordUuid = Guid.NewGuid().ToString(),
                state = "uploading"
            };
            GameRecordSyncStateRepository.RecoverUploadingEntry(entry);
            Require(entry.GetState() == GameRecordSyncState.Pending,
                "sync/recovery", "Uploading did not recover to Pending.");

            entry.SetState(GameRecordSyncState.Uploading);
            GameRecordSyncStateRepository.ApplyResultToEntry(
                entry,
                new RecordUploadResultDto
                {
                    recordUuid = entry.recordUuid,
                    status = "duplicate"
                });
            Require(entry.GetState() == GameRecordSyncState.Synced,
                "sync/duplicate", "Duplicate was not treated as Synced.");

            entry.SetState(GameRecordSyncState.Uploading);
            GameRecordSyncStateRepository.ApplyResultToEntry(
                entry,
                new RecordUploadResultDto
                {
                    recordUuid = entry.recordUuid,
                    status = "rejected",
                    reason = "invalid_stage"
                });
            Require(entry.GetState() == GameRecordSyncState.Rejected
                    && entry.lastErrorCode == "invalid_stage",
                "sync/rejected", "Permanent rejection was not preserved.");
        }

        private static void ValidateLocalLeaderboardFallback()
        {
            GameRecord eligible = CreateRecord(6, "12345678");
            eligible.moveCount = 20;
            GameRecord ineligible = CreateRecord(6, "87654321");
            ineligible.moveCount = 1;
            ineligible.eligibleForLeaderboard = false;
            List<GameRecord> rows =
                RankingScreenController.SelectBestRecordsForStage(
                    new[] { eligible, ineligible },
                    1,
                    3,
                    GameDifficulty.Difficulty1,
                    false);
            Require(rows.Count == 1 && rows[0].playerId == "12345678",
                "ranking/fallback",
                "Local fallback did not exclude ineligible records.");
        }

        private static void ValidateAtomicWrite()
        {
            string path = Path.Combine(
                Application.temporaryCachePath,
                "tile-puzzle-atomic-validator-" + Guid.NewGuid() + ".json");
            try
            {
                AtomicFileStorage.WriteAllText(path, "{\"version\":1}");
                AtomicFileStorage.WriteAllText(path, "{\"version\":2}");
                Require(File.ReadAllText(path) == "{\"version\":2}",
                    "atomic/write", "Atomic replacement produced incorrect content.");
                Require(!File.Exists(path + ".tmp"),
                    "atomic/temp", "Temporary file was left behind.");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
        }

        private static void ValidateApiSettings()
        {
            ApiSettings settings =
                AssetDatabase.LoadAssetAtPath<ApiSettings>(SettingsPath);
            Require(settings != null, SettingsPath, "ApiSettings asset is missing.");
            Require(settings != null
                    && settings.TryGetValidatedBaseUrl(out string url)
                    && url == "http://127.0.0.1:8080",
                SettingsPath,
                "The development API URL is not the expected local-only endpoint.");
        }

        private static GameRecord CreateRecord(int schema, string playerId)
        {
            return new GameRecord
            {
                schemaVersion = schema,
                stageNumber = 1,
                gridSize = 3,
                playerId = playerId,
                moveCount = 42,
                clearTime = 90f,
                completedAt = DateTime.UtcNow.ToString("O"),
                gameMode = GameMode.Normal,
                gameDifficulty = GameDifficulty.Difficulty1,
                eligibleForLeaderboard = true
            };
        }

        private static void Require(bool condition, string context, string message)
        {
            if (condition)
            {
                return;
            }
            errorCount++;
            Debug.LogError($"[BackendMigrationValidator] {context}: {message}");
        }
    }
}
#endif

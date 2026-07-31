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
            ValidateLogoutPolicy();
            ValidateDtoMapping();
            ValidateSyncStateTransitions();
            ValidateLocalLeaderboardFallback();
            ValidateAtomicWrite();
            ValidateApiSettings();

            if (errorCount == 0)
            {
                Debug.Log(
                    "[BackendMigrationValidator] PASS: schema 6, stable UUID, "
                    + "logout persistence, milliseconds, DTO mapping, sync "
                    + "recovery/results, atomic writes, release API policy, "
                    + "settings, and local leaderboard fallback are valid.");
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

                GameRecordCollection persisted = new GameRecordCollection
                {
                    records = new List<GameRecord> { record }
                };
                string json = JsonUtility.ToJson(persisted);
                GameRecord reloaded =
                    JsonUtility.FromJson<GameRecordCollection>(json)
                        .records[0];
                bool changedAfterReload =
                    GameRecordRepository.NormalizeRecordForCurrentSchema(
                        reloaded);
                Require(!changedAfterReload
                        && reloaded.recordUuid == migratedUuid,
                    $"schema-{schema}/restart",
                    "The persisted UUID changed after a serialize/reload cycle.");
            }
        }

        private static void ValidateLogoutPolicy()
        {
            const string legacyKey = "TilePuzzle.PlayerId";
            const string playerCodeKey = "TilePuzzle.PlayerCode";
            const string tokenKey = "TilePuzzle.ServerAccessToken";
            const string deviceIdKey = "TilePuzzle.DeviceId";
            const string migrationKey = "TilePuzzle.AccountMigrationVersion";

            PlayerPrefsValue legacy = CaptureString(legacyKey);
            PlayerPrefsValue playerCode = CaptureString(playerCodeKey);
            PlayerPrefsValue token = CaptureString(tokenKey);
            PlayerPrefsValue deviceId = CaptureString(deviceIdKey);
            bool hadMigration = PlayerPrefs.HasKey(migrationKey);
            int migrationVersion = PlayerPrefs.GetInt(migrationKey, 0);
            bool wasAuthenticated = PlayerSession.IsAuthenticatedThisRun;

            try
            {
                PlayerPrefs.DeleteKey(legacyKey);
                PlayerPrefs.SetString(playerCodeKey, "12345678");
                PlayerPrefs.SetString(
                    tokenKey,
                    "validator-placeholder-session-token");
                PlayerPrefs.SetString(
                    deviceIdKey,
                    "11111111-2222-3333-4444-555555555555");
                PlayerPrefs.SetInt(
                    migrationKey,
                    PlayerSession.CurrentAccountMigrationVersion);
                PlayerPrefs.Save();
                PlayerSession.MarkAuthenticated(true);

                PlayerSession.LogoutRuntimeOnly();
                Require(!PlayerSession.IsAuthenticatedThisRun
                        && PlayerSession.PlayerCode == "12345678"
                        && PlayerSession.ServerAccessToken
                           == "validator-placeholder-session-token",
                    "logout/runtime-only",
                    "Normal logout removed persistent account credentials.");

                bool resetWithoutConfirmation =
                    PlayerSession.TryResetPersistentIdentityForNewId(false);
                Require(!resetWithoutConfirmation
                        && PlayerSession.PlayerCode == "12345678"
                        && PlayerSession.HasServerAccessToken,
                    "logout/reset-confirmation",
                    "Persistent credentials were reset without confirmation.");

                bool confirmedReset =
                    PlayerSession.TryResetPersistentIdentityForNewId(true);
                Require(confirmedReset
                        && !PlayerSession.HasValidPlayerId
                        && !PlayerSession.HasServerAccessToken
                        && PlayerPrefs.GetString(deviceIdKey, string.Empty)
                           == "11111111-2222-3333-4444-555555555555",
                    "logout/confirmed-reset",
                    "Confirmed identity reset did not clear only recoverable "
                    + "credentials while preserving the installation ID.");
            }
            finally
            {
                RestoreString(legacyKey, legacy);
                RestoreString(playerCodeKey, playerCode);
                RestoreString(tokenKey, token);
                RestoreString(deviceIdKey, deviceId);
                if (hadMigration)
                {
                    PlayerPrefs.SetInt(migrationKey, migrationVersion);
                }
                else
                {
                    PlayerPrefs.DeleteKey(migrationKey);
                }
                PlayerPrefs.Save();
                PlayerSession.MarkAuthenticated(wasAuthenticated);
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
                    status = "accepted"
                });
            Require(entry.GetState() == GameRecordSyncState.Synced,
                "sync/accepted", "Accepted was not treated as Synced.");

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

            entry.SetState(GameRecordSyncState.Uploading);
            GameRecordSyncStateRepository.ApplyTransientFailureToEntry(
                entry,
                "network_unavailable");
            Require(entry.GetState() == GameRecordSyncState.Pending
                    && entry.lastErrorCode == "network_unavailable",
                "sync/transient",
                "A transient network failure did not return to Pending.");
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
            string directory = Path.Combine(
                Application.temporaryCachePath,
                "tile-puzzle-atomic-validator-" + Guid.NewGuid());
            string recordPath =
                Path.Combine(directory, "tile_puzzle_records.json");
            string syncPath =
                Path.Combine(directory, "tile_puzzle_sync_state.json");
            try
            {
                AtomicFileStorage.WriteAllText(
                    recordPath, "{\"version\":1}");
                AtomicFileStorage.WriteAllText(
                    recordPath, "{\"version\":2}");
                AtomicFileStorage.WriteAllText(
                    syncPath, "{\"state\":\"pending\"}");
                Require(File.ReadAllText(recordPath) == "{\"version\":2}",
                    "atomic/records",
                    "Record replacement produced incorrect content.");
                Require(File.ReadAllText(syncPath)
                        == "{\"state\":\"pending\"}",
                    "atomic/sync-state",
                    "Sync-state write produced incorrect content.");
                Require(!File.Exists(recordPath + ".tmp")
                        && !File.Exists(syncPath + ".tmp"),
                    "atomic/temp",
                    "An atomic write left a temporary file behind.");
            }
            finally
            {
                if (Directory.Exists(directory))
                {
                    Directory.Delete(directory, true);
                }
            }
        }

        private static void ValidateApiSettings()
        {
            ApiSettings settings =
                AssetDatabase.LoadAssetAtPath<ApiSettings>(SettingsPath);
            Require(settings != null, SettingsPath, "ApiSettings asset is missing.");
            bool validConfiguredEndpoint = false;
            if (settings != null
                && settings.TryGetValidatedBaseUrl(out string url))
            {
                bool developmentEndpoint =
                    url == "http://127.0.0.1:8080";
                bool releaseEndpoint =
                    Uri.TryCreate(url, UriKind.Absolute, out Uri uri)
                    && string.Equals(
                        uri.Scheme,
                        Uri.UriSchemeHttps,
                        StringComparison.OrdinalIgnoreCase)
                    && !uri.IsLoopback;
                validConfiguredEndpoint =
                    developmentEndpoint || releaseEndpoint;
            }
            Require(settings != null
                    && validConfiguredEndpoint,
                SettingsPath,
                "The API URL must be local development HTTP or non-loopback HTTPS.");
            Require(!ApiSettings.TryValidateBaseUrl(
                        "http://127.0.0.1:8080",
                        false,
                        out _)
                    && !ApiSettings.TryValidateBaseUrl(
                        "http://api.example.com",
                        false,
                        out _)
                    && ApiSettings.TryValidateBaseUrl(
                        "https://api.example.com",
                        false,
                        out string releaseUrl)
                    && releaseUrl == "https://api.example.com",
                SettingsPath + "/release-policy",
                "Release policy accepted localhost/HTTP or rejected HTTPS.");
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

        private static PlayerPrefsValue CaptureString(string key)
        {
            return new PlayerPrefsValue
            {
                Exists = PlayerPrefs.HasKey(key),
                Value = PlayerPrefs.GetString(key, string.Empty)
            };
        }

        private static void RestoreString(
            string key,
            PlayerPrefsValue snapshot)
        {
            if (snapshot.Exists)
            {
                PlayerPrefs.SetString(key, snapshot.Value);
            }
            else
            {
                PlayerPrefs.DeleteKey(key);
            }
        }

        private struct PlayerPrefsValue
        {
            public bool Exists;
            public string Value;
        }
    }
}
#endif

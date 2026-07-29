using System;
using System.Security.Cryptography;
using UnityEngine;

namespace TilePuzzle
{
    /// <summary>
    /// Stores the local prototype player ID between scenes and app launches.
    /// </summary>
    public static class PlayerSession
    {
        private const string LegacyPlayerIdKey = "TilePuzzle.PlayerId";
        private const string PlayerCodeKey = "TilePuzzle.PlayerCode";
        private const string ServerAccessTokenKey = "TilePuzzle.ServerAccessToken";
        private const string DeviceIdKey = "TilePuzzle.DeviceId";
        private const string AccountMigrationVersionKey =
            "TilePuzzle.AccountMigrationVersion";
        public const int PlayerIdLength = 8;
        public const int CurrentAccountMigrationVersion = 1;

        public static string PlayerId => PlayerCode;
        public static string PlayerCode
        {
            get
            {
                string current = PlayerPrefs.GetString(PlayerCodeKey, string.Empty);
                if (IsValidPlayerId(current))
                {
                    return current;
                }

                string legacy = PlayerPrefs.GetString(
                    LegacyPlayerIdKey, string.Empty);
                if (IsValidPlayerId(legacy))
                {
                    PlayerPrefs.SetString(PlayerCodeKey, legacy);
                    PlayerPrefs.Save();
                    return legacy;
                }
                return string.Empty;
            }
        }
        public static string ServerAccessToken =>
            PlayerPrefs.GetString(ServerAccessTokenKey, string.Empty);
        public static bool HasServerAccessToken =>
            string.IsNullOrWhiteSpace(ServerAccessToken) == false;
        public static int AccountMigrationVersion =>
            PlayerPrefs.GetInt(AccountMigrationVersionKey, 0);
        public static bool HasValidPlayerId => IsValidPlayerId(PlayerId);
        public static bool HasPersistentIdentity =>
            HasValidPlayerId || HasServerAccessToken;
        public static bool IsAuthenticatedThisRun { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            IsAuthenticatedThisRun = false;
        }

        public static bool AuthenticateWithSavedId()
        {
            IsAuthenticatedThisRun = HasValidPlayerId;
            return IsAuthenticatedThisRun;
        }

        public static string CreateAndSaveNewId(
            bool confirmedIdentityReset = false)
        {
            if (HasPersistentIdentity
                && !TryResetPersistentIdentityForNewId(
                    confirmedIdentityReset))
            {
                return string.Empty;
            }

            string playerId = GenerateRandomPlayerId();
            SavePlayerId(playerId);
            IsAuthenticatedThisRun = false;
            return playerId;
        }

        public static void LogoutRuntimeOnly()
        {
            IsAuthenticatedThisRun = false;
        }

        public static void ClearRuntimeAuthentication()
        {
            LogoutRuntimeOnly();
        }

        /// <summary>
        /// Irreversibly forgets the current public code and bearer token.
        /// The caller must obtain explicit confirmation from the player.
        /// The installation device ID is intentionally preserved.
        /// </summary>
        public static bool TryResetPersistentIdentityForNewId(
            bool userConfirmed)
        {
            if (!userConfirmed)
            {
                return false;
            }

            IsAuthenticatedThisRun = false;
            PlayerPrefs.DeleteKey(LegacyPlayerIdKey);
            PlayerPrefs.DeleteKey(PlayerCodeKey);
            PlayerPrefs.DeleteKey(ServerAccessTokenKey);
            PlayerPrefs.DeleteKey(AccountMigrationVersionKey);
            PlayerPrefs.Save();
            return true;
        }

        public static void SavePlayerId(string playerId)
        {
            string normalizedId = playerId?.Trim();
            if (IsValidPlayerId(normalizedId) == false)
            {
                return;
            }

            PlayerPrefs.SetString(PlayerCodeKey, normalizedId);
            PlayerPrefs.Save();
        }

        public static void SaveServerCredentials(
            string playerCode,
            string accessToken,
            int migrationVersion = CurrentAccountMigrationVersion)
        {
            if (!IsValidPlayerId(playerCode)
                || string.IsNullOrWhiteSpace(accessToken))
            {
                return;
            }

            PlayerPrefs.SetString(PlayerCodeKey, playerCode.Trim());
            PlayerPrefs.SetString(ServerAccessTokenKey, accessToken);
            PlayerPrefs.SetInt(AccountMigrationVersionKey, migrationVersion);
            PlayerPrefs.Save();
        }

        public static void MarkAuthenticated(bool authenticated)
        {
            IsAuthenticatedThisRun = authenticated && HasValidPlayerId;
        }

        public static string GetOrCreateDeviceId()
        {
            string deviceId = PlayerPrefs.GetString(DeviceIdKey, string.Empty);
            if (Guid.TryParse(deviceId, out _))
            {
                return deviceId;
            }

            deviceId = Guid.NewGuid().ToString("D");
            PlayerPrefs.SetString(DeviceIdKey, deviceId);
            PlayerPrefs.Save();
            return deviceId;
        }

        public static string GenerateRandomPlayerId()
        {
            int number = RandomNumberGenerator.GetInt32(0, 100_000_000);
            return number.ToString("D8");
        }

        public static bool IsValidPlayerId(string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)
                || playerId.Length != PlayerIdLength)
            {
                return false;
            }

            for (int index = 0; index < playerId.Length; index++)
            {
                if (char.IsDigit(playerId[index]) == false)
                {
                    return false;
                }
            }

            return true;
        }
    }
}

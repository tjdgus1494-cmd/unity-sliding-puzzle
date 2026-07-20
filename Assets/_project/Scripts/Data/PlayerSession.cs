using System.Security.Cryptography;
using UnityEngine;

namespace TilePuzzle
{
    /// <summary>
    /// Stores the local prototype player ID between scenes and app launches.
    /// </summary>
    public static class PlayerSession
    {
        private const string PlayerIdKey = "TilePuzzle.PlayerId";
        public const int PlayerIdLength = 8;

        public static string PlayerId => PlayerPrefs.GetString(PlayerIdKey, string.Empty);
        public static bool HasValidPlayerId => IsValidPlayerId(PlayerId);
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

        public static string CreateAndAuthenticateNewId()
        {
            string playerId = GenerateRandomPlayerId();
            SavePlayerId(playerId);
            IsAuthenticatedThisRun = true;
            return playerId;
        }

        public static void ClearRuntimeAuthentication()
        {
            IsAuthenticatedThisRun = false;
        }

        public static void LogoutAndClearSavedId()
        {
            IsAuthenticatedThisRun = false;
            PlayerPrefs.DeleteKey(PlayerIdKey);
            PlayerPrefs.Save();
        }

        public static void SavePlayerId(string playerId)
        {
            string normalizedId = playerId?.Trim();
            if (IsValidPlayerId(normalizedId) == false)
            {
                return;
            }

            PlayerPrefs.SetString(PlayerIdKey, normalizedId);
            PlayerPrefs.Save();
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

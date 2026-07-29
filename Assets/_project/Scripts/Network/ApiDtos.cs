using System;
using System.Collections.Generic;
using UnityEngine;

namespace TilePuzzle
{
    [Serializable]
    public sealed class RegisterRequestDto
    {
        public string deviceId;
        public string clientVersion;
    }

    [Serializable]
    public sealed class MigrateLocalRequestDto
    {
        public string legacyPlayerCode;
        public string deviceId;
        public string clientVersion;
    }

    [Serializable]
    public sealed class AccountResponseDto
    {
        public string playerCode;
        public string previousLocalCode;
        public bool wasRenamed;
        public string accessToken;
        public string expiresAtUtc;
    }

    [Serializable]
    public sealed class SessionResponseDto
    {
        public string playerCode;
        public string status;
        public string expiresAtUtc;
    }

    [Serializable]
    public sealed class GameRecordUploadDto
    {
        public string recordUuid;
        public int clientSchemaVersion;
        public int stageNumber;
        public int gridSize;
        public int gameMode;
        public int gameDifficulty;
        public bool isCustomHardSetup;
        public int hardRuleSetVersion;
        public int selectedStartPerk;
        public int selectedHardRules;
        public int moveCount;
        public int clearTimeMs;
        public int initialTimeLimitMs;
        public int remainingTimeMs;
        public bool numberExchangeUsed;
        public bool jumpUsed;
        public bool usedOptimalHint;
        public int assistActionCount;
        public int boardSeed;
        public int hardRuleSeed;
        public bool eligibleForLeaderboard;
        public string completedAtUtc;
        public string clientVersion;
    }

    [Serializable]
    public sealed class RecordBatchRequestDto
    {
        public List<GameRecordUploadDto> records =
            new List<GameRecordUploadDto>();
    }

    [Serializable]
    public sealed class RecordUploadResultDto
    {
        public string recordUuid;
        public string status;
        public string reason;
    }

    [Serializable]
    public sealed class RecordBatchResponseDto
    {
        public List<RecordUploadResultDto> results =
            new List<RecordUploadResultDto>();
    }

    [Serializable]
    public sealed class LeaderboardRowDto
    {
        public int rank;
        public string playerCode;
        public int moveCount;
        public int clearTimeMs;
        public string completedAtUtc;
    }

    [Serializable]
    public sealed class LeaderboardResponseDto
    {
        public int stageNumber;
        public int gridSize;
        public int difficulty;
        public string sort;
        public string source;
        public List<LeaderboardRowDto> rows =
            new List<LeaderboardRowDto>();
    }

    [Serializable]
    public sealed class ApiErrorBodyDto
    {
        public string code;
        public string message;
        public string requestId;
    }

    [Serializable]
    public sealed class ApiErrorEnvelopeDto
    {
        public ApiErrorBodyDto error;
    }

    public static class GameRecordApiMapper
    {
        public static GameRecordUploadDto ToUploadDto(GameRecord record)
        {
            if (record == null)
            {
                return null;
            }

            return new GameRecordUploadDto
            {
                recordUuid = record.recordUuid,
                clientSchemaVersion = record.schemaVersion,
                stageNumber = record.stageNumber,
                gridSize = record.gridSize,
                gameMode = (int)record.gameMode,
                // Unity is zero-based; the public API and database use 1..4.
                gameDifficulty = (int)record.gameDifficulty + 1,
                isCustomHardSetup = record.isCustomHardSetup,
                hardRuleSetVersion = record.hardRuleSetVersion,
                selectedStartPerk = (int)record.selectedStartPerk,
                selectedHardRules = (int)record.selectedHardRules,
                moveCount = record.moveCount,
                clearTimeMs = SecondsToMilliseconds(record.clearTime),
                initialTimeLimitMs =
                    SecondsToMilliseconds(record.initialTimeLimit),
                remainingTimeMs = SecondsToMilliseconds(record.remainingTime),
                numberExchangeUsed = record.numberExchangeUsed,
                jumpUsed = record.jumpUsed,
                usedOptimalHint = record.usedOptimalHint,
                assistActionCount = record.assistActionCount,
                boardSeed = record.boardSeed,
                hardRuleSeed = record.hardRuleSeed,
                eligibleForLeaderboard = record.eligibleForLeaderboard,
                completedAtUtc = record.completedAt,
                clientVersion = string.IsNullOrWhiteSpace(record.clientVersion)
                    ? Application.version
                    : record.clientVersion
            };
        }

        public static int SecondsToMilliseconds(float seconds)
        {
            if (float.IsNaN(seconds)
                || float.IsInfinity(seconds)
                || seconds <= 0f)
            {
                return 0;
            }

            double milliseconds = Math.Round(
                (double)seconds * 1000d,
                MidpointRounding.AwayFromZero);
            return milliseconds >= int.MaxValue
                ? int.MaxValue
                : (int)milliseconds;
        }
    }
}

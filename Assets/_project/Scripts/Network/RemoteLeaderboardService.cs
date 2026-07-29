using System;
using UnityEngine.Networking;

namespace TilePuzzle
{
    public sealed class RemoteLeaderboardService
    {
        private readonly TilePuzzleApiClient apiClient;

        public RemoteLeaderboardService(TilePuzzleApiClient apiClient)
        {
            this.apiClient = apiClient;
        }

        public bool IsConfigured => apiClient.IsConfigured;

        public void Fetch(
            int stageNumber,
            int gridSize,
            GameDifficulty difficulty,
            bool sortByMoveCount,
            int hardRuleSetVersion,
            Action<ApiCallResult<LeaderboardResponseDto>> completed)
        {
            string sort = sortByMoveCount ? "move" : "time";
            int apiDifficulty = (int)difficulty + 1;
            string path =
                $"/api/v1/leaderboards?stageNumber={stageNumber}"
                + $"&gridSize={gridSize}"
                + $"&difficulty={apiDifficulty}"
                + $"&sort={sort}&limit=100";
            if (difficulty != GameDifficulty.Difficulty1)
            {
                path += $"&ruleSetVersion={Math.Max(1, hardRuleSetVersion)}";
            }
            apiClient.SendRequest<LeaderboardResponseDto>(
                UnityWebRequest.kHttpVerbGET,
                path,
                null,
                null,
                completed);
        }
    }
}

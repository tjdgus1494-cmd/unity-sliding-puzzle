using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace TilePuzzle
{
    public sealed class GameRecordSyncService
    {
        private const int BatchSize = 25;
        private const int MaximumAttemptsPerRun = 3;
        private readonly MonoBehaviour coroutineHost;
        private readonly TilePuzzleApiClient apiClient;
        private bool running;
        private bool rerunRequested;

        public GameRecordSyncService(
            MonoBehaviour coroutineHost,
            TilePuzzleApiClient apiClient)
        {
            this.coroutineHost = coroutineHost;
            this.apiClient = apiClient;
        }

        public void EnsureAllLocalRecordsTracked()
        {
            GameRecordSyncStateRepository.EnsureTracked(
                GameRecordRepository.LoadRecords());
        }

        public void Enqueue(GameRecord record)
        {
            if (record == null)
            {
                return;
            }
            GameRecordSyncStateRepository.Enqueue(record.recordUuid);
            RequestSync();
        }

        public void RequestSync()
        {
            if (!apiClient.IsConfigured
                || !PlayerSession.HasServerAccessToken)
            {
                return;
            }
            if (running)
            {
                rerunRequested = true;
                return;
            }
            coroutineHost.StartCoroutine(SyncRoutine());
        }

        private IEnumerator SyncRoutine()
        {
            running = true;
            rerunRequested = false;
            int requestAttempts = 0;
            do
            {
                List<string> recordUuids =
                    GameRecordSyncStateRepository.MarkNextBatchUploading(
                        BatchSize);
                if (recordUuids.Count == 0)
                {
                    break;
                }

                Dictionary<string, GameRecord> localByUuid =
                    BuildLocalRecordMap();
                RecordBatchRequestDto request = new RecordBatchRequestDto();
                for (int index = 0; index < recordUuids.Count; index++)
                {
                    if (localByUuid.TryGetValue(
                            recordUuids[index], out GameRecord record))
                    {
                        request.records.Add(
                            GameRecordApiMapper.ToUploadDto(record));
                    }
                    else
                    {
                        GameRecordSyncStateRepository.Reject(
                            recordUuids[index], "local_record_missing");
                    }
                }
                if (request.records.Count == 0)
                {
                    continue;
                }

                ApiCallResult<RecordBatchResponseDto> response = null;
                yield return apiClient.Send<RecordBatchResponseDto>(
                    UnityWebRequest.kHttpVerbPOST,
                    "/api/v1/records/batch",
                    request,
                    PlayerSession.ServerAccessToken,
                    value => response = value);
                requestAttempts++;
                if (response != null && response.IsSuccess)
                {
                    GameRecordSyncStateRepository.ApplyServerResults(
                        response.Value?.results);
                    // A malformed partial response must not strand Uploading state.
                    GameRecordSyncStateRepository.ReturnUploadingToPending(
                        "missing_server_result");
                    requestAttempts = 0;
                    continue;
                }

                string errorCode = response?.ErrorCode ?? "network_unavailable";
                if (response != null
                    && (response.StatusCode == 401 || response.StatusCode == 403))
                {
                    PlayerSession.ClearRuntimeAuthentication();
                    GameRecordSyncStateRepository.ReturnUploadingToPending(
                        errorCode);
                    break;
                }
                if (response == null || response.IsTransient)
                {
                    GameRecordSyncStateRepository.ReturnUploadingToPending(
                        errorCode);
                    if (requestAttempts >= MaximumAttemptsPerRun)
                    {
                        break;
                    }
                    float delay = Mathf.Pow(2f, requestAttempts - 1)
                                  + UnityEngine.Random.Range(0f, 0.5f);
                    if (response != null && response.RetryAfterSeconds > 0)
                    {
                        delay = Mathf.Max(delay, response.RetryAfterSeconds);
                    }
                    yield return new WaitForSecondsRealtime(delay);
                    continue;
                }

                GameRecordSyncStateRepository.RejectUploading(errorCode);
            } while (apiClient.IsConfigured
                     && PlayerSession.HasServerAccessToken);

            running = false;
            if (rerunRequested)
            {
                RequestSync();
            }
        }

        private static Dictionary<string, GameRecord> BuildLocalRecordMap()
        {
            List<GameRecord> records = GameRecordRepository.LoadRecords();
            Dictionary<string, GameRecord> result =
                new Dictionary<string, GameRecord>(
                    StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < records.Count; index++)
            {
                GameRecord record = records[index];
                if (record == null
                    || string.IsNullOrWhiteSpace(record.recordUuid))
                {
                    continue;
                }
                result[record.recordUuid] = record;
            }
            return result;
        }
    }
}

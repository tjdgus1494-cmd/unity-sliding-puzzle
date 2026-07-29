using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace TilePuzzle
{
    public sealed class ApiCallResult<T>
    {
        public bool IsSuccess;
        public long StatusCode;
        public T Value;
        public string ErrorCode;
        public string ErrorMessage;
        public int RetryAfterSeconds;

        public bool IsTransient =>
            StatusCode == 0
            || StatusCode == 408
            || StatusCode == 429
            || StatusCode >= 500;
    }

    public sealed class TilePuzzleApiClient : MonoBehaviour
    {
        private readonly HashSet<UnityWebRequest> activeRequests =
            new HashSet<UnityWebRequest>();
        private ApiSettings settings;

        public bool IsConfigured =>
            settings != null && settings.TryGetValidatedBaseUrl(out _);

        public void Initialize(ApiSettings apiSettings)
        {
            settings = apiSettings;
        }

        public void SendRequest<TResponse>(
            string method,
            string relativePath,
            object requestBody,
            string accessToken,
            Action<ApiCallResult<TResponse>> completed)
        {
            StartCoroutine(Send(
                method,
                relativePath,
                requestBody,
                accessToken,
                completed));
        }

        public IEnumerator Send<TResponse>(
            string method,
            string relativePath,
            object requestBody,
            string accessToken,
            Action<ApiCallResult<TResponse>> completed)
        {
            ApiCallResult<TResponse> result = new ApiCallResult<TResponse>();
            if (settings == null
                || !settings.TryGetValidatedBaseUrl(out string baseUrl))
            {
                result.ErrorCode = "api_not_configured";
                result.ErrorMessage = "API URL is not configured.";
                completed?.Invoke(result);
                yield break;
            }

            string path = relativePath.StartsWith("/")
                ? relativePath
                : "/" + relativePath;
            UnityWebRequest request = new UnityWebRequest(baseUrl + path, method)
            {
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = settings.RequestTimeoutSeconds
            };
            if (requestBody != null)
            {
                string json = JsonUtility.ToJson(requestBody);
                request.uploadHandler = new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            request.SetRequestHeader("Accept", "application/json");
            if (string.IsNullOrWhiteSpace(accessToken) == false)
            {
                request.SetRequestHeader(
                    "Authorization", "Bearer " + accessToken);
            }

            activeRequests.Add(request);
            yield return request.SendWebRequest();
            activeRequests.Remove(request);

            result.StatusCode = request.responseCode;
            if (request.result == UnityWebRequest.Result.Success
                && request.responseCode >= 200
                && request.responseCode < 300)
            {
                try
                {
                    result.Value = JsonUtility.FromJson<TResponse>(
                        request.downloadHandler.text);
                    result.IsSuccess = result.Value != null;
                    if (!result.IsSuccess)
                    {
                        result.ErrorCode = "invalid_response";
                        result.ErrorMessage = "The API response was empty.";
                    }
                }
                catch (Exception)
                {
                    result.ErrorCode = "invalid_response";
                    result.ErrorMessage = "The API response could not be read.";
                }
            }
            else
            {
                ReadError(request, result);
            }

            request.Dispose();
            completed?.Invoke(result);
        }

        private static void ReadError<T>(
            UnityWebRequest request,
            ApiCallResult<T> result)
        {
            result.ErrorCode = request.responseCode == 0
                ? "network_unavailable"
                : "http_error";
            result.ErrorMessage = request.responseCode == 0
                ? "The server could not be reached."
                : "The server rejected the request.";
            string retryAfter = request.GetResponseHeader("Retry-After");
            if (!string.IsNullOrWhiteSpace(retryAfter))
            {
                int.TryParse(retryAfter, out result.RetryAfterSeconds);
            }
            try
            {
                ApiErrorEnvelopeDto envelope =
                    JsonUtility.FromJson<ApiErrorEnvelopeDto>(
                        request.downloadHandler.text);
                if (envelope?.error != null)
                {
                    result.ErrorCode = envelope.error.code;
                    result.ErrorMessage = envelope.error.message;
                }
            }
            catch (Exception)
            {
                // Keep the sanitized transport error. Raw bodies are never logged.
            }
        }

        private void OnDestroy()
        {
            foreach (UnityWebRequest request in activeRequests)
            {
                request.Abort();
                request.Dispose();
            }
            activeRequests.Clear();
        }
    }
}

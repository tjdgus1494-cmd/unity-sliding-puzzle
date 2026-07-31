using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace TilePuzzle
{
    public sealed class AccountOperationResult
    {
        public bool Success;
        public bool Offline;
        public bool PlayerCodeChanged;
        public string PlayerCode;
        public string PreviousPlayerCode;
        public string Message;
        public string ErrorCode;
    }

    public sealed class PlayerAccountService
    {
        private readonly MonoBehaviour coroutineHost;
        private readonly TilePuzzleApiClient apiClient;

        public PlayerAccountService(
            MonoBehaviour coroutineHost,
            TilePuzzleApiClient apiClient)
        {
            this.coroutineHost = coroutineHost;
            this.apiClient = apiClient;
        }

        public void Register(
            bool confirmedIdentityReset,
            Action<AccountOperationResult> completed)
        {
            coroutineHost.StartCoroutine(
                RegisterRoutine(confirmedIdentityReset, completed));
        }

        public void Login(Action<AccountOperationResult> completed)
        {
            coroutineHost.StartCoroutine(LoginRoutine(completed));
        }

        private IEnumerator RegisterRoutine(
            bool confirmedIdentityReset,
            Action<AccountOperationResult> completed)
        {
            if (PlayerSession.HasPersistentIdentity
                && !confirmedIdentityReset)
            {
                completed?.Invoke(IdentityResetConfirmationRequired());
                yield break;
            }

            if (!apiClient.IsConfigured)
            {
                CompleteOfflineRegistration(
                    confirmedIdentityReset,
                    "서버에 연결할 수 없어 오프라인 ID를 발급했습니다.",
                    completed);
                yield break;
            }

            ApiCallResult<AccountResponseDto> response = null;
            RegisterRequestDto request = new RegisterRequestDto
            {
                deviceId = PlayerSession.GetOrCreateDeviceId(),
                clientVersion = Application.version
            };
            yield return apiClient.Send<AccountResponseDto>(
                UnityWebRequest.kHttpVerbPOST,
                "/api/v1/auth/register",
                request,
                null,
                value => response = value);
            if (response != null && response.IsSuccess
                && IsValidAccountResponse(response.Value))
            {
                PlayerSession.SaveServerCredentials(
                    response.Value.playerCode,
                    response.Value.accessToken);
                PlayerSession.ClearRuntimeAuthentication();
                completed?.Invoke(new AccountOperationResult
                {
                    Success = true,
                    PlayerCode = response.Value.playerCode,
                    Message = "새 ID가 발급되었습니다. 로그인 버튼을 눌러주세요."
                });
                yield break;
            }

            if (response == null || response.IsTransient)
            {
                CompleteOfflineRegistration(
                    confirmedIdentityReset,
                    "네트워크가 없어 오프라인 ID를 발급했습니다.",
                    completed);
                yield break;
            }
            completed?.Invoke(Failure(response));
        }

        private IEnumerator LoginRoutine(
            Action<AccountOperationResult> completed)
        {
            if (!PlayerSession.HasValidPlayerId)
            {
                completed?.Invoke(new AccountOperationResult
                {
                    Message = "먼저 ID를 발급해주세요.",
                    ErrorCode = "missing_player_code"
                });
                yield break;
            }

            if (!apiClient.IsConfigured)
            {
                CompleteOfflineLogin(completed);
                yield break;
            }

            if (PlayerSession.HasServerAccessToken)
            {
                ApiCallResult<SessionResponseDto> session = null;
                yield return apiClient.Send<SessionResponseDto>(
                    UnityWebRequest.kHttpVerbGET,
                    "/api/v1/auth/session",
                    null,
                    PlayerSession.ServerAccessToken,
                    value => session = value);
                if (session != null
                    && session.IsSuccess
                    && PlayerSession.IsValidPlayerId(session.Value?.playerCode))
                {
                    PlayerSession.MarkAuthenticated(true);
                    completed?.Invoke(new AccountOperationResult
                    {
                        Success = true,
                        PlayerCode = session.Value.playerCode,
                        Message = "온라인 계정으로 로그인했습니다."
                    });
                    yield break;
                }
                if (session == null || session.IsTransient)
                {
                    CompleteOfflineLogin(completed);
                    yield break;
                }

                PlayerSession.ClearRuntimeAuthentication();
                completed?.Invoke(new AccountOperationResult
                {
                    ErrorCode = session.ErrorCode,
                    Message =
                        "서버 세션을 확인할 수 없습니다. 저장된 ID와 로그인 정보는 "
                        + "삭제하지 않았습니다."
                });
                yield break;
            }

            string previousCode = PlayerSession.PlayerCode;
            ApiCallResult<AccountResponseDto> migration = null;
            MigrateLocalRequestDto request = new MigrateLocalRequestDto
            {
                legacyPlayerCode = previousCode,
                deviceId = PlayerSession.GetOrCreateDeviceId(),
                clientVersion = Application.version
            };
            yield return apiClient.Send<AccountResponseDto>(
                UnityWebRequest.kHttpVerbPOST,
                "/api/v1/auth/migrate-local",
                request,
                null,
                value => migration = value);
            if (migration != null
                && migration.IsSuccess
                && IsValidAccountResponse(migration.Value))
            {
                PlayerSession.SaveServerCredentials(
                    migration.Value.playerCode,
                    migration.Value.accessToken);
                PlayerSession.MarkAuthenticated(true);
                if (migration.Value.wasRenamed)
                {
                    GameRecordRepository.RemapPlayerId(
                        previousCode, migration.Value.playerCode);
                }
                completed?.Invoke(new AccountOperationResult
                {
                    Success = true,
                    PlayerCodeChanged = migration.Value.wasRenamed,
                    PlayerCode = migration.Value.playerCode,
                    PreviousPlayerCode = previousCode,
                    Message = migration.Value.wasRenamed
                        ? $"기존 ID가 중복되어 {migration.Value.playerCode}(으)로 변경되었습니다."
                        : "기존 ID를 온라인 계정에 연결했습니다."
                });
                yield break;
            }

            if (migration == null || migration.IsTransient)
            {
                CompleteOfflineLogin(completed);
                yield break;
            }
            completed?.Invoke(Failure(migration));
        }

        private static void CompleteOfflineLogin(
            Action<AccountOperationResult> completed)
        {
            PlayerSession.AuthenticateWithSavedId();
            completed?.Invoke(new AccountOperationResult
            {
                Success = true,
                Offline = true,
                PlayerCode = PlayerSession.PlayerCode,
                Message = "오프라인으로 로그인했습니다. 기록은 나중에 동기화됩니다."
            });
        }

        private static void CompleteOfflineRegistration(
            bool confirmedIdentityReset,
            string message,
            Action<AccountOperationResult> completed)
        {
            string offlineId = PlayerSession.CreateAndSaveNewId(
                confirmedIdentityReset);
            if (string.IsNullOrWhiteSpace(offlineId))
            {
                completed?.Invoke(IdentityResetConfirmationRequired());
                return;
            }

            completed?.Invoke(new AccountOperationResult
            {
                Success = true,
                Offline = true,
                PlayerCode = offlineId,
                Message = message
            });
        }

        private static AccountOperationResult
            IdentityResetConfirmationRequired()
        {
            return new AccountOperationResult
            {
                ErrorCode = "identity_reset_confirmation_required",
                Message =
                    "기존 계정을 새 ID로 초기화하려면 확인 버튼을 한 번 더 눌러 주세요."
            };
        }

        private static bool IsValidAccountResponse(AccountResponseDto response)
        {
            return response != null
                   && PlayerSession.IsValidPlayerId(response.playerCode)
                   && string.IsNullOrWhiteSpace(response.accessToken) == false;
        }

        private static AccountOperationResult Failure<T>(
            ApiCallResult<T> response)
        {
            return new AccountOperationResult
            {
                ErrorCode = response?.ErrorCode ?? "unknown_error",
                Message = string.IsNullOrWhiteSpace(response?.ErrorMessage)
                    ? "요청을 완료할 수 없습니다."
                    : response.ErrorMessage
            };
        }
    }
}

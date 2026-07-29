using UnityEngine;

namespace TilePuzzle
{
    [DefaultExecutionOrder(-10000)]
    public sealed class TilePuzzleNetworkRuntime : MonoBehaviour
    {
        private static TilePuzzleNetworkRuntime instance;
        private TilePuzzleApiClient apiClient;

        public static TilePuzzleNetworkRuntime Instance
        {
            get
            {
                EnsureCreated();
                return instance;
            }
        }

        public PlayerAccountService Accounts { get; private set; }
        public GameRecordSyncService RecordSync { get; private set; }
        public RemoteLeaderboardService Leaderboards { get; private set; }
        public bool IsApiConfigured => apiClient != null && apiClient.IsConfigured;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureCreated()
        {
            if (instance != null)
            {
                return;
            }
            GameObject host = new GameObject("TilePuzzleNetworkRuntime");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<TilePuzzleNetworkRuntime>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);

            ApiSettings settings = Resources.Load<ApiSettings>("ApiSettings");
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<ApiSettings>();
                settings.hideFlags = HideFlags.HideAndDontSave;
            }

            apiClient = gameObject.AddComponent<TilePuzzleApiClient>();
            apiClient.Initialize(settings);
            Accounts = new PlayerAccountService(this, apiClient);
            RecordSync = new GameRecordSyncService(this, apiClient);
            Leaderboards = new RemoteLeaderboardService(apiClient);
            GameRecordSyncStateRepository.Load();
        }

        public void OnAccountAuthenticated()
        {
            RecordSync.EnsureAllLocalRecordsTracked();
            RecordSync.RequestSync();
        }
    }
}

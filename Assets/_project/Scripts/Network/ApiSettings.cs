using System;
using UnityEngine;

namespace TilePuzzle
{
    [CreateAssetMenu(
        fileName = "ApiSettings",
        menuName = "Tile Puzzle/API Settings")]
    public sealed class ApiSettings : ScriptableObject
    {
        [SerializeField] private string baseUrl = string.Empty;
        [SerializeField, Min(1)] private int requestTimeoutSeconds = 10;
        [SerializeField] private bool allowInsecureLocalhostInEditor = true;

        public string BaseUrl => (baseUrl ?? string.Empty).Trim().TrimEnd('/');
        public int RequestTimeoutSeconds => Mathf.Max(1, requestTimeoutSeconds);
        public bool AllowInsecureLocalhostInEditor =>
            allowInsecureLocalhostInEditor;
        public bool IsConfigured => Uri.TryCreate(
            BaseUrl, UriKind.Absolute, out _);

        public bool TryGetValidatedBaseUrl(out string validatedUrl)
        {
            validatedUrl = string.Empty;
            if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out Uri uri))
            {
                return false;
            }

            if (string.Equals(
                    uri.Scheme, Uri.UriSchemeHttps,
                    StringComparison.OrdinalIgnoreCase))
            {
                validatedUrl = BaseUrl;
                return true;
            }

            bool localHost = uri.IsLoopback
                             || string.Equals(
                                 uri.Host, "localhost",
                                 StringComparison.OrdinalIgnoreCase);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (allowInsecureLocalhostInEditor
                && localHost
                && string.Equals(
                    uri.Scheme, Uri.UriSchemeHttp,
                    StringComparison.OrdinalIgnoreCase))
            {
                validatedUrl = BaseUrl;
                return true;
            }
#endif
            return false;
        }
    }
}

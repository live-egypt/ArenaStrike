using System;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Validates WebSocket endpoints before transport startup. Production builds
    /// must use WSS; cleartext WS is allowed only when the caller explicitly
    /// identifies an Editor or Development Build.
    /// </summary>
    public static class ServerUrlPolicy
    {
        public static bool AllowsInsecureDevelopmentTransport(
            bool isEditor,
            bool isDevelopmentBuild,
            bool isMobilePlatform)
        {
            // Android cleartext traffic is disabled in the manifest for all configurations.
            // Keep ws:// on the Editor and desktop Development Builds only.
            return isEditor || (isDevelopmentBuild && !isMobilePlatform);
        }

        public static bool IsAllowedWebSocketUrl(string serverUrl, bool allowInsecureDevelopmentTransport)
        {
            if (!TryParseWebSocketUrl(serverUrl, out Uri uri))
            {
                return false;
            }

            return string.Equals(uri.Scheme, "wss", StringComparison.OrdinalIgnoreCase) ||
                allowInsecureDevelopmentTransport;
        }

        /// <summary>
        /// Identifies a local endpoint for the mobile offline-trial fallback.
        /// This is client startup routing only; it does not affect game authority.
        /// </summary>
        public static bool IsLoopbackWebSocketUrl(string serverUrl)
        {
            return TryParseWebSocketUrl(serverUrl, out Uri uri) && uri.IsLoopback;
        }

        private static bool TryParseWebSocketUrl(string serverUrl, out Uri uri)
        {
            uri = null;
            if (string.IsNullOrWhiteSpace(serverUrl) ||
                !Uri.TryCreate(serverUrl, UriKind.Absolute, out uri))
            {
                return false;
            }

            if (!string.Equals(uri.Scheme, "ws", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Scheme, "wss", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(uri.Host) ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Fragment))
            {
                return false;
            }

            return true;
        }
    }
}

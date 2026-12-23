using System;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Strictly identifies local WebSocket endpoints for the mobile offline-trial fallback.
    /// This is client startup routing only; it does not affect online game authority.
    /// </summary>
    public static class ServerUrlPolicy
    {
        public static bool IsLoopbackWebSocketUrl(string serverUrl)
        {
            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                return false;
            }

            if (!Uri.TryCreate(serverUrl, UriKind.Absolute, out Uri uri))
            {
                return false;
            }

            if (!string.Equals(uri.Scheme, "ws", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Scheme, "wss", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                return false;
            }

            return uri.IsLoopback;
        }
    }
}

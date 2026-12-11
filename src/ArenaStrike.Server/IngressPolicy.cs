namespace ArenaStrike.Server
{
    /// <summary>
    /// Pure ingress admission rules, kept free of HTTP types so they are
    /// unit-testable without starting Kestrel.
    /// </summary>
    public static class IngressPolicy
    {
        /// <summary>
        /// Decides whether a WebSocket handshake may proceed based on the
        /// Origin header. Rules:
        /// - Allowlist not configured (null/empty): allow, policy is opt-in.
        /// - Allowlist "*" : allow every origin, including garbage values.
        /// - Origin header missing or empty: allow. Native clients (Unity,
        ///   tools) do not send Origin; only browsers do.
        /// - Otherwise the origin must match an entry exactly on
        ///   scheme-class (http/ws are insecure, https/wss are secure),
        ///   host (case-insensitive), and port (default ports normalized).
        /// Origin entries with a path are invalid and never match.
        /// </summary>
        public static bool IsOriginAllowed(string? origin, string? allowedOriginsConfig)
        {
            if (string.IsNullOrWhiteSpace(allowedOriginsConfig))
            {
                return true;
            }

            string trimmedConfig = allowedOriginsConfig.Trim();
            if (trimmedConfig == "*")
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(origin))
            {
                return true;
            }

            if (!TryParseOrigin(origin, out string requestSchemeClass, out string requestHost, out int requestPort))
            {
                return false;
            }

            foreach (string entry in trimmedConfig.Split(EntrySeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (entry == "*")
                {
                    return true;
                }
                if (!TryParseOrigin(entry, out string allowedSchemeClass, out string allowedHost, out int allowedPort))
                {
                    continue;
                }
                if (string.Equals(allowedHost, requestHost, StringComparison.OrdinalIgnoreCase)
                    && allowedPort == requestPort
                    && string.Equals(allowedSchemeClass, requestSchemeClass, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryParseOrigin(string value, out string schemeClass, out string host, out int port)
        {
            schemeClass = string.Empty;
            host = string.Empty;
            port = 0;

            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(uri.PathAndQuery) && uri.PathAndQuery != "/")
            {
                return false;
            }

            bool isSecure = uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeWss;
            bool isInsecure = uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeWs;
            if (!isSecure && !isInsecure)
            {
                return false;
            }

            if (string.IsNullOrEmpty(uri.Host))
            {
                return false;
            }

            schemeClass = isSecure ? "secure" : "insecure";
            host = uri.Host;
            port = uri.IsDefaultPort ? (isSecure ? 443 : 80) : uri.Port;
            return true;
        }

        private static readonly char[] EntrySeparators = { ',' };
    }
}

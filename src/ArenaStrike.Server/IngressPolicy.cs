namespace ArenaStrike.Server
{
    /// <summary>
    /// Pure ingress admission rules, kept free of HTTP types so they are
    /// unit-testable without starting Kestrel.
    /// </summary>
    public static class IngressPolicy
    {
        /// <summary>
        /// Decides whether a WebSocket handshake may proceed based on Origin.
        /// A missing Origin is allowed for native clients that do not send it.
        /// A present Origin requires an explicit exact-origin allowlist.
        /// Wildcards are rejected; Origin validation is not authentication.
        /// </summary>
        public static bool IsOriginAllowed(string? origin, string? allowedOriginsConfig)
        {
            // Native Unity/tools clients may omit Origin. This is a transport
            // distinction only; it does not authenticate or authorize a client.
            if (string.IsNullOrWhiteSpace(origin))
            {
                return true;
            }

            // Fail closed for browser requests when the operator forgot to
            // configure an allowlist. Never silently disable CSWSH protection.
            if (string.IsNullOrWhiteSpace(allowedOriginsConfig))
            {
                return false;
            }

            string trimmedConfig = allowedOriginsConfig.Trim();
            if (trimmedConfig == "*")
            {
                return false;
            }

            if (!TryParseOrigin(origin, out string requestSchemeClass, out string requestHost, out int requestPort))
            {
                return false;
            }

            foreach (string entry in trimmedConfig.Split(EntrySeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // Wildcard entries are deliberately not accepted. Operators
                // must enumerate exact browser origins.
                if (entry == "*" || !TryParseOrigin(entry, out string allowedSchemeClass, out string allowedHost, out int allowedPort))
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

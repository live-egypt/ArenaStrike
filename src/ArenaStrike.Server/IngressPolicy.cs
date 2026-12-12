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
        /// A present browser Origin requires an explicit exact-origin allowlist.
        /// Scheme, host and effective port must match exactly. Wildcards are
        /// rejected; Origin validation is not authentication.
        /// </summary>
        public static bool IsOriginAllowed(string? origin, string? allowedOriginsConfig)
        {
            // Native Unity/tools clients may omit Origin. This is a transport
            // distinction only; it does not authenticate or authorize a client.
            if (origin is null)
            {
                return true;
            }

            // A present but empty/whitespace Origin is malformed, not a
            // native-client handshake with the header omitted.
            if (string.IsNullOrWhiteSpace(origin))
            {
                return false;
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

            if (!TryParseOrigin(origin, out string requestScheme, out string requestHost, out int requestPort))
            {
                return false;
            }

            foreach (string entry in trimmedConfig.Split(EntrySeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                // Wildcard entries are deliberately not accepted. Operators
                // must enumerate exact browser origins.
                if (entry == "*" || !TryParseOrigin(entry, out string allowedScheme, out string allowedHost, out int allowedPort))
                {
                    continue;
                }

                if (string.Equals(allowedHost, requestHost, StringComparison.OrdinalIgnoreCase)
                    && allowedPort == requestPort
                    && string.Equals(allowedScheme, requestScheme, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryParseOrigin(string value, out string scheme, out string host, out int port)
        {
            scheme = string.Empty;
            host = string.Empty;
            port = 0;

            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri))
            {
                return false;
            }
            // RFC 6454/browser Origin serialization contains only scheme,
            // host and optional port. Credentials, path, query and fragment
            // are not valid Origin components; reject them rather than
            // allowing Uri normalization to hide malformed input.
            int schemeSeparator = value.IndexOf("://", StringComparison.Ordinal);
            if (schemeSeparator <= 0
                || value.IndexOfAny(InvalidOriginAuthorityCharacters, schemeSeparator + 3) >= 0
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !string.IsNullOrEmpty(uri.Fragment)
                || !string.IsNullOrEmpty(uri.Query))
            {
                // Check the original text as well as Uri's parsed components:
                // Uri normalizes an absent path and an explicit "/" to the
                // same AbsolutePath value, but Origin serialization has no path.
                return false;
            }

            // Browser Origin uses the page's HTTP(S) origin. Do not treat
            // ws/wss as aliases: origin schemes must match exactly.
            bool isSecure = uri.Scheme == Uri.UriSchemeHttps;
            bool isInsecure = uri.Scheme == Uri.UriSchemeHttp;
            if (!isSecure && !isInsecure)
            {
                return false;
            }

            if (string.IsNullOrEmpty(uri.Host))
            {
                return false;
            }

            scheme = isSecure ? Uri.UriSchemeHttps : Uri.UriSchemeHttp;
            host = uri.Host;
            port = uri.IsDefaultPort ? (isSecure ? 443 : 80) : uri.Port;
            return true;
        }

        private static readonly char[] InvalidOriginAuthorityCharacters = { '/', '?', '#', '@', '\\\\' };
        private static readonly char[] EntrySeparators = { ',' };
    }
}

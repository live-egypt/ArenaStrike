using Microsoft.Extensions.Configuration;

namespace ArenaStrike.Server
{
    /// <summary>
    /// Reads proxy allowlists from either indexed configuration arrays
    /// (KnownProxies:0, KnownNetworks:0) or a comma-separated scalar.
    /// </summary>
    public static class ForwardedHeadersConfig
    {
        public static string[] ReadEntries(IConfiguration configuration, string key)
        {
            IConfigurationSection section = configuration.GetSection(key);
            if (!string.IsNullOrWhiteSpace(section.Value))
            {
                return section.Value.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }

            return section.GetChildren()
                .Select(child => child.Value)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value!.Trim())
                .ToArray();
        }
    }
}

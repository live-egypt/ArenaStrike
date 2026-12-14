using System.Collections.Generic;
using ArenaStrike.Server;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class ForwardedHeadersConfigTests
    {
        [Test]
        public void ReadEntries_ReadsIndexedProxyAndNetworkArrays()
        {
            var values = new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownProxies:0"] = "10.0.0.5",
                ["ForwardedHeaders:KnownProxies:1"] = "192.0.2.10",
                ["ForwardedHeaders:KnownNetworks:0"] = "10.0.0.0/8"
            };
            IConfiguration config = new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();

            Assert.That(
                ForwardedHeadersConfig.ReadEntries(config, "ForwardedHeaders:KnownProxies"),
                Is.EqualTo(new[] { "10.0.0.5", "192.0.2.10" }));
            Assert.That(
                ForwardedHeadersConfig.ReadEntries(config, "ForwardedHeaders:KnownNetworks"),
                Is.EqualTo(new[] { "10.0.0.0/8" }));
        }

        [Test]
        public void ReadEntries_SupportsCommaSeparatedScalar()
        {
            var values = new Dictionary<string, string?>
            {
                ["ForwardedHeaders:KnownProxies"] = "10.0.0.5, 192.0.2.10"
            };
            IConfiguration config = new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();

            Assert.That(
                ForwardedHeadersConfig.ReadEntries(config, "ForwardedHeaders:KnownProxies"),
                Is.EqualTo(new[] { "10.0.0.5", "192.0.2.10" }));
        }

        [Test]
        public void ReadEntries_MissingSectionReturnsEmpty()
        {
            IConfiguration config = new ConfigurationBuilder().Build();

            Assert.That(
                ForwardedHeadersConfig.ReadEntries(config, "ForwardedHeaders:KnownProxies"),
                Is.Empty);
        }
    }
}

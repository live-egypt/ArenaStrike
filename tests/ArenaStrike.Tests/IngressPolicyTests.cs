using ArenaStrike.Server;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class IngressPolicyTests
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void AllowlistNotConfigured_AllowsAnyOrigin(string? config)
        {
            Assert.That(IngressPolicy.IsOriginAllowed("https://evil.example", config), Is.True);
        }

        [TestCase("https://good.example", "https://good.example", ExpectedResult = true)]
        [TestCase("https://good.example", "wss://good.example", ExpectedResult = true)]
        [TestCase("http://good.example", "ws://good.example", ExpectedResult = true)]
        [TestCase("ws://good.example:80", "http://good.example", ExpectedResult = true)]
        [TestCase("https://good.example:443", "https://good.example", ExpectedResult = true)]
        [TestCase("https://good.example", "https://GOOD.example", ExpectedResult = true)]
        [TestCase("https://good.example:8443", "https://good.example:8443", ExpectedResult = true)]
        [TestCase("https://good.example", "https://evil.example", ExpectedResult = false)]
        [TestCase("https://good.example", "https://good.example:8443", ExpectedResult = false)]
        [TestCase("http://good.example", "https://good.example", ExpectedResult = false)]
        [TestCase("https://good.example", "http://good.example", ExpectedResult = false)]
        [TestCase("https://evil.example", "https://good.example,https://other.example", ExpectedResult = false)]
        [TestCase("https://other.example", "https://good.example,https://other.example", ExpectedResult = true)]
        [TestCase("not a url", "https://good.example", ExpectedResult = false)]
        [TestCase("file:///etc/passwd", "https://good.example", ExpectedResult = false)]
        [TestCase("https://good.example/path", "https://good.example", ExpectedResult = false)]
        public bool OriginMatching(string origin, string config)
        {
            return IngressPolicy.IsOriginAllowed(origin, config);
        }

        [TestCase("https://good.example")]
        [TestCase("https://good.example, https://other.example")]
        public void MissingOriginHeader_IsNonBrowserClient_Allowed(string config)
        {
            Assert.That(IngressPolicy.IsOriginAllowed(null, config), Is.True);
            Assert.That(IngressPolicy.IsOriginAllowed("", config), Is.True);
            Assert.That(IngressPolicy.IsOriginAllowed("   ", config), Is.True);
        }

        [TestCase("*", "https://anything.example", ExpectedResult = true)]
        [TestCase("*, https://good.example", "https://anything.example", ExpectedResult = true)]
        [TestCase("https://good.example,*", "https://anything.example", ExpectedResult = true)]
        public bool Wildcard_AllowsAnyOrigin(string config, string origin)
        {
            return IngressPolicy.IsOriginAllowed(origin, config);
        }
    }
}

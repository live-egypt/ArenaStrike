#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using NUnit.Framework;

namespace ArenaStrike.Client.Tests
{
    public sealed class ServerUrlPolicyTests
    {
        [Test]
        public void AllowsInsecureTransportOnlyInEditorOrDesktopDevelopmentBuilds()
        {
            Assert.IsTrue(ServerUrlPolicy.AllowsInsecureDevelopmentTransport(true, false, false));
            Assert.IsTrue(ServerUrlPolicy.AllowsInsecureDevelopmentTransport(false, true, false));
            Assert.IsFalse(ServerUrlPolicy.AllowsInsecureDevelopmentTransport(false, true, true));
            Assert.IsFalse(ServerUrlPolicy.AllowsInsecureDevelopmentTransport(false, false, false));
        }

        [Test]
        public void MobileDevelopmentBuildStillRequiresWss()
        {
            bool allowInsecure = ServerUrlPolicy.AllowsInsecureDevelopmentTransport(false, true, true);
            Assert.IsFalse(ServerUrlPolicy.IsAllowedWebSocketUrl("ws://192.168.1.10:8080/ws", allowInsecure));
            Assert.IsTrue(ServerUrlPolicy.IsAllowedWebSocketUrl("wss://arena.example.com/ws", allowInsecure));
        }

        [Test]
        public void RequiresWssOutsideDevelopmentBuilds()
        {
            Assert.IsTrue(ServerUrlPolicy.IsAllowedWebSocketUrl("wss://arena.example.com/ws", false));
            Assert.IsFalse(ServerUrlPolicy.IsAllowedWebSocketUrl("ws://arena.example.com/ws", false));
            Assert.IsFalse(ServerUrlPolicy.IsAllowedWebSocketUrl("ws://192.168.1.10:8080/ws", false));
        }

        [Test]
        public void AllowsPlainWebSocketsOnlyWhenDevelopmentTransportIsEnabled()
        {
            Assert.IsTrue(ServerUrlPolicy.IsAllowedWebSocketUrl("ws://localhost:8080/ws", true));
            Assert.IsTrue(ServerUrlPolicy.IsAllowedWebSocketUrl("ws://192.168.1.10:8080/ws", true));
            Assert.IsFalse(ServerUrlPolicy.IsAllowedWebSocketUrl("http://localhost:8080/ws", true));
            Assert.IsFalse(ServerUrlPolicy.IsAllowedWebSocketUrl("wss://user:password@arena.example.com/ws", true));
            Assert.IsFalse(ServerUrlPolicy.IsAllowedWebSocketUrl("wss://arena.example.com/ws#fragment", true));
        }

        [Test]
        public void RecognizesLocalhostWebSocketUrls()
        {
            Assert.IsTrue(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://localhost:8080/ws"));
            Assert.IsTrue(ServerUrlPolicy.IsLoopbackWebSocketUrl("wss://localhost:8443/ws"));
        }

        [Test]
        public void RecognizesIpv4AndIpv6LoopbackAddresses()
        {
            Assert.IsTrue(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://127.0.0.1:8080/ws"));
            Assert.IsTrue(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://[::1]:8080/ws"));
        }

        [Test]
        public void DoesNotTreatLookalikeHostnamesAsLoopback()
        {
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://localhost.attacker.example:8080/ws"));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://attacker-localhost:8080/ws"));
        }

        [Test]
        public void RejectsNonWebSocketSchemesAndNonLoopbackHosts()
        {
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("http://localhost:8080/ws"));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("https://localhost:8443/ws"));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://192.0.2.10:8080/ws"));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://0.0.0.0:8080/ws"));
        }

        [Test]
        public void RejectsMalformedEmptyAndCredentialBearingUrls()
        {
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl(null));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl(""));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("   "));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("not a URL"));
            Assert.IsFalse(ServerUrlPolicy.IsLoopbackWebSocketUrl("ws://user:password@localhost:8080/ws"));
        }
    }
}
#endif

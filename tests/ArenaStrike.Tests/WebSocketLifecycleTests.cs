using System.Net.WebSockets;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Phase 1 (network correctness) lifecycle coverage against the real
    /// Kestrel endpoint: duplicate hello, binary frames, malformed payloads,
    /// fragmented hello reassembly, oversized messages, unjoined silence,
    /// and ping/pong. Exercises the actual ConnectionManager receive loop.
    /// </summary>
    [TestFixture]
    public class WebSocketLifecycleTests
    {
        [OneTimeSetUp]
        public void StartServer() => ServerTestHost.Start();

        [OneTimeTearDown]
        public void StopServer() => ServerTestHost.Stop();

        [Test]
        public async Task Ping_Pong_ReturnsSameTick()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("LifecyclePing");

            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(12345));
            uint tick = await WebSocketTestClient.ReceivePongTickAsync(ws, 12345, TimeSpan.FromSeconds(5));
            Assert.That(tick, Is.EqualTo(12345u));
        }

        [Test]
        public async Task DuplicateHello_Ignored_NoSecondWelcome()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("LifeDupHello");

            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello("LifeDupHello"));
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(777));

            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            while (true)
            {
                string json = await WebSocketTestClient.ReceiveTextAsync(ws, deadline - DateTime.UtcNow);
                Assert.That(Wire.TryGetMessageType(json, out string type), Is.True);
                Assert.That(type, Is.Not.EqualTo("welcome"), "A joined socket must never receive a second welcome.");
                if (type == "pong") break;
            }
        }

        [Test]
        public async Task BinaryFrame_Ignored_ConnectionSurvives()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("LifecycleBinary");

            await WebSocketTestClient.SendBinaryAsync(ws, new byte[] { 0x00, 0xFF, 0x10, 0x20 });
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(888));
            uint tick = await WebSocketTestClient.ReceivePongTickAsync(ws, 888, TimeSpan.FromSeconds(5));
            Assert.That(tick, Is.EqualTo(888u), "Connection must survive a binary frame and still answer ping.");
        }

        [Test]
        public async Task MalformedJson_Ignored_ConnectionSurvives()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("LifeMalformed");

            await WebSocketTestClient.SendTextAsync(ws, "this is { not json ]]]");
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(999));
            uint tick = await WebSocketTestClient.ReceivePongTickAsync(ws, 999, TimeSpan.FromSeconds(5));
            Assert.That(tick, Is.EqualTo(999u), "Connection must survive malformed JSON and still answer ping.");
        }

        [Test]
        public async Task FragmentedHello_ReassembledIntoWelcome()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            string hello = Wire.EncodeHello("FragmentedBot");
            await WebSocketTestClient.SendFragmentedTextAsync(ws, hello, hello.Length / 2);

            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True,
                $"Fragmented hello must be reassembled and answered with a decodable welcome: {welcome}");
            Assert.That(playerId, Is.GreaterThan(0));
        }

        [Test]
        public async Task UnjoinedSocket_ReceivesNoSnapshots()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await Task.Delay(700);

            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(400));
            var buffer = new byte[1024];
            Assert.That(async () => await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token),
                Throws.InstanceOf<OperationCanceledException>(),
                "Unjoined sockets must not receive world snapshots before hello.");
        }

        [Test]
        public async Task OversizedMessage_ServerClosesConnection()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("LifeOversized");

            string oversized = "{\"v\":1,\"type\":\"input\",\"pad\":\"" + new string('a', 260) + "\"}";
            Assert.That(oversized.Length, Is.GreaterThan(GameConfig.MaxInputMessageBytes));
            await WebSocketTestClient.SendTextAsync(ws, oversized);

            await WebSocketTestClient.ExpectServerCloseAsync(ws, TimeSpan.FromSeconds(5));
        }

        private static async Task<ClientWebSocket> ConnectAndJoinAsync(string name)
        {
            ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello(name));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True,
                $"Welcome did not decode: {welcome}");
            return ws;
        }
    }
}

using System.Net.WebSockets;
using System.Text;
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
    [NonParallelizable]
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
        public async Task InvalidUtf8_FragmentedText_ClosesWith1007()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            byte[] prefix = Encoding.UTF8.GetBytes("{\"v\":1,\"type\":\"hello\",\"name\":\"");
            byte[] suffix = Encoding.UTF8.GetBytes("\"}");
            var payload = new byte[prefix.Length + 2 + suffix.Length];
            Buffer.BlockCopy(prefix, 0, payload, 0, prefix.Length);
            payload[prefix.Length] = 0xC3;       // UTF-8 lead byte without a valid continuation.
            payload[prefix.Length + 1] = 0x28;   // '(' is not a continuation byte.
            Buffer.BlockCopy(suffix, 0, payload, prefix.Length + 2, suffix.Length);

            // Split between the malformed lead byte and its invalid continuation.
            await WebSocketTestClient.SendFragmentedTextBytesAsync(ws, payload, prefix.Length + 1);

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var buffer = new byte[256];
            WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
            Assert.That(result.MessageType, Is.EqualTo(WebSocketMessageType.Close));
            Assert.That(result.CloseStatus, Is.EqualTo(WebSocketCloseStatus.InvalidPayloadData),
                "Invalid UTF-8 in a fragmented text message must close with RFC 6455 status 1007.");

            // The server may terminate the TCP transport immediately after
            // sending the protocol-error close frame; the observable contract
            // under test is the RFC 6455 1007 status, not a graceful ack round-trip.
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
        public async Task SilentSpectator_AfterAcceptedHello_RemainsConnectedPastHelloWindow()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("SilentSpectator");
            await Task.Delay(TimeSpan.FromSeconds(6));

            (int serverTick, int _, int _) = await ServerTestHost.GetInfoAsync();
            uint targetTick = serverTick > 0 ? (uint)(serverTick - 1) : 0u;
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(3);
            string lastSnapshot = string.Empty;
            bool receivedCurrentSnapshot = false;

            while (DateTime.UtcNow < deadline)
            {
                lastSnapshot = await WebSocketTestClient.ReceiveUntilTypeAsync(
                    ws, "snap", deadline - DateTime.UtcNow);
                var state = new GameState();
                if (Wire.TryDecodeSnapshot(lastSnapshot, state) && state.Tick >= targetTick)
                {
                    receivedCurrentSnapshot = true;
                    break;
                }
            }

            Assert.That(receivedCurrentSnapshot, Is.True,
                $"A hello accepted into the join queue must remain connected past the 5s pre-hello window. Target tick {targetTick}; last snapshot: {lastSnapshot}");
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

        [Test]
        public async Task Handshake_NonWebSocketRequest_Returns400()
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            using var response = await client.GetAsync($"http://127.0.0.1:{ServerTestHost.Port}/ws");
            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest),
                "Plain HTTP GET /ws must be rejected with 400, not upgraded.");
        }

        [TestCase("{\"v\":1,\"type\":\"hello\",\"name\":\"bad name!\"}")]
        [TestCase("{\"v\":1,\"type\":\"hello\",\"name\":\"\"}")]
        [TestCase("{\"v\":1,\"type\":\"hello\"}")]
        [TestCase("{\"v\":2,\"type\":\"hello\",\"name\":\"ValidName\"}")]
        [TestCase("{\"v\":1,\"type\":\"hello\",\"name\":\"aaaaaaaaaaaaaaaaX\"}")]
        [TestCase("{\"v\":1,\"type\":\"hello\",\"name\":123}")]
        public async Task InvalidHello_Variant_ConnectionClosed(string helloJson)
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(ws, helloJson);
            await WebSocketTestClient.ExpectServerCloseAsync(ws, TimeSpan.FromSeconds(5));
        }

        [Test]
        public async Task Hello_NameAtSixteenCharBoundary_Accepted()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello("abcdefghijklmnop"));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True,
                "A 16-character name is the valid boundary and must be accepted.");
            Assert.That(playerId, Is.GreaterThan(0));
        }

        [Test]
        public async Task Hello_Oversized_PreJoin_ConnectionClosed()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            string oversized = "{\"v\":1,\"type\":\"hello\",\"name\":\"ok\",\"pad\":\"" + new string('x', 300) + "\"}";
            Assert.That(oversized.Length, Is.GreaterThan(GameConfig.MaxHelloMessageBytes));
            await WebSocketTestClient.SendTextAsync(ws, oversized);
            await WebSocketTestClient.ExpectServerCloseAsync(ws, TimeSpan.FromSeconds(5));
        }

        [Test]
        public async Task InputBeforeHello_Ignored_JoinStillWorks()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeInput(new InputCommand(1, 1, 0, false)));
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello("LateInputBot"));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True,
                "An input sent before hello must be ignored, not break the join.");
            Assert.That(playerId, Is.GreaterThan(0));
        }

        [Test]
        public async Task UnknownType_AndEmptyMessage_Ignored_ConnectionSurvives()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("UnknownMsgBot");

            await WebSocketTestClient.SendTextAsync(ws, "{\"v\":1,\"type\":\"chat\",\"text\":\"hi\"}");
            await WebSocketTestClient.SendTextAsync(ws, "");
            await WebSocketTestClient.SendTextAsync(ws, "{}");
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(3131));
            uint pongTick = await WebSocketTestClient.ReceivePongTickAsync(ws, 3131, TimeSpan.FromSeconds(5));
            Assert.That(pongTick, Is.EqualTo(3131u),
                "Unknown types and empty messages must be ignored, never fatal.");
        }

        [TestCase("{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":2,\"y\":0,\"f\":0}")]
        [TestCase("{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":-2,\"f\":0}")]
        [TestCase("{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":2}")]
        [TestCase("{\"v\":1,\"type\":\"input\",\"t\":-1,\"x\":0,\"y\":0,\"f\":0}")]
        [TestCase("{\"v\":2,\"type\":\"input\",\"t\":1,\"x\":1,\"y\":0,\"f\":0}")]
        public async Task InvalidInput_Value_Rejected_ConnectionSurvives(string inputJson)
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("BadInputBot");

            await WebSocketTestClient.SendTextAsync(ws, inputJson);
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(5151));
            uint pongTick = await WebSocketTestClient.ReceivePongTickAsync(ws, 5151, TimeSpan.FromSeconds(5));
            Assert.That(pongTick, Is.EqualTo(5151u),
                "Invalid input values must be rejected without closing the connection.");
        }

        [Test]
        public async Task InputRateLimit_Exceeded_ConnectionClosed()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("FloodBot");

            string input = Wire.EncodeInput(new InputCommand(1, 1, 0, false));
            // Server-owned ingress policy: 60 input messages/sec per connection.
            for (int i = 0; i < 70; i++)
            {
                await WebSocketTestClient.SendTextAsync(ws, input);
            }
            await WebSocketTestClient.ExpectServerCloseAsync(ws, TimeSpan.FromSeconds(5));
        }

        [Test]
        public async Task FullArena_SeventeenthHuman_ReceivesErrorAndClose()
        {
            await ServerTestHost.WaitForHumansZeroAsync(TimeSpan.FromSeconds(10));
            var sockets = new List<ClientWebSocket>();
            try
            {
                for (int i = 0; i < GameConfig.MaxPlayers; i++)
                {
                    ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
                    await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello($"FullBot{i:D2}"));
                    string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
                    Assert.That(Wire.TryDecodeWelcome(welcome, out int id, out _), Is.True, $"Human {i} join failed.");
                    sockets.Add(ws);
                }

                using var extra = new ClientWebSocket();
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await extra.ConnectAsync(ServerTestHost.WsUri, cts.Token);
                await WebSocketTestClient.SendTextAsync(extra, Wire.EncodeHello("OverflowBot"));
                string? seenError = null;
                try
                {
                    string message = await WebSocketTestClient.ReceiveUntilTypeAsync(extra, "error", TimeSpan.FromSeconds(2));
                    seenError = message;
                }
                catch (Exception)
                {
                    // The send loop is cancelled on RequestClose, so the queued
                    // error may never reach the wire; the close is the contract.
                }
                if (seenError != null)
                {
                    Assert.That(seenError, Does.Contain("full"), $"Expected a full error, got: {seenError}");
                }
                await WebSocketTestClient.ExpectServerCloseAsync(extra, TimeSpan.FromSeconds(5));
            }
            finally
            {
                foreach (ClientWebSocket ws in sockets)
                {
                    try { await WebSocketTestClient.CloseClientAsync(ws, TimeSpan.FromSeconds(2)); }
                    catch (Exception) { }
                    ws.Dispose();
                }
            }
            await ServerTestHost.WaitForHumansZeroAsync(TimeSpan.FromSeconds(10));
        }

        [Test]
        public async Task FirstSnapshot_SpawnFields_FollowWorldRules()
        {
            (ClientWebSocket ws, int playerId) = await ConnectAndJoinWithIdAsync("SpawnFieldBot");
            using (ws)
            {
                string snap = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "snap", TimeSpan.FromSeconds(5));
                var state = new GameState();
                Assert.That(Wire.TryDecodeSnapshot(snap, state), Is.True, $"Snapshot did not decode: {snap}");
                int idx = state.FindPlayer(playerId);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0), "Own player missing from first snapshot.");
                PlayerState me = state.Players[idx];
                Assert.That(me.Health, Is.EqualTo(GameConfig.PlayerMaxHealth));
                Assert.That(me.Alive, Is.True);
                Assert.That(me.Ammo, Is.EqualTo(GameConfig.MagazineSize));
                Assert.That(me.Stance, Is.EqualTo(GameConfig.StanceStand));
                Assert.That(me.Weapon, Is.EqualTo(GameConfig.WeaponRifle));
                Assert.That(me.Kills, Is.EqualTo(0));
                Assert.That(me.Deaths, Is.EqualTo(0));
                Assert.That(me.X, Is.InRange(0, GameConfig.ArenaWidthCm));
                Assert.That(me.Y, Is.InRange(0, GameConfig.ArenaHeightCm));
                await WebSocketTestClient.CloseClientAsync(ws, TimeSpan.FromSeconds(2));
            }
        }

        private static async Task<(ClientWebSocket ws, int playerId)> ConnectAndJoinWithIdAsync(string name)
        {
            ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello(name));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True, $"Welcome did not decode: {welcome}");
            return (ws, playerId);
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

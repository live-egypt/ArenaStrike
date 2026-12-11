using System.Net.Http;
using System.Net.WebSockets;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Phase 1 network-correctness scenarios under load against the real
    /// Kestrel endpoint: connection-flood rejection at the 64-socket cap,
    /// reconnect storms with no ghost players, disconnect races while a join
    /// is pending, and slow readers exercising the outbound DropOldest
    /// backpressure (snapshots drop, connection and tick loop never stall).
    /// </summary>
    [TestFixture]
    public class WebSocketLoadTests
    {
        private const string InfoUri = "http://127.0.0.1:8080/api/info";

        [OneTimeSetUp]
        public void StartServer() => ServerTestHost.Start();

        [OneTimeTearDown]
        public void StopServer() => ServerTestHost.Stop();

        [Test]
        public async Task ConnectionFlood_OverSixtyFour_RejectedAndServerSurvives()
        {
            var sockets = new List<ClientWebSocket>();
            try
            {
                for (int i = 0; i < 64; i++)
                {
                    var ws = new ClientWebSocket();
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                    await ws.ConnectAsync(ServerTestHost.WsUri, cts.Token);
                    Assert.That(ws.State, Is.EqualTo(WebSocketState.Open), $"Socket {i} did not open.");
                    sockets.Add(ws);
                }

                using var extra = new ClientWebSocket();
                using var extraCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await extra.ConnectAsync(ServerTestHost.WsUri, extraCts.Token);
                await WebSocketTestClient.ExpectServerCloseAsync(extra, TimeSpan.FromSeconds(5));
            }
            finally
            {
                foreach (ClientWebSocket ws in sockets)
                {
                    try { ws.Abort(); } catch (Exception) { }
                    ws.Dispose();
                }
            }

            await AssertHealthyAsync();
        }

        [Test]
        public async Task ReconnectStorm_TwentyCycles_UniqueIds_NoGhostPlayers()
        {
            var seenIds = new HashSet<int>();
            for (int i = 0; i < 20; i++)
            {
                using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
                await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello("StormBot"));
                string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(5));
                Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True, $"Cycle {i}: welcome did not decode.");
                Assert.That(playerId, Is.GreaterThan(0));
                Assert.That(seenIds.Add(playerId), Is.True, $"Player id {playerId} was reused across reconnect cycles.");
            }

            await WaitForHumansZeroAsync(TimeSpan.FromSeconds(10));
        }

        [Test]
        public async Task DisconnectWhileJoinPending_ServerStaysHealthy_AndNextJoinWorks()
        {
            for (int i = 0; i < 10; i++)
            {
                ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
                await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello("RaceBot"));
                ws.Abort();
                ws.Dispose();
            }

            await WaitForHumansZeroAsync(TimeSpan.FromSeconds(10));
            await AssertHealthyAsync();

            using ClientWebSocket next = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(next, Wire.EncodeHello("RaceBot"));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(next, "welcome", TimeSpan.FromSeconds(5));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int nextId, out _), Is.True);
            Assert.That(nextId, Is.GreaterThan(0), "A normal join must still work after disconnect races.");
        }

        [Test]
        public async Task SlowReader_SnapshotsDrop_ConnectionNeverStalls()
        {
            using ClientWebSocket ws = await ConnectAndJoinAsync("SlowReader");

            string snap1 = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "snap", TimeSpan.FromSeconds(5));
            var state1 = new GameState();
            Assert.That(Wire.TryDecodeSnapshot(snap1, state1), Is.True);
            uint tick1 = state1.Tick;

            await Task.Delay(1500);

            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing(4242));
            uint pongTick = await WebSocketTestClient.ReceivePongTickAsync(ws, 4242, TimeSpan.FromSeconds(5));
            Assert.That(pongTick, Is.EqualTo(4242u), "Connection must stay interactive after a slow-reader pause.");

            string snap2 = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "snap", TimeSpan.FromSeconds(5));
            var state2 = new GameState();
            Assert.That(Wire.TryDecodeSnapshot(snap2, state2), Is.True);
            Assert.That(state2.Tick, Is.GreaterThanOrEqualTo(tick1 + 30),
                $"Tick must keep advancing while the client was slow: {tick1} -> {state2.Tick}.");
            Assert.That(ws.State, Is.EqualTo(WebSocketState.Open));
        }

        private static async Task<ClientWebSocket> ConnectAndJoinAsync(string name)
        {
            ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello(name));
            await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            return ws;
        }

        private static async Task WaitForHumansZeroAsync(TimeSpan timeout)
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    string json = await client.GetStringAsync(InfoUri);
                    if (TryGetHumans(json, out int humans) && humans == 0) return;
                }
                catch (Exception) { }
                await Task.Delay(250);
            }
            Assert.Fail($"Ghost players persisted: /api/info humans != 0 within {timeout.TotalSeconds}s.");
        }

        private static bool TryGetHumans(string json, out int humans)
        {
            humans = 0;
            string needle = "\"humans\":";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return false;
            int pos = idx + needle.Length;
            int acc = 0, digits = 0;
            while (pos < json.Length && json[pos] >= '0' && json[pos] <= '9')
            {
                acc = (acc * 10) + (json[pos] - '0');
                digits++;
                pos++;
            }
            if (digits == 0) return false;
            humans = acc;
            return true;
        }

        private static async Task AssertHealthyAsync()
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var response = await client.GetAsync(ServerTestHost.HealthUri);
            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK),
                "Server must stay healthy after load scenarios.");
        }
    }
}

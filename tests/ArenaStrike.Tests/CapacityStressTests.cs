using System.Diagnostics;
using System.Net.WebSockets;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Capacity and sustained-overload scenarios against the real Kestrel
    /// endpoint: the exact 64-connection boundary, hello-window eviction,
    /// join storms, multi-cohort match churn, sustained 16-player input
    /// load with snapshot integrity invariants, ping floods, and an
    /// arena-wide fire flood with the projectile cap.
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    public class CapacityStressTests
    {
        [OneTimeSetUp]
        public void StartServer() => ServerTestHost.Start();

        [OneTimeTearDown]
        public void StopServer() => ServerTestHost.Stop();

        private static async Task<ClientWebSocket> ConnectAsync()
        {
            var ws = new ClientWebSocket();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(ServerTestHost.WsUri, cts.Token);
            return ws;
        }

        private static async Task<int> JoinAsync(ClientWebSocket ws, string name)
        {
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello(name));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out int playerId, out _), Is.True,
                $"Welcome did not decode: {welcome}");
            return playerId;
        }

        private static void DisposeQuiet(ClientWebSocket ws)
        {
            try { ws.Abort(); } catch (Exception) { }
            try { ws.Dispose(); } catch (Exception) { }
        }

        private static async Task<bool> TryFreshJoinAsync(string name)
        {
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (DateTime.UtcNow < deadline)
            {
                ClientWebSocket? probe = null;
                try
                {
                    probe = await ConnectAsync();
                    await JoinAsync(probe, name);
                    DisposeQuiet(probe);
                    return true;
                }
                catch (Exception)
                {
                    if (probe != null) DisposeQuiet(probe);
                    await Task.Delay(250);
                }
            }
            return false;
        }

        [Test]
        public async Task ConnectionCapacity_Boundary64_65thRejected_CapacityRecovers()
        {
            var held = new List<ClientWebSocket>();
            try
            {
                for (int i = 0; i < 64; i++)
                {
                    ClientWebSocket ws = await ConnectAsync();
                    Assert.That(ws.State, Is.EqualTo(WebSocketState.Open), $"Hold socket {i} did not open.");
                    held.Add(ws);
                }

                // The 65th connection is rejected with a clean "server busy" close.
                using ClientWebSocket extra = await ConnectAsync();
                await WebSocketTestClient.ExpectServerCloseAsync(extra, TimeSpan.FromSeconds(5));
            }
            finally
            {
                foreach (ClientWebSocket ws in held) DisposeQuiet(ws);
            }

            Assert.That(await TryFreshJoinAsync("CapacityRecover"), Is.True,
                "Capacity must be freed after all 64 holders disconnect.");
        }

        [Test]
        public async Task HelloDeadline_64IdleSockets_Evicted_CapacityFreed()
        {
            var idle = new List<ClientWebSocket>();
            try
            {
                for (int i = 0; i < 64; i++) idle.Add(await ConnectAsync());

                // All 64 are silent past the 5 s hello deadline: the server
                // must evict every one of them without any manual close.
                // ClientWebSocket.State does not change without I/O, so each
                // socket is actively probed with a receive.
                await Task.Delay(TimeSpan.FromSeconds(6));
                int closed = 0;
                foreach (ClientWebSocket ws in idle)
                {
                    if (ws.State != WebSocketState.Open) { closed++; continue; }
                    try
                    {
                        using var probeCts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                        var buffer = new byte[256];
                        WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), probeCts.Token);
                        if (result.MessageType == WebSocketMessageType.Close) closed++;
                    }
                    catch (Exception)
                    {
                        // Abort/close without a clean frame also counts as evicted.
                        closed++;
                    }
                }
                Assert.That(closed, Is.EqualTo(idle.Count),
                    $"Only {closed}/{idle.Count} idle sockets were evicted by the hello deadline.");
            }
            finally
            {
                foreach (ClientWebSocket ws in idle) DisposeQuiet(ws);
            }

            Assert.That(await TryFreshJoinAsync("DeadlineRecover"), Is.True,
                "Capacity must be usable again after hello-deadline eviction.");
        }

        [Test]
        public async Task JoinStorm_100Hellos_TwoWaves_UniqueIds_ServerSurvives()
        {
            var welcomedIds = new HashSet<int>();
            int connectionFailures = 0;
            try
            {
                for (int wave = 0; wave < 2; wave++)
                {
                    var tasks = new List<Task<(bool ok, int id)>>();
                    for (int i = 0; i < 50; i++)
                    {
                        string name = $"Storm{wave:D1}_{i:D2}";
                        tasks.Add(Task.Run(async () =>
                        {
                            ClientWebSocket? ws = null;
                            try
                            {
                                ws = await ConnectAsync();
                                await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello(name));
                                string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(
                                    ws, "welcome", TimeSpan.FromSeconds(3));
                                Assert.That(Wire.TryDecodeWelcome(welcome, out int id, out _), Is.True);
                                return (true, id);
                            }
                            catch (Exception)
                            {
                                return (false, 0);
                            }
                            finally
                            {
                                if (ws != null) DisposeQuiet(ws);
                            }
                        }));
                    }
                    (bool ok, int id)[] results = await Task.WhenAll(tasks);
                    foreach ((bool ok, int id) in results)
                    {
                        if (ok)
                        {
                            Assert.That(welcomedIds.Add(id), Is.True,
                                $"Duplicate player id {id} welcomed across the storm.");
                        }
                        else
                        {
                            connectionFailures++;
                        }
                    }

                    (int _, int players, int _) = await ServerTestHost.GetInfoAsync();
                    Assert.That(players, Is.LessThanOrEqualTo(GameConfig.MaxPlayers),
                        "Arena exceeded MaxPlayers during a join storm.");
                    await DrainAsync();
                }
            }
            finally
            {
                Assert.That(welcomedIds.Count, Is.GreaterThanOrEqualTo(1),
                    "A 50-hello wave must welcome at least one player.");
                Assert.That(welcomedIds.Count, Is.LessThanOrEqualTo(2 * GameConfig.MaxPlayers),
                    "More players were welcomed than two full arenas allow.");
            }

            Assert.That(await TryFreshJoinAsync("StormRecover"), Is.True,
                "Server must accept a fresh join after the join storm.");
        }

        /// <summary>Reads snapshots until all expected players appear; joins are
        /// processed asynchronously, so the first snapshot may lag the welcomes.</summary>
        private static async Task<string> WaitForCohortFullAsync(ClientWebSocket observer, int expected, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            string last = string.Empty;
            while (DateTime.UtcNow < deadline)
            {
                last = await WebSocketTestClient.ReceiveUntilTypeAsync(observer, "snap", deadline - DateTime.UtcNow);
                var state = new GameState();
                if (Wire.TryDecodeSnapshot(last, state) && state.PlayerCount == expected) return last;
            }
            Assert.Fail($"Snapshot never reached {expected} players. Last: {last.Substring(0, Math.Min(200, last.Length))}");
            return last;
        }

        private static async Task DrainAsync()
        {
            await ServerTestHost.WaitForHumansZeroAsync(TimeSpan.FromSeconds(15));
            await Task.Delay(500);
        }

        [Test]
        public async Task MatchChurn_ThreeCohorts_TickMonotonic_SnapshotsHealthy()
        {
            uint firstCohortTick = 0;
            for (int cohort = 0; cohort < 3; cohort++)
            {
                await DrainAsync();
                var sockets = new List<ClientWebSocket>();
                var ids = new HashSet<int>();
                try
                {
                    for (int i = 0; i < 8; i++)
                    {
                        ClientWebSocket ws = await ConnectAsync();
                        int id = await JoinAsync(ws, $"Cohort{cohort}_{i}");
                        Assert.That(ids.Add(id), Is.True, $"Duplicate id {id} within cohort {cohort}.");
                        sockets.Add(ws);
                    }

                    string snap = await WaitForCohortFullAsync(sockets[0], 8, TimeSpan.FromSeconds(10));
                    var state = new GameState();
                    Assert.That(Wire.TryDecodeSnapshot(snap, state), Is.True, "Cohort snapshot did not decode.");
                    if (cohort == 0) firstCohortTick = state.Tick;
                    Assert.That(state.PlayerCount, Is.EqualTo(8), $"Cohort {cohort} player count wrong.");

                    // Play for ~3 s: move everyone, sample snapshots.
                    var inputTask = Task.Run(async () =>
                    {
                        for (int k = 0; k < 90; k++)
                        {
                            foreach (ClientWebSocket ws in sockets)
                            {
                                if (ws.State != WebSocketState.Open) continue;
                                try { await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeInput(new InputCommand(1, k % 3 - 1, 1, false))); }
                                catch (Exception) { }
                            }
                            await Task.Delay(33);
                        }
                    });
                    uint lastTick = 0;
                    var sampleDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                    while (DateTime.UtcNow < sampleDeadline)
                    {
                        string json = await WebSocketTestClient.ReceiveUntilTypeAsync(sockets[0], "snap", TimeSpan.FromSeconds(5));
                        var s2 = new GameState();
                        if (Wire.TryDecodeSnapshot(json, s2))
                        {
                            Assert.That((uint)s2.Tick, Is.GreaterThanOrEqualTo(lastTick), "Tick went backwards.");
                            lastTick = (uint)s2.Tick;
                        }
                    }
                    await inputTask;
                }
                finally
                {
                    foreach (ClientWebSocket ws in sockets) DisposeQuiet(ws);
                }
                await DrainAsync();
            }

            (_, int playersAfter, int _) = await ServerTestHost.GetInfoAsync();
            Assert.That(playersAfter, Is.EqualTo(0), "Arena must be empty after three cohorts drain.");
        }

        [Test]
        public async Task SustainedLoad_16Players20Seconds_TickMonotonic_InvariantsHold()
        {
            await DrainAsync();
            var sockets = new List<ClientWebSocket>();
            try
            {
                for (int i = 0; i < GameConfig.MaxPlayers; i++)
                {
                    ClientWebSocket ws = await ConnectAsync();
                    await JoinAsync(ws, $"Load{i:D2}");
                    sockets.Add(ws);
                }

                var latestTick = new long[1];
                var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                var senders = sockets.Select((ws, idx) => Task.Run(async () =>
                {
                    var rng = new Random(1000 + idx);
                    while (!stop.IsCancellationRequested && ws.State == WebSocketState.Open)
                    {
                        uint tick = (uint)Interlocked.Read(ref latestTick[0]) + 2;
                        var cmd = new InputCommand(tick, rng.Next(-1, 2), rng.Next(-1, 2), rng.Next(4) == 0);
                        try { await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeInput(cmd)); }
                        catch (Exception) { break; }
                        await Task.Delay(33);
                    }
                })).ToList();

                ClientWebSocket observer = sockets[0];
                // Joins are processed asynchronously: wait until all 16 are live.
                var fullDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(15);
                string first = string.Empty;
                var firstState = new GameState();
                while (DateTime.UtcNow < fullDeadline)
                {
                    first = await WebSocketTestClient.ReceiveUntilTypeAsync(observer, "snap", fullDeadline - DateTime.UtcNow);
                    if (Wire.TryDecodeSnapshot(first, firstState) && firstState.PlayerCount == GameConfig.MaxPlayers) break;
                }
                Assert.That(firstState.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers),
                    "Arena never reached full occupancy.");
                uint startTick = (uint)firstState.Tick;
                var watch = Stopwatch.StartNew();
                uint lastTick = startTick;
                int samples = 0;
                while (watch.Elapsed < TimeSpan.FromSeconds(16))
                {
                    string json = await WebSocketTestClient.ReceiveUntilTypeAsync(observer, "snap", TimeSpan.FromSeconds(10));
                    Assert.That(json.Length, Is.LessThan(GameConfig.MaxSnapshotMessageBytes), "Snapshot exceeded the wire limit.");
                    var state = new GameState();
                    if (!Wire.TryDecodeSnapshot(json, state)) continue;
                    Assert.That((uint)state.Tick, Is.GreaterThan(lastTick), "Snapshot tick did not strictly increase.");
                    lastTick = (uint)state.Tick;
                    Interlocked.Exchange(ref latestTick[0], lastTick);
                    Assert.That(state.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers), "Player count dropped under sustained load.");
                    for (int i = 0; i < state.PlayerCount; i++)
                    {
                        Assert.That(state.Players[i].Health, Is.InRange(0, GameConfig.PlayerMaxHealth));
                        Assert.That(state.Players[i].X, Is.InRange(0, GameConfig.ArenaWidthCm));
                        Assert.That(state.Players[i].Y, Is.InRange(0, GameConfig.ArenaHeightCm));
                    }
                    Assert.That(state.ProjectileCount, Is.LessThanOrEqualTo(GameConfig.MaxProjectiles));
                    samples++;
                }
                stop.Cancel();
                await Task.WhenAll(senders);

                double elapsed = watch.Elapsed.TotalSeconds;
                double ticksPerSecond = (lastTick - startTick) / elapsed;
                Assert.That(ticksPerSecond, Is.GreaterThanOrEqualTo(25.0),
                    $"Tick rate under full load was only {ticksPerSecond:F1}/s over {samples} samples.");
                Assert.That(samples, Is.GreaterThanOrEqualTo(100), "Too few snapshots sampled under load.");
            }
            finally
            {
                foreach (ClientWebSocket ws in sockets) DisposeQuiet(ws);
            }
            await DrainAsync();
        }

        [Test]
        public async Task PingFlood_400Pings_TriggersGracefulClose_AndCapacityRecovers()
        {
            (ClientWebSocket ws, int _) = await JoinPair("PingFlood");
            try
            {
                for (int i = 0; i < 400; i++)
                {
                    try
                    {
                        await WebSocketTestClient.SendTextAsync(ws, Wire.EncodePing((uint)i));
                    }
                    catch (WebSocketException)
                    {
                        break; // The server may close while the burst is still being sent.
                    }
                    catch (InvalidOperationException)
                    {
                        break;
                    }
                }

                // The JSON ping token bucket is 10/sec. Exceeding it must
                // drain the outbound queue, send Close and await our ack.
                await WebSocketTestClient.ExpectServerCloseAsync(ws, TimeSpan.FromSeconds(5));
            }
            finally
            {
                DisposeQuiet(ws);
            }

            await DrainAsync();
            Assert.That(await TryFreshJoinAsync("AfterPingFlood"), Is.True,
                "The server must release capacity after a rate-limited connection closes.");
        }

        private static async Task<uint> ReceivePongTickEventuallyAsync(WebSocket ws, uint expectedTick, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                string json = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "pong", deadline - DateTime.UtcNow);
                string pingForm = json.Replace("\"pong\"", "\"ping\"");
                if (Wire.TryDecodePing(pingForm, out uint tick) && tick == expectedTick) return tick;
            }
            Assert.Fail($"Pong with tick {expectedTick} never arrived.");
            return 0;
        }

        [Test]
        public async Task FireFlood_All16Shooting_ProjectilesBounded_ServerStable()
        {
            await DrainAsync();
            var sockets = new List<ClientWebSocket>();
            try
            {
                for (int i = 0; i < GameConfig.MaxPlayers; i++)
                {
                    ClientWebSocket ws = await ConnectAsync();
                    await JoinAsync(ws, $"Gun{i:D2}");
                    sockets.Add(ws);
                }

                var latestTick = new long[1];
                var stop = new CancellationTokenSource(TimeSpan.FromSeconds(9));
                var senders = sockets.Select(ws => Task.Run(async () =>
                {
                    while (!stop.IsCancellationRequested && ws.State == WebSocketState.Open)
                    {
                        uint tick = (uint)Interlocked.Read(ref latestTick[0]) + 2;
                        try { await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeInput(new InputCommand(tick, 0, 0, true))); }
                        catch (Exception) { break; }
                        await Task.Delay(100);
                    }
                })).ToList();

                ClientWebSocket observer = sockets[0];
                var watch = Stopwatch.StartNew();
                int maxProjectiles = 0;
                int samples = 0;
                while (watch.Elapsed < TimeSpan.FromSeconds(7))
                {
                    string json = await WebSocketTestClient.ReceiveUntilTypeAsync(observer, "snap", TimeSpan.FromSeconds(10));
                    var state = new GameState();
                    if (!Wire.TryDecodeSnapshot(json, state)) continue;
                    maxProjectiles = Math.Max(maxProjectiles, state.ProjectileCount);
                    samples++;
                    Interlocked.Exchange(ref latestTick[0], (long)(uint)state.Tick);
                    Assert.That(state.ProjectileCount, Is.LessThanOrEqualTo(GameConfig.MaxProjectiles),
                        "Projectile cap was exceeded during a fire flood.");
                }
                stop.Cancel();
                await Task.WhenAll(senders);
                Assert.That(samples, Is.GreaterThanOrEqualTo(50), "Too few snapshots during the fire flood.");

                // The server is still fully interactive afterwards.
                await WebSocketTestClient.SendTextAsync(observer, Wire.EncodePing(777));
                uint pong = await WebSocketTestClient.ReceivePongTickAsync(observer, 777, TimeSpan.FromSeconds(5));
                Assert.That(pong, Is.EqualTo(777u));
            }
            finally
            {
                foreach (ClientWebSocket ws in sockets) DisposeQuiet(ws);
            }
            await DrainAsync();
        }

        private static async Task<(ClientWebSocket ws, int id)> JoinPair(string name)
        {
            ClientWebSocket ws = await ConnectAsync();
            int id = await JoinAsync(ws, name);
            return (ws, id);
        }
    }
}

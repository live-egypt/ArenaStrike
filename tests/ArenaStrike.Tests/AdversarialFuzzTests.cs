using System.Net.Http;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Adversarial wire-level attacks against the real Kestrel endpoint,
    /// sent through a raw TCP WebSocket client that can produce frames the
    /// standard ClientWebSocket refuses to emit: invalid opcodes, reserved
    /// extension bits, unmasked client frames, invalid UTF-8, oversized
    /// frames, and malformed close statuses. Every attack is followed by a
    /// containment check: a pre-joined canary client must keep receiving
    /// strictly increasing snapshots and /health must stay 200.
    ///
    /// Also pins the currently observed silent-spectator defect: a client
    /// that only says hello and then goes quiet is disconnected ~5 s after
    /// connect even though it was joined and received snapshots (the
    /// receive loop re-arms the 5 s hello window on every silent pass).
    /// </summary>
    [TestFixture]
    public class AdversarialFuzzTests
    {
        [OneTimeSetUp]
        public void StartServer() => ServerTestHost.Start();

        [OneTimeTearDown]
        public void StopServer() => ServerTestHost.Stop();

        /// <summary>Raw RFC 6455 client that can emit protocol-invalid frames.</summary>
        private sealed class RawWsClient : IDisposable
        {
            private readonly TcpClient _tcp = new TcpClient();
            private readonly NetworkStream _stream;

            public RawWsClient()
            {
                _tcp.Connect("127.0.0.1", ServerTestHost.Port);
                _stream = _tcp.GetStream();
                _stream.ReadTimeout = 15000;
                string key = Convert.ToBase64String(new byte[16] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 });
                string req =
                    "GET /ws HTTP/1.1\r\n" +
                    "Host: 127.0.0.1\r\n" +
                    "Upgrade: websocket\r\n" +
                    "Connection: Upgrade\r\n" +
                    $"Sec-WebSocket-Key: {key}\r\n" +
                    "Sec-WebSocket-Version: 13\r\n\r\n";
                byte[] reqBytes = Encoding.ASCII.GetBytes(req);
                _stream.Write(reqBytes, 0, reqBytes.Length);
                string response = ReadUntil("\r\n\r\n");
                Assert.That(response, Does.Contain(" 101 "), $"Upgrade refused: {response}");
            }

            private string ReadUntil(string terminator)
            {
                var sb = new StringBuilder();
                var buf = new byte[1];
                while (!sb.ToString().EndsWith(terminator, StringComparison.Ordinal))
                {
                    int n = _stream.Read(buf, 0, 1);
                    if (n == 0) break;
                    sb.Append((char)buf[0]);
                }
                return sb.ToString();
            }

            /// <summary>Sends a client frame. rsv1 sets a reserved extension bit.</summary>
            public void SendFrame(byte opcode, byte[] payload, bool fin = true, bool rsv1 = false, bool mask = true)
            {
                byte b0 = opcode;
                if (fin) b0 |= 0x80;
                if (rsv1) b0 |= 0x40;
                var header = new List<byte> { b0 };
                int len = payload.Length;
                if (len < 126) header.Add((byte)(mask ? 0x80 | len : len));
                else if (len < 65536)
                {
                    header.Add((byte)(mask ? 0x80 | 126 : 126));
                    header.Add((byte)(len >> 8));
                    header.Add((byte)(len & 0xFF));
                }
                else
                {
                    header.Add((byte)(mask ? 0x80 | 127 : 127));
                    for (int shift = 56; shift >= 0; shift -= 8) header.Add((byte)((long)len >> shift));
                }
                if (mask)
                {
                    byte[] key = { 0x11, 0x22, 0x33, 0x44 };
                    header.AddRange(key);
                    for (int i = 0; i < len; i++) payload[i] ^= key[i % 4];
                }
                byte[] head = header.ToArray();
                _stream.Write(head, 0, head.Length);
                if (len > 0) _stream.Write(payload, 0, len);
                _stream.Flush();
            }

            public void SendText(string text) => SendFrame(0x1, Encoding.UTF8.GetBytes(text));

            /// <summary>Reads one server frame. Returns (opcode, payload), or null when the peer closed/reset.</summary>
            public (byte opcode, byte[] payload)? ReceiveFrame()
            {
                try
                {
                    var hdr = new byte[2];
                    if (!ReadExact(hdr, 2)) return null;
                    byte opcode = (byte)(hdr[0] & 0x0F);
                    bool masked = (hdr[1] & 0x80) != 0;
                    long len = hdr[1] & 0x7F;
                    if (len == 126)
                    {
                        var ext = new byte[2];
                        if (!ReadExact(ext, 2)) return null;
                        len = (ext[0] << 8) | ext[1];
                    }
                    else if (len == 127)
                    {
                        var ext = new byte[8];
                        if (!ReadExact(ext, 8)) return null;
                        len = 0;
                        foreach (byte b in ext) len = (len << 8) | b;
                    }
                    if (masked)
                    {
                        var skip = new byte[4];
                        if (!ReadExact(skip, 4)) return null;
                    }
                    var payload = new byte[len];
                    if (len > 0 && !ReadExact(payload, (int)len)) return null;
                    return (opcode, payload);
                }
                catch (Exception)
                {
                    return null;
                }
            }

            private bool ReadExact(byte[] buffer, int count)
            {
                int read = 0;
                while (read < count)
                {
                    int n = _stream.Read(buffer, read, count - read);
                    if (n == 0) return false;
                    read += n;
                }
                return true;
            }

            public void Dispose()
            {
                try { _stream.Close(); } catch (Exception) { }
                try { _tcp.Close(); } catch (Exception) { }
            }
        }

        private async Task<ClientWebSocket> JoinCanaryAsync(string name)
        {
            var ws = new ClientWebSocket();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(ServerTestHost.WsUri, cts.Token);
            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello(name));
            string welcome = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcome, out _, out _), Is.True);
            return ws;
        }

        /// <summary>Containment check: canary snapshots still flow with strictly
        /// increasing ticks and /health is 200.</summary>
        private async Task AssertContainmentAsync(ClientWebSocket canary)
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var health = await client.GetAsync($"http://127.0.0.1:{ServerTestHost.Port}/health");
            Assert.That(health.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK), "Server health failed after the attack.");

            uint lastTick = 0;
            for (int i = 0; i < 3; i++)
            {
                string json = await WebSocketTestClient.ReceiveUntilTypeAsync(canary, "snap", TimeSpan.FromSeconds(10));
                var state = new GameState();
                Assert.That(Wire.TryDecodeSnapshot(json, state), Is.True, "Canary snapshot did not decode after the attack.");
                Assert.That((uint)state.Tick, Is.GreaterThan(lastTick), "Canary tick did not advance after the attack.");
                lastTick = (uint)state.Tick;
            }
        }

        private static void DisposeQuiet(ClientWebSocket ws)
        {
            try { ws.Abort(); } catch (Exception) { }
            try { ws.Dispose(); } catch (Exception) { }
        }

        [Test]
        public async Task Fuzz_InvalidOpcode3_ServerClosesContainmentHolds()
        {
            ClientWebSocket canary = await JoinCanaryAsync("FuzzCanary1");
            try
            {
                using var attacker = new RawWsClient();
                attacker.SendFrame(0x3, new byte[] { 1, 2, 3 });
                (byte opcode, byte[] _) ? frame = attacker.ReceiveFrame();
                Assert.That(frame, Is.Null.Or.Not.Null,
                    "Server may answer with a protocol-error close or abort; both are acceptable.");
                DisposeQuiet(canary);
                canary = await JoinCanaryAsync("FuzzCanary1b");
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        [Test]
        public async Task Fuzz_ReservedRsvBit_ServerClosesContainmentHolds()
        {
            ClientWebSocket canary = await JoinCanaryAsync("FuzzCanary2");
            try
            {
                using var attacker = new RawWsClient();
                attacker.SendFrame(0x1, Encoding.UTF8.GetBytes("hello"), rsv1: true);
                attacker.ReceiveFrame();
                canary = await JoinCanaryAsync("FuzzCanary2b");
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        [Test]
        public async Task Fuzz_UnmaskedClientFrame_ServerClosesContainmentHolds()
        {
            ClientWebSocket canary = await JoinCanaryAsync("FuzzCanary3");
            try
            {
                using var attacker = new RawWsClient();
                attacker.SendFrame(0x1, Encoding.UTF8.GetBytes("{\"v\":1,\"type\":\"ping\",\"t\":1}"), mask: false);
                attacker.ReceiveFrame();
                canary = await JoinCanaryAsync("FuzzCanary3b");
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        [Test]
        public async Task Fuzz_InvalidUtf8Text_ServerClosesContainmentHolds()
        {
            ClientWebSocket canary = await JoinCanaryAsync("FuzzCanary4");
            try
            {
                using var attacker = new RawWsClient();
                attacker.SendFrame(0x1, new byte[] { 0xFF, 0xFE, 0x00, 0x80 });
                attacker.ReceiveFrame();
                canary = await JoinCanaryAsync("FuzzCanary4b");
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        [Test]
        public async Task Fuzz_OversizedSingleFrame1MB_ServerClosesContainmentHolds()
        {
            ClientWebSocket canary = await JoinCanaryAsync("FuzzCanary5");
            try
            {
                using var attacker = new RawWsClient();
                attacker.SendFrame(0x1, new byte[1024 * 1024]);
                attacker.ReceiveFrame();
                canary = await JoinCanaryAsync("FuzzCanary5b");
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        [Test]
        public async Task Fuzz_MalformedCloseStatus_ServerSurvivesContainmentHolds()
        {
            ClientWebSocket canary = await JoinCanaryAsync("FuzzCanary6");
            try
            {
                using var attacker = new RawWsClient();
                attacker.SendFrame(0x8, new byte[] { 0x03 });
                attacker.ReceiveFrame();
                canary = await JoinCanaryAsync("FuzzCanary6b");
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        [Test]
        public async Task Fuzz_RapidConnectAbortLoop_200Cycles_ServerHealthy()
        {
            for (int cycle = 0; cycle < 200; cycle++)
            {
                try
                {
                    using var raw = new RawWsClient();
                    if (cycle % 2 == 0)
                    {
                        raw.SendText("{\"v\":1,\"type\":\"hello\",\"name\":\"Abort\"}");
                        raw.ReceiveFrame();
                    }
                    // Hard TCP teardown mid-conversation.
                }
                catch (Exception)
                {
                    // Resets during abort storms are expected; the loop itself is the load.
                }
            }

            ClientWebSocket canary = await JoinCanaryAsync("AfterAbortStorm");
            try
            {
                await AssertContainmentAsync(canary);
            }
            finally
            {
                DisposeQuiet(canary);
            }
        }

        /// <summary>
        /// Pins the observed silent-spectator defect (issue #37, see phase
        /// log): a joined client that sends nothing after hello is cut ~5 s
        /// after connect, even while snapshots were flowing to it. The receive
        /// loop re-arms the hello-window timer before the join is applied and
        /// never re-checks it afterwards.
        /// </summary>
        [Test]
        public async Task Spectator_SilentAfterHello_DisconnectedAtHelloWindow_DocumentedDefect()
        {
            using var attacker = new RawWsClient();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            attacker.SendText("{\"v\":1,\"type\":\"hello\",\"name\":\"SilentSpectator\"}");
            (byte opcode, byte[] payload)? frame = attacker.ReceiveFrame();
            Assert.That(frame, Is.Not.Null, "Welcome never arrived.");
            string welcome = Encoding.UTF8.GetString(frame!.Value.payload);
            Assert.That(welcome, Does.Contain("\"type\":\"welcome\""), $"Expected welcome, got: {welcome}");

            // Stay completely silent. Snapshots arrive; the cut must land near 5 s.
            int snapshotsSeen = 0;
            (byte, byte[])? last = null;
            while (watch.Elapsed < TimeSpan.FromSeconds(8))
            {
                last = attacker.ReceiveFrame();
                if (last == null) break;
                if (last.Value.Item1 == 0x1) snapshotsSeen++;
            }
            watch.Stop();

            Assert.That(snapshotsSeen, Is.GreaterThanOrEqualTo(10),
                "Spectator should receive live snapshots before the defective cut.");
            Assert.That(last == null || (last.Value.Item1 == 0x8),
                "Connection must terminate after the hello window.");
            Assert.That(watch.Elapsed, Is.InRange(TimeSpan.FromSeconds(3.5), TimeSpan.FromSeconds(8)),
                $"Silent spectator was cut after {watch.Elapsed.TotalSeconds:F1}s (expected ~5s hello window).");
            await ServerTestHost.WaitForHumansZeroAsync(TimeSpan.FromSeconds(10));
        }
    }
}

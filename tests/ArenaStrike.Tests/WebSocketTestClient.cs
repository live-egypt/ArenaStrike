using System.Net.WebSockets;
using System.Text;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Thin typed wrapper over ClientWebSocket for live-protocol tests.
    /// Enforces the .NET WebSocket concurrency rule: one concurrent send,
    /// one concurrent receive. ReceiveTextAsync keeps reading until
    /// EndOfMessage so fragmented server messages are reassembled
    /// (RFC 6455 section 5.4).
    /// </summary>
    public static class WebSocketTestClient
    {
        public static async Task<ClientWebSocket> ConnectAsync()
        {
            var ws = new ClientWebSocket();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await ws.ConnectAsync(ServerTestHost.WsUri, cts.Token);
            Assert.That(ws.State, Is.EqualTo(WebSocketState.Open));
            return ws;
        }

        public static Task SendTextAsync(WebSocket ws, string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            return ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public static Task SendBinaryAsync(WebSocket ws, byte[] payload)
        {
            return ws.SendAsync(new ArraySegment<byte>(payload), WebSocketMessageType.Binary, true, CancellationToken.None);
        }

        public static async Task SendFragmentedTextAsync(WebSocket ws, string text, int splitIndex)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            Assert.That(splitIndex, Is.InRange(1, bytes.Length - 1), "Split index must fall inside the payload.");
            await ws.SendAsync(new ArraySegment<byte>(bytes, 0, splitIndex), WebSocketMessageType.Text, false, CancellationToken.None);
            await ws.SendAsync(new ArraySegment<byte>(bytes, splitIndex, bytes.Length - splitIndex), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public static Task SendFragmentedTextBytesAsync(WebSocket ws, byte[] bytes, int splitIndex)
        {
            Assert.That(splitIndex, Is.InRange(1, bytes.Length - 1), "Split index must fall inside the payload.");
            return SendFragmentsAsync(ws, bytes, splitIndex);
        }

        private static async Task SendFragmentsAsync(WebSocket ws, byte[] bytes, int splitIndex)
        {
            await ws.SendAsync(new ArraySegment<byte>(bytes, 0, splitIndex), WebSocketMessageType.Text, false, CancellationToken.None);
            await ws.SendAsync(new ArraySegment<byte>(bytes, splitIndex, bytes.Length - splitIndex), WebSocketMessageType.Text, true, CancellationToken.None);
        }

        public static async Task<string> ReceiveTextAsync(WebSocket ws, TimeSpan timeout)
        {
            if (timeout <= TimeSpan.Zero) throw new TimeoutException("Timed out waiting for a WebSocket message.");
            using var cts = new CancellationTokenSource(timeout);
            var buffer = new byte[8192];
            var fragments = new List<byte[]>();
            int totalBytes = 0;
            while (true)
            {
                WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    throw new WebSocketException($"Server closed the WebSocket connection (status {result.CloseStatus}): {result.CloseStatusDescription}.");
                }

                if (result.MessageType != WebSocketMessageType.Text)
                {
                    throw new WebSocketException($"Expected a text WebSocket message, received {result.MessageType}.");
                }

                totalBytes += result.Count;
                if (totalBytes > 1024 * 1024)
                {
                    throw new WebSocketException("WebSocket test message exceeded the 1 MiB safety limit.");
                }

                var fragment = new byte[result.Count];
                Buffer.BlockCopy(buffer, 0, fragment, 0, result.Count);
                fragments.Add(fragment);

                if (result.EndOfMessage)
                {
                    // Decode only after complete-message reassembly: a UTF-8
                    // code point is allowed to cross RFC 6455 frame boundaries.
                    return DecodeTextFragments(fragments);
                }
            }
        }

        internal static string DecodeTextFragments(IEnumerable<byte[]> fragments)
        {
            using var message = new MemoryStream();
            foreach (byte[] fragment in fragments)
            {
                message.Write(fragment, 0, fragment.Length);
                if (message.Length > 1024 * 1024)
                {
                    throw new InvalidDataException("WebSocket test message exceeded the 1 MiB safety limit.");
                }
            }

            return Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
        }

        public static async Task<string> ReceiveUntilTypeAsync(WebSocket ws, string expectedType, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow + timeout;
            while (true)
            {
                string json = await ReceiveTextAsync(ws, deadline - DateTime.UtcNow);
                if (Wire.TryGetMessageType(json, out string type) && type == expectedType) return json;
            }
        }

        public static async Task<uint> ReceivePongTickAsync(WebSocket ws, uint expectedTick, TimeSpan timeout)
        {
            string pong = await ReceiveUntilTypeAsync(ws, "pong", timeout);
            string pingForm = pong.Replace("\"pong\"", "\"ping\"");
            Assert.That(Wire.TryDecodePing(pingForm, out uint tick), Is.True,
                $"Pong did not decode via ping round trip: {pong}");
            Assert.That(tick, Is.EqualTo(expectedTick), "Pong tick must echo the ping tick exactly.");
            return tick;
        }

        /// <summary>
        /// Accepts both server-initiated close flavors observed against the
        /// real server: a clean RFC 6455 Close frame, or a TCP reset
        /// (Kestrel logs "the application aborted the connection" for
        /// administrative closes such as full-arena and rate-limit).
        /// </summary>
        public static async Task CloseClientAsync(ClientWebSocket ws, TimeSpan timeout)
        {
            if (ws.State != WebSocketState.Open) return;
            using var cts = new CancellationTokenSource(timeout);
            try
            {
                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "test complete", cts.Token);
            }
            catch (WebSocketException) when (ws.State != WebSocketState.Open)
            {
                // A concurrent server close or transport teardown already ended the socket.
            }
        }

        public static async Task ExpectServerCloseAsync(WebSocket ws, TimeSpan timeout)
        {
            using var cts = new CancellationTokenSource(timeout);
            var buffer = new byte[8192];
            try
            {
                while (true)
                {
                    WebSocketReceiveResult result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        if (ws.State == WebSocketState.CloseReceived)
                        {
                            await ws.CloseOutputAsync(
                                result.CloseStatus ?? WebSocketCloseStatus.NormalClosure,
                                result.CloseStatusDescription ?? string.Empty,
                                CancellationToken.None);
                        }
                        return;
                    }
                }
            }
            catch (WebSocketException)
            {
                Assert.That(ws.State, Is.Not.EqualTo(WebSocketState.Open),
                    "A mid-stream WebSocket error while the socket is still open is not a server close.");
            }
        }
    }
}

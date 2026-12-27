using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using ArenaStrike.Core;
using Microsoft.Extensions.Logging;

namespace ArenaStrike.Server
{
    /// <summary>
    /// Accepts WebSocket connections, enforces the per-connection rules
    /// (first message must be hello, max message size, frame/input/ping rate limits),
    /// and forwards valid messages to GameHost. Never touches GameState.
    /// </summary>
    public sealed class ConnectionManager
    {
        private const int MaxConcurrentConnections = 64;
        // Bound all inbound WebSocket frames, including fragmented and unknown
        // messages. Keep protocol-specific limits tighter where appropriate.
        private const int MaxWebSocketFramesPerSecondPerConnection = 120;
        private const int MaxInputsPerSecondPerConnection = 60;
        private const int MaxPingsPerSecondPerConnection = 10;
        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private readonly ILogger<ConnectionManager> _logger;
        private readonly ConcurrentDictionary<Guid, Connection> _connections = new ConcurrentDictionary<Guid, Connection>();
        private int _activeConnectionCount;

        public ConnectionManager(ILogger<ConnectionManager> logger)
        {
            _logger = logger;
        }

        public void Broadcast(string json)
        {
            foreach (Connection conn in _connections.Values)
            {
                // Do not disclose snapshots to sockets that have not completed hello/join.
                // Connections are registered before the first client message is validated.
                if (conn.PlayerId > 0)
                {
                    conn.TrySend(json);
                }
            }
        }

        public async Task HandleConnectionAsync(WebSocket socket, GameHost host, CancellationToken ct)
        {
            if (Interlocked.Increment(ref _activeConnectionCount) > MaxConcurrentConnections)
            {
                Interlocked.Decrement(ref _activeConnectionCount);
                try
                {
                    if (socket.State == WebSocketState.Open)
                    {
                        await socket.CloseAsync(WebSocketCloseStatus.EndpointUnavailable, "server busy", ct);
                    }
                }
                catch (Exception) { /* Socket may already be closed. */ }
                return;
            }

            var connection = new Connection(socket, _logger);
            _connections[connection.Id] = connection;
            Task? sendTask = null;
            try
            {
                sendTask = connection.RunSendLoopAsync(ct);
                await RunReceiveLoopAsync(socket, connection, host, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Expected on shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Connection {ConnectionId} ended with an unexpected error", connection.Id);
            }
            finally
            {
                // Mark closed before reading PlayerId. GameHost coordinates this flag
                // with player assignment so a pending join cannot become an orphan.
                connection.RequestClose();
                _connections.TryRemove(connection.Id, out _);
                host.RequestLeave(connection.PlayerId);
                connection.Complete();
                Interlocked.Decrement(ref _activeConnectionCount);
                if (sendTask != null)
                {
                    try { await sendTask; } catch (OperationCanceledException) { }
                }
                if (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseReceived)
                {
                    try { await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None); }
                    catch (Exception) { /* Socket already gone; nothing to do. */ }
                }
            }
        }

        private static bool TryConsumeRateToken(
            ref long tokens,
            ref long lastTimestamp,
            int maxPerSecond)
        {
            if (maxPerSecond <= 0) return false;

            long now = Stopwatch.GetTimestamp();
            long elapsed = now - lastTimestamp;
            long capacity = (long)maxPerSecond * Stopwatch.Frequency;

            if (elapsed > 0)
            {
                // Cap elapsed time at one second before multiplying, avoiding
                // overflow after long pauses or process suspension.
                long refill = elapsed >= Stopwatch.Frequency
                    ? capacity
                    : elapsed * maxPerSecond;
                long missing = capacity - tokens;
                tokens += refill >= missing ? missing : refill;
                lastTimestamp = now;
            }

            if (tokens < Stopwatch.Frequency) return false;
            tokens -= Stopwatch.Frequency;
            return true;
        }

        private static async Task RunReceiveLoopAsync(WebSocket socket, Connection connection, GameHost host, CancellationToken ct)
        {
            byte[] buffer = new byte[4096];
            using var message = new MemoryStream();
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, connection.CloseToken);
            // Token buckets provide a bounded burst and a true rolling refill
            // rate. The monotonic Stopwatch clock avoids wall-clock adjustments
            // and fixed-window boundary bursts.
            long frameTokens = (long)MaxWebSocketFramesPerSecondPerConnection * Stopwatch.Frequency;
            long inputTokens = (long)MaxInputsPerSecondPerConnection * Stopwatch.Frequency;
            long pingTokens = (long)MaxPingsPerSecondPerConnection * Stopwatch.Frequency;
            long frameLastTimestamp = Stopwatch.GetTimestamp();
            long inputLastTimestamp = frameLastTimestamp;
            long pingLastTimestamp = frameLastTimestamp;
            long connectedAtTimestamp = Stopwatch.GetTimestamp();
            bool helloAccepted = false;

            while (!linkedCts.IsCancellationRequested &&
                   (socket.State == WebSocketState.Open ||
                    (connection.DrainCloseRequested && socket.State == WebSocketState.CloseSent)) &&
                   !connection.CloseRequested)
            {
                WebSocketReceiveResult result;
                try
                {
                    if (connection.PlayerId == 0 && !helloAccepted)
                    {
                        TimeSpan elapsed = Stopwatch.GetElapsedTime(connectedAtTimestamp);
                        TimeSpan remaining = TimeSpan.FromSeconds(5) - elapsed;
                        if (remaining <= TimeSpan.Zero) break;
                        using var helloTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(linkedCts.Token);
                        helloTimeoutCts.CancelAfter(remaining);
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), helloTimeoutCts.Token);
                    }
                    else
                    {
                        result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), linkedCts.Token);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                if (result.MessageType == WebSocketMessageType.Close) break;

                // Once a rate limit is exceeded, stop processing input but keep
                // receiving until the peer acknowledges the server Close frame.
                // RequestDrainClose completes the outgoing queue and arms a
                // bounded five-second abort fallback.
                if (connection.DrainCloseRequested) continue;

                // Count frames before decoding so fragmented, binary and
                // unknown-message traffic all consume the same bounded budget.
                if (!TryConsumeRateToken(
                    ref frameTokens,
                    ref frameLastTimestamp,
                    MaxWebSocketFramesPerSecondPerConnection))
                {
                    connection.RequestDrainClose();
                    continue;
                }

                if (result.MessageType != WebSocketMessageType.Text) continue;

                int maxBytes = connection.PlayerId == 0
                    ? GameConfig.MaxHelloMessageBytes
                    : GameConfig.MaxInputMessageBytes;

                message.Write(buffer, 0, result.Count);
                if (!result.EndOfMessage)
                {
                    if (message.Length > maxBytes) break;
                    continue;
                }
                if (message.Length > maxBytes) break;
                string text;
                try
                {
                    // Decode the complete reassembled message strictly. Invalid
                    // UTF-8 must not be replaced with U+FFFD and parsed as JSON.
                    text = StrictUtf8.GetString(message.GetBuffer(), 0, (int)message.Length);
                }
                catch (DecoderFallbackException)
                {
                    try
                    {
                        await socket.CloseOutputAsync(
                            WebSocketCloseStatus.InvalidPayloadData,
                            "invalid UTF-8",
                            linkedCts.Token);
                    }
                    catch (OperationCanceledException) { }
                    catch (WebSocketException)
                    {
                        // The transport may already be closing; the 1007
                        // attempt is best-effort and the receive loop still exits.
                    }
                    break;
                }
                message.SetLength(0);

                if (!Wire.TryGetMessageType(text, out string type)) continue;

                if (type == "hello")
                {
                    if (connection.PlayerId != 0 || !connection.TryBeginJoin()) continue; // Already joined or queued.
                    if (!Wire.TryDecodeHello(text, out string name)) break;
                    if (!host.RequestJoin(name, connection))
                    {
                        connection.TryRejectAndDrainClose(Wire.EncodeError("full"));
                    }
                    else
                    {
                        // The hello is accepted into the bounded join queue.
                        // Do not apply the pre-hello timeout while GameHost assigns
                        // the PlayerId on its next authoritative tick.
                        helloAccepted = true;
                    }
                    continue;
                }
                if (type == "input")
                {
                    if (connection.PlayerId == 0) continue; // Not joined yet.
                    // Per-connection gameplay-input rate limit remains 60/sec.
                    if (!TryConsumeRateToken(
                        ref inputTokens,
                        ref inputLastTimestamp,
                        MaxInputsPerSecondPerConnection))
                    {
                        connection.RequestDrainClose();
                        continue;
                    }
                    if (!Wire.TryDecodeInput(text, out InputCommand input)) continue;
                    host.TryEnqueueInput(new InputEnvelope(connection.PlayerId, Validation.ClampInput(input)));
                    continue;
                }
                if (type == "ping")
                {
                    if (!TryConsumeRateToken(
                        ref pingTokens,
                        ref pingLastTimestamp,
                        MaxPingsPerSecondPerConnection))
                    {
                        connection.RequestDrainClose();
                        continue;
                    }
                    if (Wire.TryDecodePing(text, out uint tick))
                    {
                        connection.TrySend(Wire.EncodePong(tick));
                    }
                    continue;
                }
                // Unknown types are ignored, not errors. The protocol is versioned;
                // a future client may send types this server does not know.
            }
        }
    }
}

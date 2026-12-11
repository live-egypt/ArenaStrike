using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using ArenaStrike.Core;
using Microsoft.Extensions.Logging;

namespace ArenaStrike.Server
{
    /// <summary>
    /// Accepts WebSocket connections, enforces the per-connection rules
    /// (first message must be hello, max message size, input rate limit),
    /// and forwards valid messages to GameHost. Never touches GameState.
    /// </summary>
    public sealed class ConnectionManager
    {
        private const int MaxConcurrentConnections = 64;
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

        private static async Task RunReceiveLoopAsync(WebSocket socket, Connection connection, GameHost host, CancellationToken ct)
        {
            byte[] buffer = new byte[4096];
            using var message = new MemoryStream();
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, connection.CloseToken);
            int inputCountInWindow = 0;
            DateTimeOffset windowStart = DateTimeOffset.UtcNow;
            DateTimeOffset connectedAt = DateTimeOffset.UtcNow;

            while (!linkedCts.IsCancellationRequested && socket.State == WebSocketState.Open && !connection.CloseRequested)
            {
                WebSocketReceiveResult result;
                try
                {
                    if (connection.PlayerId == 0)
                    {
                        TimeSpan elapsed = DateTimeOffset.UtcNow - connectedAt;
                        if (elapsed >= TimeSpan.FromSeconds(5)) break;
                        using var helloTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(linkedCts.Token);
                        helloTimeoutCts.CancelAfter(TimeSpan.FromSeconds(5) - elapsed);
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
                    // RFC 6455 text messages must contain valid UTF-8 across
                    // the complete (possibly fragmented) message. Replacement
                    // fallback would silently turn malformed bytes into U+FFFD.
                    text = StrictUtf8.GetString(message.GetBuffer(), 0, (int)message.Length);
                }
                catch (DecoderFallbackException)
                {
                    try
                    {
                        using var closeCts = CancellationTokenSource.CreateLinkedTokenSource(linkedCts.Token);
                        closeCts.CancelAfter(TimeSpan.FromSeconds(2));
                        await socket.CloseAsync(
                            WebSocketCloseStatus.InvalidPayloadData,
                            "invalid UTF-8",
                            closeCts.Token);
                    }
                    catch (Exception) { /* The peer may already have disconnected or not acknowledge the close. */ }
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
                        connection.TrySend(Wire.EncodeError("full"));
                        connection.RequestClose();
                    }
                    continue;
                }
                if (type == "input")
                {
                    if (connection.PlayerId == 0) continue; // Not joined yet.
                    // Per-connection rate limit: 60 inputs/sec. Flooders are dropped.
                    DateTimeOffset now = DateTimeOffset.UtcNow;
                    if (now - windowStart > TimeSpan.FromSeconds(1))
                    {
                        windowStart = now;
                        inputCountInWindow = 0;
                    }
                    inputCountInWindow++;
                    if (inputCountInWindow > GameConfig.MaxInputsPerSecondPerPlayer) break;
                    if (!Wire.TryDecodeInput(text, out InputCommand input)) continue;
                    host.TryEnqueueInput(new InputEnvelope(connection.PlayerId, Validation.ClampInput(input)));
                    continue;
                }
                if (type == "ping")
                {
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

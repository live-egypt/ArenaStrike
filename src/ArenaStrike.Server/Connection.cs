using System.Net.WebSockets;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace ArenaStrike.Server
{
    /// <summary>
    /// One WebSocket connection. Outbound traffic goes through a bounded
    /// channel (capacity 4, DropOldest): a slow client drops snapshots
    /// instead of stalling the tick loop. The welcome message is stored
    /// separately and is sent before the next snapshot, so it is never
    /// dropped by the snapshot backpressure policy.
    /// </summary>
    public sealed class Connection
    {
        private const int DrainCloseAbortAfterMs = 5000;
        private readonly WebSocket _socket;
        private readonly ILogger _logger;
        private readonly Channel<string> _outgoing;
        private readonly object _welcomeLock = new object();
        private readonly object _lifecycleLock = new object();
        private readonly CancellationTokenSource _closeCts = new CancellationTokenSource();
        private string? _welcomeJson;
        private int _closeRequested;
        private int _drainCloseRequested;
        private int _joinStarted;
        private int _playerId;

        public Connection(WebSocket socket, ILogger logger)
        {
            _socket = socket;
            _logger = logger;
            _outgoing = Channel.CreateBounded<string>(new BoundedChannelOptions(4)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
            });
        }

        public Guid Id { get; } = Guid.NewGuid();
        public int PlayerId => Volatile.Read(ref _playerId);
        public string? Name { get; set; }
        public bool CloseRequested => Volatile.Read(ref _closeRequested) != 0;
        public bool DrainCloseRequested => Volatile.Read(ref _drainCloseRequested) != 0;
        public CancellationToken CloseToken => _closeCts.Token;

        // A client can send repeated hello frames before the tick thread assigns PlayerId.
        // Atomically allow only one pending join per socket.
        public bool TryBeginJoin() => Interlocked.CompareExchange(ref _joinStarted, 1, 0) == 0;

        public bool TryAssignPlayerId(Func<int> allocatePlayerId)
        {
            ArgumentNullException.ThrowIfNull(allocatePlayerId);
            lock (_lifecycleLock)
            {
                if (_closeRequested != 0 || _drainCloseRequested != 0) return false;
                int playerId = allocatePlayerId();
                if (playerId <= 0) return false;
                Volatile.Write(ref _playerId, playerId);
                return true;
            }
        }

        public bool TrySend(string json)
        {
            return _outgoing.Writer.TryWrite(json);
        }

        public void SendWelcome(string json)
        {
            lock (_welcomeLock)
            {
                _welcomeJson = json;
            }
        }

        public void RequestClose()
        {
            lock (_lifecycleLock)
            {
                Volatile.Write(ref _closeRequested, 1);
            }
            try { _closeCts.Cancel(); } catch (ObjectDisposedException) { }
        }

        /// <summary>
        /// Graceful rejection close. Delivers every frame already queued (for
        /// example the "full" rejection error), then half-closes the WebSocket
        /// so the client receives the queued frame before the close handshake
        /// finishes. Cancelling a pending ReceiveAsync hard-aborts the
        /// underlying connection, which would silently drop the queued error
        /// and leave the client with a bare TCP reset, so the receive loop is
        /// left blocked until the client answers the handshake. A hard abort
        /// is armed as a fallback so an unresponsive client cannot hold the
        /// connection slot indefinitely.
        /// </summary>
        public void RequestDrainClose()
        {
            // Serialize drain-close against player assignment. A connection
            // that has begun closing must never become an active player.
            lock (_lifecycleLock)
            {
                if (_closeRequested != 0 || _drainCloseRequested != 0) return;
                Volatile.Write(ref _drainCloseRequested, 1);
            }
            _outgoing.Writer.TryComplete();
            try { _closeCts.CancelAfter(DrainCloseAbortAfterMs); }
            catch (ObjectDisposedException) { }
        }

        /// <summary>
        /// Queues a final rejection frame before completing the outbound
        /// channel and beginning the graceful WebSocket close handshake.
        /// </summary>
        public bool TryRejectAndDrainClose(string json)
        {
            bool queued = TrySend(json);
            RequestDrainClose();
            return queued;
        }

        public void Complete()
        {
            _outgoing.Writer.TryComplete();
            try { _closeCts.Cancel(); } catch (ObjectDisposedException) { }
            _closeCts.Dispose();
        }

        public async Task RunSendLoopAsync(CancellationToken ct)
        {
            // The same connection token controls both the receive loop and the
            // outbound socket operation. RequestDrainClose allows the queued
            // rejection frame to drain, then cancels this linked token after
            // DrainCloseAbortAfterMs so a slow reader cannot pin SendAsync and
            // prevent HandleConnectionAsync from completing.
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct, _closeCts.Token);
            CancellationToken sendToken = linkedCts.Token;

            try
            {
                await foreach (string json in _outgoing.Reader.ReadAllAsync(sendToken))
                {
                    string? welcome;
                    lock (_welcomeLock)
                    {
                        welcome = _welcomeJson;
                        _welcomeJson = null;
                    }
                    if (welcome != null)
                    {
                        if (!await TrySendRawAsync(welcome, sendToken)) break;
                    }
                    if (!await TrySendRawAsync(json, sendToken)) break;
                    if (CloseRequested) break;
                }
                // Drain close: the channel was completed by RequestDrainClose
                // after queueing the final frame (e.g. the "full" rejection
                // error). Half-close so the client receives the queued frame
                // and can answer the close handshake instead of being reset
                // with the frame still queued.
                if (DrainCloseRequested && !CloseRequested && !sendToken.IsCancellationRequested)
                {
                    await TryCloseOutputAsync(sendToken);
                }
            }
            catch (OperationCanceledException) when (linkedCts.IsCancellationRequested)
            {
                // Expected on shutdown, disconnect, or the bounded drain-close fallback.
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Send loop ended for connection {ConnectionId}", Id);
            }
        }

        private async Task TryCloseOutputAsync(CancellationToken ct)
        {
            try
            {
                if (_socket.State == WebSocketState.Open)
                {
                    await _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", ct);
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is WebSocketException || ex is ObjectDisposedException)
            {
                // Socket already gone; the armed hard-close fallback applies.
            }
        }

        private async Task<bool> TrySendRawAsync(string json, CancellationToken ct)
        {
            try
            {
                if (_socket.State != WebSocketState.Open) return false;
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
                return true;
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is WebSocketException || ex is ObjectDisposedException)
            {
                return false;
            }
        }
    }
}

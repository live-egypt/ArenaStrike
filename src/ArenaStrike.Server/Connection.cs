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
        private readonly WebSocket _socket;
        private readonly ILogger _logger;
        private readonly Channel<string> _outgoing;
        private readonly object _welcomeLock = new object();
        private readonly object _lifecycleLock = new object();
        private readonly CancellationTokenSource _closeCts = new CancellationTokenSource();
        private string? _welcomeJson;
        private int _closeRequested;
        private int _joinStarted;
        private int _playerId;
        private int _helloReceived;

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
        public CancellationToken CloseToken => _closeCts.Token;

        // A client can send repeated hello frames before the tick thread assigns PlayerId.
        // Atomically allow only one pending join per socket.
        public bool TryBeginJoin() => Interlocked.CompareExchange(ref _joinStarted, 1, 0) == 0;

        // Once a hello frame has been seen, the 5-second pre-join deadline no
        // longer applies: PlayerId is assigned asynchronously by the tick thread,
        // so a joined client may legally stay silent on the input channel.
        public bool HelloReceived => Volatile.Read(ref _helloReceived) != 0;

        public void MarkHelloReceived() => Volatile.Write(ref _helloReceived, 1);

        public bool TryAssignPlayerId(int playerId)
        {
            lock (_lifecycleLock)
            {
                if (_closeRequested != 0) return false;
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

        public void Complete()
        {
            _outgoing.Writer.TryComplete();
            try { _closeCts.Cancel(); } catch (ObjectDisposedException) { }
            _closeCts.Dispose();
        }

        public async Task RunSendLoopAsync(CancellationToken ct)
        {
            try
            {
                await foreach (string json in _outgoing.Reader.ReadAllAsync(ct))
                {
                    string? welcome;
                    lock (_welcomeLock)
                    {
                        welcome = _welcomeJson;
                        _welcomeJson = null;
                    }
                    if (welcome != null)
                    {
                        if (!await TrySendRawAsync(welcome, ct)) break;
                    }
                    if (!await TrySendRawAsync(json, ct)) break;
                    if (CloseRequested) break;
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Expected on shutdown / disconnect.
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Send loop ended for connection {ConnectionId}", Id);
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

using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ArenaStrike.Core;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Thin WebSocket transport. No networking library (no Mirror, FishNet,
    /// NGO, Photon). The server is ASP.NET Core WebSocket; the client is
    /// System.Net.WebSockets.ClientWebSocket. The wire format is JSON
    /// (see Core/Wire.cs). This class only moves bytes: it never decides
    /// gameplay outcomes. All outcomes come from Core.Simulation on the
    /// server and from snapshots.
    ///
    /// Threading: the receive loop runs on a background Task and pushes
    /// complete text frames into Incoming (ConcurrentQueue). The Unity
    /// main thread drains Incoming in Update (see ClientBootstrap).
    /// Never touch UnityEngine objects from the background task.
    /// </summary>
    public sealed class UnityWebSocketClient : IDisposable
    {
        // Snapshots are state, not events: retain only the newest one. Control
        // messages are loss-intolerant and use a small bounded FIFO.
        private const int MaxIncomingControlMessages = 16;
        private const int MaxOutgoingControlMessages = 8;
        private readonly object _incomingLock = new object();
        private readonly object _outgoingLock = new object();
        private readonly Queue<string> _incomingControl = new Queue<string>();
        private readonly Queue<string> _outgoingControl = new Queue<string>();
        private string _latestSnapshot;
        private string _latestInput;
        private ClientWebSocket _socket;
        private CancellationTokenSource _cts;
        private Task _receiveTask;
        private Task _sendTask;
        private volatile string _transportFault;

        public bool IsConnected
        {
            get { return _socket != null && _socket.State == WebSocketState.Open; }
        }

        public string TransportFault { get { return _transportFault; } }
        public string ServerUrl { get; set; } = string.Empty;
        internal bool IsEditor { get; set; }
        internal bool IsDevelopmentBuild { get; set; }
        internal bool IsMobilePlatform { get; set; }
        public string PlayerName { get; set; } = "Player";

        // Called by Unity's main thread. Control messages are drained before
        // the latest snapshot so welcome is always observed before game state.
        public bool TryDequeueIncoming(out string json)
        {
            lock (_incomingLock)
            {
                if (_incomingControl.Count > 0)
                {
                    json = _incomingControl.Dequeue();
                    return true;
                }
                if (_latestSnapshot != null)
                {
                    json = _latestSnapshot;
                    _latestSnapshot = null;
                    return true;
                }
            }
            json = null;
            return false;
        }

        public async Task ConnectAsync()
        {
            if (_socket != null) throw new InvalidOperationException("Transport is already initialized.");
            if (!ServerUrlPolicy.IsAllowedWebSocketUrl(
                ServerUrl, IsEditor, IsDevelopmentBuild, IsMobilePlatform))
            {
                throw new InvalidOperationException(
                    "ServerUrl must be an absolute WebSocket URL without credentials; ws:// is limited to the Editor and desktop Development Builds.");
            }

            _cts = new CancellationTokenSource();
            _socket = new ClientWebSocket();
            await _socket.ConnectAsync(new Uri(ServerUrl), _cts.Token);
            _receiveTask = ReceiveLoopAsync(_cts.Token);
            _sendTask = SendLoopAsync(_cts.Token);
            Enqueue(Wire.EncodeHello(PlayerName));
        }

        // Inputs are replaceable state: coalesce them to the newest command
        // instead of allowing a stale backlog to build during network stalls.
        // Control frames (hello/ping) are bounded and never silently dropped.
        public bool Enqueue(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            if (!Wire.TryGetMessageType(json, out string type)) return false;
            lock (_outgoingLock)
            {
                if (type == "input")
                {
                    if (!Wire.TryDecodeInput(json, out InputCommand incoming)) return false;
                    if (_latestInput != null && Wire.TryDecodeInput(_latestInput, out InputCommand pending))
                    {
                        // Fire and reload are one-shot events, not replaceable
                        // state: latch them so input coalescing can never drop
                        // a press that has not been sent yet.
                        incoming.Fire = incoming.Fire || pending.Fire;
                        incoming.Reload = incoming.Reload || pending.Reload;
                    }
                    _latestInput = Wire.EncodeInput(incoming);
                    return true;
                }
                if (_outgoingControl.Count >= MaxOutgoingControlMessages)
                {
                    FailTransport("outgoing control queue limit exceeded");
                    return false;
                }
                _outgoingControl.Enqueue(json);
                return true;
            }
        }

        public void Dispose()
        {
            try { if (_cts != null) _cts.Cancel(); } catch (Exception) { }
            try { if (_socket != null) _socket.Abort(); } catch (Exception) { }
            if (_socket != null) _socket.Dispose();
            if (_cts != null) _cts.Dispose();
            _socket = null;
            _cts = null;
        }

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            byte[] buffer = new byte[4096];
            using (var message = new MemoryStream(4096))
            {
                try
                {
                    while (!ct.IsCancellationRequested && _socket.State == WebSocketState.Open)
                    {
                        WebSocketReceiveResult result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                        if (result.MessageType == WebSocketMessageType.Close) break;
                        if (result.MessageType != WebSocketMessageType.Text)
                        {
                            FailTransport("unsupported binary WebSocket message");
                            break;
                        }

                        // Enforce the byte limit before buffering the fragment. Decode
                        // only after EndOfMessage so UTF-8 characters split across
                        // fragments are handled correctly.
                        if (message.Length + result.Count > GameConfig.MaxSnapshotMessageBytes)
                        {
                            FailTransport("incoming WebSocket message exceeded size limit");
                            break;
                        }
                        message.Write(buffer, 0, result.Count);
                        if (!result.EndOfMessage) continue;

                        string json = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                        message.SetLength(0);
                        if (!Wire.TryGetMessageType(json, out string type)) continue;

                        if (type == "snap")
                        {
                            lock (_incomingLock) _latestSnapshot = json;
                            continue;
                        }

                        lock (_incomingLock)
                        {
                            if (_incomingControl.Count >= MaxIncomingControlMessages)
                            {
                                FailTransport("incoming control queue limit exceeded");
                                break;
                            }
                            _incomingControl.Enqueue(json);
                        }
                    }
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    FailTransport("receive loop failed: " + ex.GetType().Name);
                }
            }
        }

        private async Task SendLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    string json = null;
                    lock (_outgoingLock)
                    {
                        if (_outgoingControl.Count > 0) json = _outgoingControl.Dequeue();
                        else if (_latestInput != null)
                        {
                            json = _latestInput;
                            _latestInput = null;
                        }
                    }
                    if (json == null)
                    {
                        await Task.Delay(5, ct);
                        continue;
                    }
                    if (_socket.State != WebSocketState.Open) break;
                    byte[] bytes = Encoding.UTF8.GetBytes(json);
                    await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                FailTransport("send loop failed: " + ex.GetType().Name);
            }
        }

        private void FailTransport(string reason)
        {
            if (_transportFault != null) return;
            _transportFault = reason;
            try { if (_socket != null) _socket.Abort(); } catch (Exception) { }
            try { if (_cts != null) _cts.Cancel(); } catch (ObjectDisposedException) { }
        }
    }
}

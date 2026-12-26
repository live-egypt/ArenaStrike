using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.Channels;
using ArenaStrike.Core;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ArenaStrike.Server
{
    /// <summary>
    /// The authoritative loop. One thread owns the GameState.
    /// Includes built-in System.Diagnostics.Metrics instrumentation and
    /// deterministic BotBrain AI opponents that automatically yield slots
    /// when human players join.
    /// </summary>
    public sealed class GameHost : BackgroundService
    {
        private static readonly Meter ServerMeter = new Meter("ArenaStrike.Server", "1.0.0");
        private static readonly Histogram<double> TickDurationMs =
            ServerMeter.CreateHistogram<double>("arenastrike.tick.duration_ms");

        private readonly ConnectionManager _connections;
        private readonly ILogger<GameHost> _logger;
        private readonly GameState _state = new GameState();
        private readonly Channel<InputEnvelope> _inputs;
        private readonly Channel<JoinCommand> _joins;
        private readonly Channel<LeaveCommand> _leaves;
        // Bounded active-player slots decouple storage indices from monotonic PlayerIds.
        // Collection order is explicitly ascending PlayerId for deterministic ticks.
        private readonly PlayerInputSlots _inputSlots = new PlayerInputSlots();
        private readonly List<int> _botPlayerIds = new List<int>();
        private readonly InputCommand[] _inputArray = new InputCommand[GameConfig.MaxPlayers];
        private readonly int[] _inputPlayerIds = new int[GameConfig.MaxPlayers];
        private readonly DateTimeOffset _startedAt = DateTimeOffset.UtcNow;
        private readonly int _targetBotPopulatedPlayers;
        private int _tickCache;
        private int _playerCountCache;
        private int _humanPlayerCountCache;

        public GameHost(ConnectionManager connections, ILogger<GameHost> logger)
        {
            _connections = connections;
            _logger = logger;
            _targetBotPopulatedPlayers = ReadTargetBotPlayers();
            _inputs = Channel.CreateBounded<InputEnvelope>(new BoundedChannelOptions(1024)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
            });
            _joins = Channel.CreateBounded<JoinCommand>(new BoundedChannelOptions(64)
            {
                // TryWrite fails when full; the connection is explicitly rejected.
                // Never silently evict an earlier accepted join.
                FullMode = BoundedChannelFullMode.Wait,
            });
            _leaves = Channel.CreateBounded<LeaveCommand>(new BoundedChannelOptions(128)
            {
                // Capacity exceeds the hard concurrent-connection limit so every
                // accepted player can enqueue a leave without being silently dropped.
                FullMode = BoundedChannelFullMode.Wait,
            });
            Simulation.Reset(_state);
        }

        public int CurrentTick => Volatile.Read(ref _tickCache);
        public int PlayerCount => Volatile.Read(ref _playerCountCache);
        public int HumanPlayerCount => Volatile.Read(ref _humanPlayerCountCache);
        public int BotCount => _botPlayerIds.Count;
        public double UptimeSeconds => (DateTimeOffset.UtcNow - _startedAt).TotalSeconds;

        public bool TryEnqueueInput(InputEnvelope envelope)
        {
            return _inputs.Writer.TryWrite(envelope);
        }

        public bool RequestJoin(string name, Connection connection)
        {
            return _joins.Writer.TryWrite(new JoinCommand(name, connection));
        }

        public bool RequestLeave(int playerId)
        {
            if (playerId <= 0) return false;
            return _leaves.Writer.TryWrite(new LeaveCommand(playerId));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromTicks(333333));
            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    long startTs = Stopwatch.GetTimestamp();
                    DrainJoins();
                    DrainLeaves();
                    RebalanceBots();
                    DrainInputs();
                    InjectBotInputs();
                    StepAndBroadcast();
                    double elapsedMs = Stopwatch.GetElapsedTime(startTs).TotalMilliseconds;
                    TickDurationMs.Record(elapsedMs);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown.
            }
        }

        private void DrainJoins()
        {
            while (_joins.Reader.TryRead(out JoinCommand? join))
            {
                if (join == null) continue;
                int playerId = 0;
                int evictedBotId = 0;
                bool assigned = join.Connection.TryAssignPlayerId(() =>
                {
                    // Serialize bot eviction, slot allocation and player allocation
                    // against connection close.
                    if (_state.PlayerCount >= GameConfig.MaxPlayers && _botPlayerIds.Count > 0)
                    {
                        evictedBotId = _botPlayerIds[_botPlayerIds.Count - 1];
                        _botPlayerIds.RemoveAt(_botPlayerIds.Count - 1);
                        _inputSlots.Release(evictedBotId);
                        Simulation.RemovePlayer(_state, evictedBotId);
                    }
                    if (_state.PlayerCount >= GameConfig.MaxPlayers) return 0;
                    if (!Simulation.TryAddPlayer(_state, out playerId)) return 0;
                    if (!_inputSlots.TryAssign(playerId))
                    {
                        Simulation.RemovePlayer(_state, playerId);
                        playerId = 0;
                        return 0;
                    }
                    return playerId;
                });
                if (!assigned)
                {
                    // A closing connection never evicts a bot or enters the simulation.
                    if (!join.Connection.CloseRequested && !join.Connection.DrainCloseRequested)
                    {
                        join.Connection.TryRejectAndDrainClose(Wire.EncodeError("full"));
                    }
                    continue;
                }
                if (evictedBotId > 0)
                    _logger.LogInformation("Bot {BotId} yielded slot to human player", evictedBotId);
                join.Connection.Name = join.Name;
                join.Connection.SendWelcome(Wire.EncodeWelcome(playerId, _state.Tick));
                _logger.LogInformation("Player {PlayerId} joined as {Name}", playerId, join.Name);
            }
        }

        private void DrainLeaves()
        {
            while (_leaves.Reader.TryRead(out LeaveCommand? leave))
            {
                if (leave == null) continue;
                _inputSlots.Release(leave.PlayerId);
                Simulation.RemovePlayer(_state, leave.PlayerId);
                _logger.LogInformation("Player {PlayerId} left", leave.PlayerId);
            }
        }

        private void RebalanceBots()
        {
            if (_targetBotPopulatedPlayers <= 0) return;

            int humanCount = _state.PlayerCount - _botPlayerIds.Count;
            if (humanCount <= 0)
            {
                // Keep arena idle with zero bots when no humans are connected.
                for (int i = _botPlayerIds.Count - 1; i >= 0; i--)
                {
                    _inputSlots.Release(_botPlayerIds[i]);
                    Simulation.RemovePlayer(_state, _botPlayerIds[i]);
                }
                _botPlayerIds.Clear();
                return;
            }

            while (_state.PlayerCount < _targetBotPopulatedPlayers && _state.PlayerCount < GameConfig.MaxPlayers)
            {
                if (!Simulation.TryAddPlayer(_state, out int botId)) break;
                if (!_inputSlots.TryAssign(botId))
                {
                    Simulation.RemovePlayer(_state, botId);
                    break;
                }
                _botPlayerIds.Add(botId);
                _logger.LogInformation("Spawned AI bot {BotId}", botId);
            }

            while (_state.PlayerCount > _targetBotPopulatedPlayers && _botPlayerIds.Count > 0)
            {
                int botId = _botPlayerIds[_botPlayerIds.Count - 1];
                _botPlayerIds.RemoveAt(_botPlayerIds.Count - 1);
                _inputSlots.Release(botId);
                Simulation.RemovePlayer(_state, botId);
            }
        }

        private void DrainInputs()
        {
            while (_inputs.Reader.TryRead(out InputEnvelope? envelope))
            {
                if (envelope == null) continue;
                if (envelope.PlayerId <= 0) continue;
                if (_state.FindPlayer(envelope.PlayerId) < 0) continue;
                if (!Validation.IsTickPlausible(envelope.Input.Tick, _state.Tick)) continue;
                _inputSlots.TrySet(envelope.PlayerId, envelope.Input);
            }
        }

        private void InjectBotInputs()
        {
            for (int i = 0; i < _botPlayerIds.Count; i++)
            {
                int botId = _botPlayerIds[i];
                _inputSlots.TrySet(botId, BotBrain.Decide(_state, botId));
            }
        }

        private void StepAndBroadcast()
        {
            int count = _inputSlots.Collect(_inputArray, _inputPlayerIds);
            Simulation.Step(_state, _inputArray, _inputPlayerIds, count);
            Volatile.Write(ref _tickCache, (int)_state.Tick);
            Volatile.Write(ref _playerCountCache, _state.PlayerCount);
            Volatile.Write(ref _humanPlayerCountCache, _state.PlayerCount - _botPlayerIds.Count);
            string snapshot = Wire.EncodeSnapshot(_state);
            _connections.Broadcast(snapshot);
        }

        private static int ReadTargetBotPlayers()
        {
            string? raw = Environment.GetEnvironmentVariable("ARENASTRIKE_MIN_PLAYERS");
            if (int.TryParse(raw, out int parsed) && parsed >= 0 && parsed <= GameConfig.MaxPlayers)
            {
                return parsed;
            }
            return 3; // 1 human + 2 AI bots by default
        }
    }
}

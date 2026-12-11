using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// The whole authoritative world. Plain arrays, no dictionaries, no
    /// floating point, no randomness, no wall clock. CopyFrom is used for
    /// prediction (snapshot -> predicted state) and for tests.
    /// Players array order is part of the state: it is join order with
    /// swap-remove on leave. All machines that apply the same operations
    /// in the same order get the same order, so no sorting is needed.
    /// </summary>
    public sealed class GameState
    {
        public uint Tick;
        public PlayerState[] Players;
        public int PlayerCount;
        public ProjectileState[] Projectiles;
        public int ProjectileCount;
        public GameEvent[] Events;
        public int EventCount;
        public int NextPlayerId;
        public int NextProjectileId;

        // Per-match scratch storage for transactional round placement.
        // It is not authoritative state and is intentionally not copied/hashed.
        internal Vec2[] SpawnScratch;

        public GameState()
        {
            Players = new PlayerState[GameConfig.MaxPlayers];
            Projectiles = new ProjectileState[GameConfig.MaxProjectiles];
            Events = new GameEvent[GameConfig.MaxEventsPerTick];
            SpawnScratch = new Vec2[GameConfig.MaxPlayers];
        }

        public void CopyFrom(GameState other)
        {
            Tick = other.Tick;
            PlayerCount = other.PlayerCount;
            ProjectileCount = other.ProjectileCount;
            EventCount = other.EventCount;
            NextPlayerId = other.NextPlayerId;
            NextProjectileId = other.NextProjectileId;
            Array.Copy(other.Players, Players, other.PlayerCount);
            Array.Copy(other.Projectiles, Projectiles, other.ProjectileCount);
            Array.Copy(other.Events, Events, other.EventCount);
        }

        public int FindPlayer(int playerId)
        {
            for (int i = 0; i < PlayerCount; i++)
            {
                if (Players[i].Id == playerId) return i;
            }
            return -1;
        }

        public bool TryGetPlayer(int playerId, out PlayerState player)
        {
            int idx = FindPlayer(playerId);
            if (idx < 0)
            {
                player = default(PlayerState);
                return false;
            }
            player = Players[idx];
            return true;
        }
    }
}

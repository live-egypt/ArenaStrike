using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// Transient event produced by one tick. Events are NOT persistent state:
    /// they are cleared at the start of every Step and are only carried in
    /// the snapshot for that tick so clients can play feedback (hit, death).
    /// </summary>
    public struct GameEvent
    {
        public const int Kill = 1;
        public const int Respawn = 2;
        // Global match-level event: PlayerId = 0 (never a valid player id,
        // ids start at 1); OtherId is unused.
        public const int MatchReset = 3;

        public int Type;
        public int PlayerId;
        public int OtherId;
        public uint Tick;

        public GameEvent(int type, int playerId, int otherId, uint tick)
        {
            Type = type;
            PlayerId = playerId;
            OtherId = otherId;
            Tick = tick;
        }
    }
}

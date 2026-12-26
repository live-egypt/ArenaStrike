using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// Client-side prediction + reconciliation, in the shared Core so that
    /// .NET tests and the Unity client exercise the exact same code.
    ///
    /// Flow: the client applies its own input immediately to Predicted
    /// (so movement feels instant), then when an authoritative snapshot
    /// arrives it resets Predicted to the snapshot and replays every
    /// local input with Tick &gt; snapshot.Tick. Other players are NOT
    /// predicted: they are interpolated from snapshots (see Unity
    /// SnapshotInterpolator). This keeps prediction to one player and
    /// keeps the code small enough to be obviously correct.
    /// </summary>
    public sealed class PredictionBuffer
    {
        private static readonly InputCommand[] EmptyInputs = new InputCommand[0];
        private static readonly int[] EmptyIds = new int[0];
        private readonly GameState _predicted = new GameState();

        public GameState Predicted
        {
            get { return _predicted; }
        }

        public uint LastAckedTick { get; private set; }
        public bool HasState { get; private set; }

        public void Reset(GameState snapshot)
        {
            _predicted.CopyFrom(snapshot);
            LastAckedTick = snapshot.Tick;
            HasState = true;
        }

        /// <summary>
        /// Replay local inputs in Tick order. Inputs whose Tick is at or before
        /// the last applied tick (duplicates or out-of-order deliveries) are
        /// skipped so they never advance the simulation twice. Gaps are
        /// filled with empty inputs (standing still).
        /// </summary>
        public void Replay(InputCommand[] inputs, int[] inputPlayerIds, int inputCount, int localPlayerId)
        {
            if (!HasState) return;
            if (inputs == null || inputPlayerIds == null) return;
            // Collect only this player's inputs, in order.
            // Caller guarantees ascending Tick order.
            uint nextTick = LastAckedTick + 1;
            InputCommand[] one = new InputCommand[1];
            int[] oneId = new int[1];
            oneId[0] = localPlayerId;
            for (int i = 0; i < inputCount; i++)
            {
                if (inputPlayerIds[i] != localPlayerId) continue;
                uint t = inputs[i].Tick;
                if (t < nextTick) continue;
                while (nextTick < t)
                {
                    Simulation.Step(_predicted, EmptyInputs, EmptyIds, 0);
                    nextTick++;
                }
                one[0] = inputs[i];
                Simulation.Step(_predicted, one, oneId, 1);
                nextTick = t + 1;
            }
            LastAckedTick = _predicted.Tick;
        }
    }
}

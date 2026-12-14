using System.Collections.Generic;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Phase 5 (determinism) replay coverage: the same fixed scripted input
    /// stream applied to two independent simulations must produce identical
    /// per-tick FNV-1a state hashes. The hash walks every int/bool field of
    /// the authoritative state in a canonical array order, so any drift in
    /// movement, combat, respawns, projectiles, or event order is caught.
    /// Cross-runtime (.NET vs Unity IL2CPP) replay remains a separate gate:
    /// it needs a licensed Unity runner and is recorded BLOCKED until then.
    /// </summary>
    [TestFixture]
    public class DeterministicReplayTests
    {
        private const int ReplayTicks = 600;
        private const int ReplayPlayers = 4;
        private const int HashEveryTicks = 60;

        [Test]
        public void FixedInputReplay_TwoRuns_ProduceIdenticalHashSequence()
        {
            List<uint> run1 = RunReplay();
            List<uint> run2 = RunReplay();

            Assert.That(run1, Is.Not.Empty, "Replay must produce periodic state hashes.");
            Assert.That(run2, Is.EqualTo(run1),
                "Two identical input replays must produce identical state hash sequences.");
        }

        [Test]
        public void FixedInputReplay_DivergentInputs_ProduceDifferentHash()
        {
            List<uint> baseline = RunReplay();
            List<uint> altered = RunReplay(alteredInputsForPlayer: 2);

            Assert.That(altered, Is.Not.EqualTo(baseline),
                "Changing one player's inputs must change the state hash sequence.");
        }

        private static List<uint> RunReplay(int alteredInputsForPlayer = -1)
        {
            var state = new GameState();
            Simulation.Reset(state);

            var playerIds = new int[ReplayPlayers];
            for (int i = 0; i < ReplayPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out playerIds[i]), Is.True);
            }

            var inputs = new InputCommand[ReplayPlayers];
            var hashes = new List<uint>();
            for (uint t = 0; t < ReplayTicks; t++)
            {
                for (int i = 0; i < ReplayPlayers; i++)
                {
                    inputs[i] = ScriptedInput(t, i, i == alteredInputsForPlayer);
                }
                Simulation.Step(state, inputs, playerIds, ReplayPlayers);
                if (t % HashEveryTicks == HashEveryTicks - 1)
                {
                    hashes.Add(HashState(state));
                }
            }
            return hashes;
        }

        private static InputCommand ScriptedInput(uint tick, int playerIndex, bool altered)
        {
            uint p = (uint)playerIndex;
            if (altered) p += 5;
            int moveX = (int)((tick / (7 + p)) % 3) - 1;
            int moveY = (int)((tick / (11 + p)) % 3) - 1;
            bool fire = (tick % (17 + p)) == 0;
            uint stancePhase = tick % 90;
            int stance = stancePhase < 30
                ? GameConfig.StanceStand
                : (stancePhase < 60 ? GameConfig.StanceCrouch : GameConfig.StanceProne);
            bool sprint = (tick % 120) < 40;
            bool reload = (tick % 97) == 0;
            return new InputCommand(tick + 1, moveX, moveY, fire, stance, 0, sprint, reload, 0);
        }

        internal static uint HashState(GameState state)
        {
            uint h = 2166136261u;
            h = HashInt(h, (int)state.Tick);
            h = HashInt(h, state.PlayerCount);
            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState p = state.Players[i];
                h = HashInt(h, p.Id);
                h = HashInt(h, p.X);
                h = HashInt(h, p.Y);
                h = HashInt(h, p.Health);
                h = HashInt(h, p.Alive ? 1 : 0);
                h = HashInt(h, (int)p.RespawnTick);
                h = HashInt(h, p.FireCooldown);
                h = HashInt(h, p.FacingX);
                h = HashInt(h, p.FacingY);
                h = HashInt(h, p.Kills);
                h = HashInt(h, p.Deaths);
                h = HashInt(h, p.Stance);
                h = HashInt(h, p.Lean);
                h = HashInt(h, p.Stamina);
                h = HashInt(h, p.Ammo);
                h = HashInt(h, p.ReloadTicks);
                h = HashInt(h, p.Weapon);
            }
            h = HashInt(h, state.ProjectileCount);
            for (int i = 0; i < state.ProjectileCount; i++)
            {
                ProjectileState pr = state.Projectiles[i];
                h = HashInt(h, pr.Id);
                h = HashInt(h, pr.OwnerId);
                h = HashInt(h, pr.X);
                h = HashInt(h, pr.Y);
                h = HashInt(h, pr.VelX);
                h = HashInt(h, pr.VelY);
                h = HashInt(h, pr.LifeTicks);
            }
            h = HashInt(h, state.EventCount);
            for (int i = 0; i < state.EventCount; i++)
            {
                GameEvent ev = state.Events[i];
                h = HashInt(h, ev.Type);
                h = HashInt(h, ev.PlayerId);
                h = HashInt(h, ev.OtherId);
                h = HashInt(h, (int)ev.Tick);
            }
            h = HashInt(h, state.NextPlayerId);
            h = HashInt(h, state.NextProjectileId);
            return h;
        }

        private static uint HashInt(uint hash, int value)
        {
            return (hash ^ unchecked((uint)value)) * 16777619u;
        }
    }
}

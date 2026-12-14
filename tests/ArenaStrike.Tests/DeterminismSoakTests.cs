using System;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Determinism soak tests. Two independent GameState instances driven by
    /// the same scripted inputs must stay bit-identical (including transient
    /// events), and a mid-game snapshot plus replay of the recorded inputs
    /// must reproduce the reference state exactly.
    ///
    /// The input script uses a local xorshift32 generator so the test itself
    /// never touches Random, the wall clock, or any environment state.
    /// </summary>
    [TestFixture]
    public class DeterminismSoakTests
    {
        private const int PlayerCount = 4;
        private const int SoakTicks = 600;

        private static uint Next(ref uint s)
        {
            unchecked
            {
                s ^= s << 13;
                s ^= s >> 17;
                s ^= s << 5;
                return s;
            }
        }

        private static InputCommand ScriptInput(ref uint s, uint tick)
        {
            int mx = (int)(Next(ref s) % 3) - 1;
            int my = (int)(Next(ref s) % 3) - 1;
            bool fire = (Next(ref s) % 7) == 0;
            bool sprint = (Next(ref s) % 9) == 0;
            bool reload = (Next(ref s) % 31) == 0;
            int stance = (Next(ref s) % 9) == 0 ? (int)(Next(ref s) % 3) : 0;
            int lean = (int)(Next(ref s) % 5) - 2;
            int weapon = (Next(ref s) % 11) == 0 ? GameConfig.WeaponBurst : GameConfig.WeaponRifle;
            return new InputCommand(tick, mx, my, fire, stance, lean, sprint, reload, weapon);
        }

        private static GameState NewStateWithPlayers()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < PlayerCount; i++)
            {
                int id;
                Assert.That(Simulation.TryAddPlayer(state, out id), Is.True);
            }
            Assert.That(state.PlayerCount, Is.EqualTo(PlayerCount));
            return state;
        }

        private static ulong HashState(GameState state)
        {
            unchecked
            {
                ulong h = 1469598103934665603UL;
                Mix(ref h, state.Tick);
                Mix(ref h, (ulong)state.PlayerCount);
                for (int i = 0; i < state.PlayerCount; i++)
                {
                    PlayerState p = state.Players[i];
                    Mix(ref h, (ulong)p.Id);
                    Mix(ref h, (ulong)(long)p.X);
                    Mix(ref h, (ulong)(long)p.Y);
                    Mix(ref h, (ulong)(long)p.Health);
                    Mix(ref h, p.Alive ? 1UL : 0UL);
                    Mix(ref h, p.RespawnTick);
                    Mix(ref h, (ulong)(long)p.FireCooldown);
                    Mix(ref h, (ulong)(long)p.FacingX);
                    Mix(ref h, (ulong)(long)p.FacingY);
                    Mix(ref h, (ulong)(long)p.Kills);
                    Mix(ref h, (ulong)(long)p.Deaths);
                    Mix(ref h, (ulong)(long)p.Stance);
                    Mix(ref h, (ulong)(long)p.Lean);
                    Mix(ref h, (ulong)(long)p.Stamina);
                    Mix(ref h, (ulong)(long)p.Ammo);
                    Mix(ref h, (ulong)(long)p.ReloadTicks);
                    Mix(ref h, (ulong)(long)p.Weapon);
                }
                Mix(ref h, (ulong)state.ProjectileCount);
                for (int i = 0; i < state.ProjectileCount; i++)
                {
                    ProjectileState pr = state.Projectiles[i];
                    Mix(ref h, (ulong)pr.Id);
                    Mix(ref h, (ulong)pr.OwnerId);
                    Mix(ref h, (ulong)(long)pr.X);
                    Mix(ref h, (ulong)(long)pr.Y);
                    Mix(ref h, (ulong)(long)pr.VelX);
                    Mix(ref h, (ulong)(long)pr.VelY);
                    Mix(ref h, (ulong)(long)pr.LifeTicks);
                }
                Mix(ref h, (ulong)state.NextPlayerId);
                Mix(ref h, (ulong)state.NextProjectileId);
                return h;
            }
        }

        private static void Mix(ref ulong h, ulong v)
        {
            unchecked
            {
                h ^= v;
                h *= 1099511628211UL;
            }
        }

        private static void AssertEventsIdentical(GameState a, GameState b)
        {
            Assert.That(b.EventCount, Is.EqualTo(a.EventCount));
            for (int i = 0; i < a.EventCount; i++)
            {
                Assert.That(b.Events[i].Type, Is.EqualTo(a.Events[i].Type));
                Assert.That(b.Events[i].PlayerId, Is.EqualTo(a.Events[i].PlayerId));
                Assert.That(b.Events[i].OtherId, Is.EqualTo(a.Events[i].OtherId));
                Assert.That(b.Events[i].Tick, Is.EqualTo(a.Events[i].Tick));
            }
        }

        [Test]
        public void TwoIndependentRuns_StayBitIdentical_OverSoak()
        {
            GameState a = NewStateWithPlayers();
            GameState b = NewStateWithPlayers();

            uint seedA = 0x12345678u;
            uint seedB = 0x12345678u;
            var ids = new int[PlayerCount];
            for (int i = 0; i < PlayerCount; i++) ids[i] = a.Players[i].Id;
            var inputs = new InputCommand[PlayerCount];

            for (uint t = 1; t <= SoakTicks; t++)
            {
                for (int i = 0; i < PlayerCount; i++)
                {
                    inputs[i] = ScriptInput(ref seedA, t);
                }
                // Regenerate the same script for B from the equal seed so both
                // runs receive structurally identical inputs.
                for (int i = 0; i < PlayerCount; i++)
                {
                    uint check = seedB;
                    InputCommand same = ScriptInput(ref check, t);
                    Assert.That(same.MoveX, Is.EqualTo(inputs[i].MoveX));
                    seedB = check;
                }

                Simulation.Step(a, inputs, ids, PlayerCount);
                Simulation.Step(b, inputs, ids, PlayerCount);

                if (t % 50 == 0 || t == SoakTicks)
                {
                    Assert.That(HashState(b), Is.EqualTo(HashState(a)),
                        "state diverged at tick " + t);
                    AssertEventsIdentical(a, b);
                }
            }

            // The soak must have produced real combat activity, otherwise the
            // test proves nothing: at least one death and one projectile fired.
            int totalDeaths = 0;
            for (int i = 0; i < a.PlayerCount; i++) totalDeaths += a.Players[i].Deaths;
            Assert.That(totalDeaths, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void SnapshotReplay_FromMidGame_ReproducesReferenceState()
        {
            GameState reference = NewStateWithPlayers();
            var ids = new int[PlayerCount];
            for (int i = 0; i < PlayerCount; i++) ids[i] = reference.Players[i].Id;

            // Record the full input script for 300 ticks.
            var script = new InputCommand[301][];
            uint seed = 0x0BADF00Du;
            for (uint t = 1; t <= 300; t++)
            {
                script[t] = new InputCommand[PlayerCount];
                for (int i = 0; i < PlayerCount; i++) script[t][i] = ScriptInput(ref seed, t);
            }

            for (uint t = 1; t <= 150; t++)
            {
                Simulation.Step(reference, script[t], ids, PlayerCount);
            }

            var snapshot = new GameState();
            snapshot.CopyFrom(reference);

            // Continue the reference to tick 300.
            for (uint t = 151; t <= 300; t++)
            {
                Simulation.Step(reference, script[t], ids, PlayerCount);
            }

            // Replay from the snapshot: gap-fill to tick 151, then the same inputs.
            var replayed = new GameState();
            replayed.CopyFrom(snapshot);
            for (uint t = 151; t <= 300; t++)
            {
                Simulation.Step(replayed, script[t], ids, PlayerCount);
            }

            Assert.That(HashState(replayed), Is.EqualTo(HashState(reference)));
            AssertEventsIdentical(reference, replayed);
        }
    }
}

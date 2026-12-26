using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Tests for the simulation-core corrections: event capacity,
    /// time-based match reset, and config-driven diagonal speeds.
    /// Test positions (100, 100) and (3000, 2500) are obstacle-free
    /// (nearest padded obstacle edge is x = 1050).
    /// </summary>
    [TestFixture]
    public class MatchRulesTests
    {
        private static GameState NewStateWithOnePlayer(out int p1)
        {
            var state = new GameState();
            Simulation.Reset(state);
            Assert.That(Simulation.TryAddPlayer(state, out p1), Is.True);
            return state;
        }

        [Test]
        public void EventCapacity_CoversWorstTickOfRespawnsAndKills()
        {
            Assert.That(GameConfig.MaxEventsPerTick,
                Is.GreaterThanOrEqualTo(2 * GameConfig.MaxPlayers));
        }

        [Test]
        public void DiagonalMove_UsesConfiguredDiagonalSpeed()
        {
            var state = NewStateWithOnePlayer(out int p1);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 100;
            state.Players[idx].Y = 100;
            var input = new InputCommand(1, 1, 1, false);
            Simulation.Step(state, new[] { input }, new[] { p1 }, 1);
            Assert.That(state.Players[idx].X,
                Is.EqualTo(100 + GameConfig.DiagonalPlayerSpeedCmPerTick));
            Assert.That(state.Players[idx].Y,
                Is.EqualTo(100 + GameConfig.DiagonalPlayerSpeedCmPerTick));
        }

        [Test]
        public void DiagonalFire_UsesConfiguredProjectileSpeed()
        {
            var state = NewStateWithOnePlayer(out int p1);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 100;
            state.Players[idx].Y = 100;
            var fire = new InputCommand(1, 1, 1, true);
            Simulation.Step(state, new[] { fire }, new[] { p1 }, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Projectiles[0].VelX,
                Is.EqualTo(GameConfig.DiagonalProjectileSpeedCmPerTick));
            Assert.That(state.Projectiles[0].VelY,
                Is.EqualTo(GameConfig.DiagonalProjectileSpeedCmPerTick));
        }

        [Test]
        public void MatchEnds_ByTime_EvenWhenNobodyReachesScoreLimit()
        {
            var state = NewStateWithOnePlayer(out int p1);
            int idx = state.FindPlayer(p1);
            state.Players[idx].Kills = 3;
            state.Players[idx].X = 3000;
            state.Players[idx].Y = 2500;
            // Dead with a far respawn tick so only the reset path revives.
            state.Players[idx].Alive = false;
            state.Players[idx].RespawnTick = state.Tick + 999999u;

            while (state.Tick < (uint)GameConfig.MatchDurationTicks - 1)
            {
                Simulation.Step(state, new InputCommand[0], new int[0], 0);
            }
            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            Assert.That(state.Players[idx].Kills, Is.EqualTo(0));
            Assert.That(state.Players[idx].Deaths, Is.EqualTo(0));
            Assert.That(state.Players[idx].Alive, Is.True);
            Assert.That(state.ProjectileCount, Is.EqualTo(0));
            bool sawReset = false;
            for (int i = 0; i < state.EventCount; i++)
            {
                if (state.Events[i].Type == GameEvent.MatchReset) sawReset = true;
            }
            Assert.That(sawReset, Is.True);

            // The simulation tick is monotonic across rounds. The first reset
            // must not make the timer permanently expired on every following tick.
            int resetX = state.Players[idx].X;
            int resetY = state.Players[idx].Y;
            Simulation.Step(state, new InputCommand[0], new int[0], 0);
            Assert.That(state.Tick, Is.EqualTo((uint)GameConfig.MatchDurationTicks + 1));
            Assert.That(state.EventCount, Is.EqualTo(0));
            Assert.That(state.Players[idx].X, Is.EqualTo(resetX));
            Assert.That(state.Players[idx].Y, Is.EqualTo(resetY));

            // A second reset is due only at the next full duration boundary.
            while (state.Tick < (uint)(2 * GameConfig.MatchDurationTicks) - 1)
            {
                Simulation.Step(state, new InputCommand[0], new int[0], 0);
            }
            Simulation.Step(state, new InputCommand[0], new int[0], 0);
            Assert.That(state.Tick, Is.EqualTo((uint)(2 * GameConfig.MatchDurationTicks)));
            Assert.That(state.EventCount, Is.EqualTo(1));
            Assert.That(state.Events[0].Type, Is.EqualTo(GameEvent.MatchReset));
        }

        [Test]
        public void MatchDoesNotEnd_BeforeTimeLimit()
        {
            var state = NewStateWithOnePlayer(out int p1);
            int idx = state.FindPlayer(p1);
            state.Players[idx].Kills = 3;
            state.Players[idx].X = 3000;
            state.Players[idx].Y = 2500;

            for (int i = 0; i < 100; i++)
            {
                Simulation.Step(state, new InputCommand[0], new int[0], 0);
            }

            Assert.That(state.Players[idx].Kills, Is.EqualTo(3));
            Assert.That(state.Players[idx].X, Is.EqualTo(3000));
            Assert.That(state.Players[idx].Y, Is.EqualTo(2500));
        }
    }
}

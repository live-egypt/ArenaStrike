using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class MultiAgentTests
    {
        [Test]
        public void BotRoles_CycleThroughAllThreeSpecializedAgents()
        {
            Assert.That(BotBrain.GetRole(1), Is.EqualTo(BotRole.Flanker));
            Assert.That(BotBrain.GetRole(2), Is.EqualTo(BotRole.Guardian));
            Assert.That(BotBrain.GetRole(3), Is.EqualTo(BotRole.Aggressor));
        }

        [Test]
        public void SixteenAgents_StressTest_500Ticks_ZeroBoundsOrInvariantViolations()
        {
            var state = new GameState();
            Simulation.Reset(state);
            int[] ids = new int[GameConfig.MaxPlayers];
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out ids[i]), Is.True);
            }

            var cmds = new InputCommand[GameConfig.MaxPlayers];
            for (int tick = 0; tick < 500; tick++)
            {
                for (int i = 0; i < GameConfig.MaxPlayers; i++)
                {
                    cmds[i] = BotBrain.Decide(state, ids[i]);
                }
                Simulation.Step(state, cmds, ids, GameConfig.MaxPlayers);

                Assert.That(state.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers));
                Assert.That(state.ProjectileCount, Is.InRange(0, GameConfig.MaxProjectiles));
                Assert.That(state.EventCount, Is.InRange(0, GameConfig.MaxEventsPerTick));

                for (int i = 0; i < state.PlayerCount; i++)
                {
                    PlayerState p = state.Players[i];
                    Assert.That(p.X, Is.InRange(0, GameConfig.ArenaWidthCm));
                    Assert.That(p.Y, Is.InRange(0, GameConfig.ArenaHeightCm));
                    Assert.That(GameConfig.PointHitsObstacle(p.X, p.Y, GameConfig.PlayerRadiusCm), Is.False,
                        "Players must never overlap cover obstacles even at body radius");
                }
            }
        }
    }
}

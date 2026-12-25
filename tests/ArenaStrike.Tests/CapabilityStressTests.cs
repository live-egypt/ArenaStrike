using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class CapabilityStressTests
    {
        [Test]
        public void FullArena_16Agents_AllStancesAndWeapons_1000Ticks_DeterministicAndSafe()
        {
            string RunSimulation()
            {
                var state = new GameState();
                Simulation.Reset(state);
                int[] ids = new int[GameConfig.MaxPlayers];
                for (int i = 0; i < GameConfig.MaxPlayers; i++)
                {
                    Assert.That(Simulation.TryAddPlayer(state, out ids[i]), Is.True);
                }

                var cmds = new InputCommand[GameConfig.MaxPlayers];
                for (int tick = 0; tick < 1000; tick++)
                {
                    for (int i = 0; i < GameConfig.MaxPlayers; i++)
                    {
                        if (i == 0)
                        {
                            // Simulate human cycling through Stand/Crouch/Prone/Sprint/Lean/Burst/Reload
                            int stance = tick % 3;
                            int lean = (tick % 3) - 1;
                            bool sprint = (tick % 10) == 0 && stance == 0;
                            bool reload = (tick % 40) == 0;
                            int weapon = (tick / 50) % 2;
                            cmds[i] = new InputCommand((uint)(tick + 1), (tick % 3) - 1, ((tick / 2) % 3) - 1, true, stance, lean, sprint, reload, weapon);
                        }
                        else
                        {
                            cmds[i] = BotBrain.Decide(state, ids[i]);
                        }
                    }

                    Simulation.Step(state, cmds, ids, GameConfig.MaxPlayers);

                    Assert.That(state.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers));
                    Assert.That(state.ProjectileCount, Is.InRange(0, GameConfig.MaxProjectiles));
                    Assert.That(state.EventCount, Is.InRange(0, GameConfig.MaxEventsPerTick));
                    for (int i = 0; i < state.PlayerCount; i++)
                    {
                        Assert.That(state.Players[i].X, Is.InRange(0, GameConfig.ArenaWidthCm));
                        Assert.That(state.Players[i].Y, Is.InRange(0, GameConfig.ArenaHeightCm));
                        Assert.That(GameConfig.PointHitsObstacle(state.Players[i].X, state.Players[i].Y, 0), Is.False);
                    }
                }
                return Wire.EncodeSnapshot(state);
            }

            string firstRun = RunSimulation();
            string secondRun = RunSimulation();
            Assert.That(firstRun, Is.EqualTo(secondRun));
        }
    }
}

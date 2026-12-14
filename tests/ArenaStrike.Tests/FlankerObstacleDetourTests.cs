using System.Collections.Generic;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Flanker obstacle-detour regression tests: a wall (cover bunker) sits
    /// between the Flanker and its target, and the bot must walk a clean
    /// path around it using integer-only decisions.
    /// </summary>
    [TestFixture]
    public class FlankerObstacleDetourTests
    {
        private const int StartX = 1040;
        private const int StartY = 1000;
        private const int EnemyX = 2200;
        private const int EnemyY = 1000;
        private const int WallFarSideX = 1450; // obstacle 0 spans [1100..1400]
        private const int TickBudget = 120;

        private static GameState BuildWallScenario(out int flankerId, out int enemyId)
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int firstId);
            Simulation.TryAddPlayer(state, out int secondId);

            // Ids are sequential: id % 3 == 1 is the Flanker.
            flankerId = BotBrain.GetRole(firstId) == BotRole.Flanker ? firstId : secondId;
            enemyId = flankerId == firstId ? secondId : firstId;

            int bIdx = state.FindPlayer(flankerId);
            int eIdx = state.FindPlayer(enemyId);
            state.Players[bIdx].X = StartX;
            state.Players[bIdx].Y = StartY;
            state.Players[eIdx].X = EnemyX;
            state.Players[eIdx].Y = EnemyY;
            // Face the enemy away so the Flanker's lateral aim offset keeps it
            // on the enemy side of the wall instead of pulling it back into it.
            state.Players[eIdx].FacingX = 0;
            state.Players[eIdx].FacingY = -1;
            return state;
        }

        private static List<int> RunScenario(GameState state, int flankerId, int enemyId, out bool crossed, out int crossTick)
        {
            var ids = new[] { flankerId, enemyId };
            var cmds = new InputCommand[2];
            var xs = new List<int>();

            crossed = false;
            crossTick = -1;
            for (int t = 0; t < TickBudget; t++)
            {
                cmds[0] = BotBrain.Decide(state, flankerId);
                cmds[1] = new InputCommand(state.Tick + 1, 0, 0, false);
                Simulation.Step(state, cmds, ids, 2);

                int idx = state.FindPlayer(flankerId);
                int x = state.Players[idx].X;
                int y = state.Players[idx].Y;
                xs.Add(x);

                Assert.That(
                    GameConfig.PointHitsObstacle(x, y, GameConfig.PlayerRadiusCm),
                    Is.False,
                    $"Flanker ended tick {t} inside an obstacle at ({x}, {y}).");

                if (!crossed && x >= WallFarSideX)
                {
                    crossed = true;
                    crossTick = t;
                }
            }
            return xs;
        }

        [Test]
        public void Flanker_WallBetweenBotAndTarget_CrossesWallWithoutRetreat()
        {
            GameState state = BuildWallScenario(out int flankerId, out int enemyId);
            List<int> xs = RunScenario(state, flankerId, enemyId, out bool crossed, out int crossTick);

            Assert.That(crossed, Is.True, "Flanker never reached the far side of the wall.");
            Assert.That(crossTick, Is.LessThanOrEqualTo(TickBudget), "Flanker took too long to get around the wall.");

            for (int t = 0; t < xs.Count; t++)
            {
                Assert.That(xs[t], Is.GreaterThanOrEqualTo(StartX),
                    $"Flanker retreated backwards at tick {t} (x={xs[t]}) instead of detouring around the wall.");
            }
        }

        [Test]
        public void Flanker_WallDetour_IsDeterministic()
        {
            GameState a = BuildWallScenario(out int flankerA, out int enemyA);
            List<int> pathA = RunScenario(a, flankerA, enemyA, out _, out _);

            GameState b = BuildWallScenario(out int flankerB, out int enemyB);
            List<int> pathB = RunScenario(b, flankerB, enemyB, out _, out _);

            Assert.That(pathB, Is.EqualTo(pathA), "Flanker detour path must be bit-identical across runs.");
        }
    }
}

using System;
using System.Collections.Generic;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Exhaustive Flanker detour coverage: every cover bunker approached from
    /// every side, diagonal corner approaches, and role-regression checks for
    /// Aggressor/Guardian walking the same wall scenario.
    /// </summary>
    [TestFixture]
    public class FlankerDetourMatrixTests
    {
        private const int TickBudget = 240;
        private const int HorizontalOffset = 600;
        private const int VerticalOffset = 500;

        private static (int ox0, int oy0, int ox1, int oy1) Bounds(int obstacleIdx)
        {
            return (GameConfig.Obstacles[obstacleIdx, 0], GameConfig.Obstacles[obstacleIdx, 1],
                    GameConfig.Obstacles[obstacleIdx, 2], GameConfig.Obstacles[obstacleIdx, 3]);
        }

        private static GameState BuildScenario(
            int obstacleIdx, string side, out int botId, out List<int> enemyIds,
            out int startX, out int startY, out int targetX, out int targetY)
        {
            (int ox0, int oy0, int ox1, int oy1) = Bounds(obstacleIdx);
            int cx = (ox0 + ox1) / 2;
            int cy = (oy0 + oy1) / 2;

            switch (side)
            {
                case "Left":
                    startX = ox0 - HorizontalOffset;
                    startY = cy;
                    targetX = ox1 + HorizontalOffset;
                    targetY = cy;
                    break;
                case "Right":
                    startX = ox1 + HorizontalOffset;
                    startY = cy;
                    targetX = ox0 - HorizontalOffset;
                    targetY = cy;
                    break;
                case "Top":
                    startX = cx;
                    startY = oy0 - VerticalOffset;
                    targetX = cx;
                    targetY = oy1 + VerticalOffset;
                    break;
                default:
                    startX = cx;
                    startY = oy1 + VerticalOffset;
                    targetX = cx;
                    targetY = oy0 - VerticalOffset;
                    break;
            }

            var state = new GameState();
            Simulation.Reset(state);
            // NextPlayerId starts at 1, so the first player is the Flanker.
            Simulation.TryAddPlayer(state, out botId);
            Simulation.TryAddPlayer(state, out int enemyId);
            enemyIds = new List<int> { enemyId };
            Assert.That(BotBrain.GetRole(botId), Is.EqualTo(BotRole.Flanker),
                "Test setup bug: bot id is not the Flanker role.");

            int bIdx = state.FindPlayer(botId);
            state.Players[bIdx].X = startX;
            state.Players[bIdx].Y = startY;

            int eIdx = state.FindPlayer(enemyId);
            state.Players[eIdx].X = targetX;
            state.Players[eIdx].Y = targetY;
            state.Players[eIdx].FacingX = 0;
            state.Players[eIdx].FacingY = -1;
            return state;
        }

        private static List<string> RunScenario(
            GameState state, int botId, List<int> enemyIds,
            Func<int, int, bool> crossedPredicate, out bool crossed, out int crossTick)
        {
            var ids = new List<int> { botId };
            ids.AddRange(enemyIds);
            var cmds = new InputCommand[ids.Count];
            var trace = new List<string>();

            crossed = false;
            crossTick = -1;
            for (int t = 0; t < TickBudget; t++)
            {
                cmds[0] = BotBrain.Decide(state, botId);
                for (int i = 1; i < ids.Count; i++)
                {
                    cmds[i] = new InputCommand(state.Tick + 1, 0, 0, false);
                }
                Simulation.Step(state, cmds, ids.ToArray(), ids.Count);

                int idx = state.FindPlayer(botId);
                int x = state.Players[idx].X;
                int y = state.Players[idx].Y;
                trace.Add(x + "," + y);

                Assert.That(x, Is.InRange(0, GameConfig.ArenaWidthCm),
                    $"Bot left the arena at tick {t} (x={x}).");
                Assert.That(y, Is.InRange(0, GameConfig.ArenaHeightCm),
                    $"Bot left the arena at tick {t} (y={y}).");
                Assert.That(
                    GameConfig.PointHitsObstacle(x, y, GameConfig.PlayerRadiusCm),
                    Is.False,
                    $"Bot ended tick {t} inside an obstacle at ({x}, {y}).");

                if (!crossed && crossedPredicate(x, y))
                {
                    crossed = true;
                    crossTick = t;
                }
            }
            return trace;
        }

        private static Func<int, int, bool> CrossPredicate(string side, int obstacleIdx)
        {
            (int ox0, int oy0, int ox1, int oy1) = Bounds(obstacleIdx);
            switch (side)
            {
                case "Left": return (x, y) => x >= ox1 + 60;
                case "Right": return (x, y) => x <= ox0 - 60;
                case "Top": return (x, y) => y >= oy1 + 60;
                default: return (x, y) => y <= oy0 - 60;
            }
        }

        [TestCase(0, "Left")]
        [TestCase(0, "Right")]
        [TestCase(0, "Top")]
        [TestCase(0, "Bottom")]
        [TestCase(1, "Left")]
        [TestCase(1, "Right")]
        [TestCase(1, "Top")]
        [TestCase(1, "Bottom")]
        [TestCase(2, "Left")]
        [TestCase(2, "Right")]
        [TestCase(2, "Top")]
        [TestCase(2, "Bottom")]
        [TestCase(3, "Left")]
        [TestCase(3, "Right")]
        [TestCase(3, "Top")]
        [TestCase(3, "Bottom")]
        public void Flanker_DetoursAroundEveryBench_FromEverySide(int obstacleIdx, string side)
        {
            (int ox0, int oy0, int ox1, int oy1) = Bounds(obstacleIdx);
            GameState state = BuildScenario(obstacleIdx, side, out int botId, out List<int> enemyIds,
                out int startX, out int startY, out int targetX, out int targetY);

            Assert.That(GameConfig.PointHitsObstacle(startX, startY, GameConfig.PlayerRadiusCm),
                Is.False, "Test setup bug: start position overlaps a bunker.");
            Assert.That(GameConfig.PointHitsObstacle(targetX, targetY, GameConfig.PlayerRadiusCm),
                Is.False, "Test setup bug: target position overlaps a bunker.");

            RunScenario(state, botId, enemyIds, CrossPredicate(side, obstacleIdx),
                out bool crossed, out int crossTick);

            Assert.That(crossed, Is.True,
                $"Flanker never got around bunker {obstacleIdx} from {side} " +
                $"(start=({startX},{startY}) target=({targetX},{targetY}) final=({state.Players[state.FindPlayer(botId)].X},{state.Players[state.FindPlayer(botId)].Y})).");
            Assert.That(crossTick, Is.LessThanOrEqualTo(TickBudget));
        }

        [TestCase(1020, 1240, 1800, 700)]
        [TestCase(1480, 760, 800, 1300)]
        [TestCase(1000, 740, 1700, 1400)]
        public void Flanker_DiagonalCornerApproaches_ReachesTargetWithoutStalling(
            int startX, int startY, int targetX, int targetY)
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);
            var enemyIds = new List<int> { enemyId };
            Assert.That(BotBrain.GetRole(botId), Is.EqualTo(BotRole.Flanker),
                "Test setup bug: bot id is not the Flanker role.");

            int bIdx = state.FindPlayer(botId);
            state.Players[bIdx].X = startX;
            state.Players[bIdx].Y = startY;
            int eIdx = state.FindPlayer(enemyId);
            state.Players[eIdx].X = targetX;
            state.Players[eIdx].Y = targetY;
            state.Players[eIdx].FacingX = 0;
            state.Players[eIdx].FacingY = -1;

            Assert.That(GameConfig.PointHitsObstacle(startX, startY, GameConfig.PlayerRadiusCm),
                Is.False, "Test setup bug: start position overlaps a bunker.");

            bool reached = false;
            RunScenario(state, botId, enemyIds, (x, y) =>
            {
                int manhattan = Math.Abs(x - targetX) + Math.Abs(y - targetY);
                return manhattan <= 800;
            }, out reached, out _);

            Assert.That(reached, Is.True,
                $"Flanker stalled near a corner; never got within 800cm of target " +
                $"(final=({state.Players[state.FindPlayer(botId)].X},{state.Players[state.FindPlayer(botId)].Y})).");
        }

        [Test]
        public void Flanker_DetourPath_IsDeterministic_AcrossFullScenario()
        {
            GameState a = BuildScenario(0, "Left", out int botA, out List<int> enemiesA, out _, out _, out _, out _);
            List<string> traceA = RunScenario(a, botA, enemiesA, CrossPredicate("Left", 0), out _, out _);

            GameState b = BuildScenario(0, "Left", out int botB, out List<int> enemiesB, out _, out _, out _, out _);
            List<string> traceB = RunScenario(b, botB, enemiesB, CrossPredicate("Left", 0), out _, out _);

            Assert.That(traceB, Is.EqualTo(traceA), "Detour path must be bit-identical across runs.");
        }

        [TestCase(BotRole.Aggressor)]
        [TestCase(BotRole.Guardian)]
        public void OtherRoles_SameWallScenario_NeverEnterObstaclesOrLeaveBounds(BotRole role)
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int id0);
            Simulation.TryAddPlayer(state, out int id1);
            Simulation.TryAddPlayer(state, out int id2);

            int botId = -1;
            var enemyIds = new List<int>();
            int[] ids = { id0, id1, id2 };
            for (int i = 0; i < ids.Length; i++)
            {
                if (BotBrain.GetRole(ids[i]) == role && botId < 0) botId = ids[i];
                else enemyIds.Add(ids[i]);
            }

            int bIdx = state.FindPlayer(botId);
            state.Players[bIdx].X = 500;
            state.Players[bIdx].Y = 1000;
            int eIdx = state.FindPlayer(enemyIds[0]);
            state.Players[eIdx].X = 2000;
            state.Players[eIdx].Y = 1000;
            state.Players[eIdx].FacingX = 0;
            state.Players[eIdx].FacingY = -1;
            int otherIdx = state.FindPlayer(enemyIds[1]);
            state.Players[otherIdx].X = 3800;
            state.Players[otherIdx].Y = 2800;
            state.Players[otherIdx].FacingX = 0;
            state.Players[otherIdx].FacingY = -1;

            var allIds = new List<int> { botId };
            allIds.AddRange(enemyIds);
            var cmds = new InputCommand[allIds.Count];

            for (int t = 0; t < 300; t++)
            {
                cmds[0] = BotBrain.Decide(state, botId);
                for (int i = 1; i < allIds.Count; i++)
                {
                    cmds[i] = new InputCommand(state.Tick + 1, 0, 0, false);
                }
                Simulation.Step(state, cmds, allIds.ToArray(), allIds.Count);

                int idx = state.FindPlayer(botId);
                int x = state.Players[idx].X;
                int y = state.Players[idx].Y;
                Assert.That(x, Is.InRange(0, GameConfig.ArenaWidthCm), $"{role} left arena bounds at tick {t}.");
                Assert.That(y, Is.InRange(0, GameConfig.ArenaHeightCm), $"{role} left arena bounds at tick {t}.");
                Assert.That(GameConfig.PointHitsObstacle(x, y, GameConfig.PlayerRadiusCm), Is.False,
                    $"{role} ended tick {t} inside an obstacle at ({x}, {y}).");
            }
        }
    }
}

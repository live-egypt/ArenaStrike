using System;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class SpawnBoundaryTests
    {
        [Test]
        public void ClampedToArena_UpperBoundsAreExclusive()
        {
            Vec2 corner = new Vec2(GameConfig.ArenaWidthCm, GameConfig.ArenaHeightCm).ClampedToArena();
            Assert.That(corner.X, Is.EqualTo(GameConfig.ArenaWidthCm - 1));
            Assert.That(corner.Y, Is.EqualTo(GameConfig.ArenaHeightCm - 1));

            Vec2 beyond = new Vec2(GameConfig.ArenaWidthCm + 500, GameConfig.ArenaHeightCm + 500).ClampedToArena();
            Assert.That(beyond.X, Is.EqualTo(GameConfig.ArenaWidthCm - 1));
            Assert.That(beyond.Y, Is.EqualTo(GameConfig.ArenaHeightCm - 1));

            Vec2 negative = new Vec2(-10, -10).ClampedToArena();
            Assert.That(negative.X, Is.EqualTo(0));
            Assert.That(negative.Y, Is.EqualTo(0));

            Vec2 inside = new Vec2(100, 100).ClampedToArena();
            Assert.That(inside.X, Is.EqualTo(100));
            Assert.That(inside.Y, Is.EqualTo(100));
        }

        [Test]
        public void TryAddPlayer_AllCandidatesObstructed_FallsBackToUnobstructedPoint()
        {
            const int playerId = 1;
            const int pad = GameConfig.PlayerRadiusCm;

            int[,] backup = (int[,])GameConfig.Obstacles.Clone();
            try
            {
                GameConfig.Obstacles[0, 0] = 0;
                GameConfig.Obstacles[0, 1] = 0;
                GameConfig.Obstacles[0, 2] = 1050 - pad;
                GameConfig.Obstacles[0, 3] = GameConfig.ArenaHeightCm - 1;

                GameConfig.Obstacles[1, 0] = GameConfig.ArenaWidthCm - 1050 + pad;
                GameConfig.Obstacles[1, 1] = 0;
                GameConfig.Obstacles[1, 2] = GameConfig.ArenaWidthCm - 1;
                GameConfig.Obstacles[1, 3] = GameConfig.ArenaHeightCm - 1;

                GameConfig.Obstacles[2, 0] = 0;
                GameConfig.Obstacles[2, 1] = 0;
                GameConfig.Obstacles[2, 2] = GameConfig.ArenaWidthCm - 1;
                GameConfig.Obstacles[2, 3] = 1050 - pad;

                GameConfig.Obstacles[3, 0] = 0;
                GameConfig.Obstacles[3, 1] = GameConfig.ArenaHeightCm - 1050 + pad + 1;
                GameConfig.Obstacles[3, 2] = GameConfig.ArenaWidthCm - 1;
                GameConfig.Obstacles[3, 3] = GameConfig.ArenaHeightCm - 1;

                int foundTick = -1;
                for (uint tick = 1; tick < 20000; tick++)
                {
                    bool allBlocked = true;
                    for (int attempt = 0; attempt < 8; attempt++)
                    {
                        Vec2 candidate = Simulation.SpawnPosition(playerId, tick, attempt);
                        bool inFreeBox = candidate.X >= 1050 && candidate.X <= GameConfig.ArenaWidthCm - 1050
                            && candidate.Y >= 1050 && candidate.Y <= GameConfig.ArenaHeightCm - 1050;
                        if (inFreeBox)
                        {
                            allBlocked = false;
                            break;
                        }
                    }
                    if (allBlocked)
                    {
                        foundTick = (int)tick;
                        break;
                    }
                }
                Assert.That(foundTick, Is.GreaterThan(0), "no deterministic tick blocks all 8 candidates");

                var state = new GameState();
                Simulation.Reset(state);
                state.Tick = (uint)foundTick;
                Assert.That(Simulation.TryAddPlayer(state, out int id), Is.True);
                Assert.That(id, Is.EqualTo(playerId));

                int idx = state.FindPlayer(playerId);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0));
                Vec2 spawn = state.Players[idx].Position();
                Assert.That(
                    GameConfig.PointHitsObstacle(spawn.X, spawn.Y, GameConfig.PlayerRadiusCm),
                    Is.False,
                    $"fallback spawn ({spawn.X},{spawn.Y}) is inside an obstacle");

                Vec2 expected = Simulation.FirstUnobstructedArenaPoint();
                Assert.That(spawn.X, Is.EqualTo(expected.X));
                Assert.That(spawn.Y, Is.EqualTo(expected.Y));
            }
            finally
            {
                Array.Copy(backup, GameConfig.Obstacles, backup.Length);
            }
        }

        [Test]
        public void TryAddPlayer_NormalObstacles_SpawnNeverInsideObstacle()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out int id), Is.True);
                int idx = state.FindPlayer(id);
                Vec2 spawn = state.Players[idx].Position();
                Assert.That(
                    GameConfig.PointHitsObstacle(spawn.X, spawn.Y, GameConfig.PlayerRadiusCm),
                    Is.False,
                    $"player {id} spawned at ({spawn.X},{spawn.Y}) inside an obstacle");
            }
        }
    }
}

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

                Assert.That(Simulation.TryFindFirstUnobstructedArenaPoint(out Vec2 expected), Is.True);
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

        private static void SetFullyBlockedArena()
        {
            int midX = GameConfig.ArenaWidthCm / 2;
            int midY = GameConfig.ArenaHeightCm / 2;
            int maxX = GameConfig.ArenaWidthCm - 1;
            int maxY = GameConfig.ArenaHeightCm - 1;

            GameConfig.Obstacles[0, 0] = 0;
            GameConfig.Obstacles[0, 1] = 0;
            GameConfig.Obstacles[0, 2] = midX;
            GameConfig.Obstacles[0, 3] = midY;

            GameConfig.Obstacles[1, 0] = midX;
            GameConfig.Obstacles[1, 1] = 0;
            GameConfig.Obstacles[1, 2] = maxX;
            GameConfig.Obstacles[1, 3] = midY;

            GameConfig.Obstacles[2, 0] = 0;
            GameConfig.Obstacles[2, 1] = midY;
            GameConfig.Obstacles[2, 2] = midX;
            GameConfig.Obstacles[2, 3] = maxY;

            GameConfig.Obstacles[3, 0] = midX;
            GameConfig.Obstacles[3, 1] = midY;
            GameConfig.Obstacles[3, 2] = maxX;
            GameConfig.Obstacles[3, 3] = maxY;
        }

        [Test]
        public void TryAddPlayer_WhenArenaHasNoSafeSpawn_FailsWithoutMutatingState()
        {
            int[,] backup = (int[,])GameConfig.Obstacles.Clone();
            try
            {
                SetFullyBlockedArena();
                Assert.That(Simulation.TryFindFirstUnobstructedArenaPoint(out _), Is.False);

                var state = new GameState();
                Simulation.Reset(state);
                Assert.That(Simulation.TryAddPlayer(state, out int playerId), Is.False);
                Assert.That(playerId, Is.EqualTo(0));
                Assert.That(state.PlayerCount, Is.EqualTo(0));
                Assert.That(state.NextPlayerId, Is.EqualTo(1));
            }
            finally
            {
                Array.Copy(backup, GameConfig.Obstacles, backup.Length);
            }
        }

        [Test]
        public void Respawn_WhenArenaHasNoSafeSpawn_RemainsDeadAndRetries()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);
            Assert.That(Simulation.TryAddPlayer(state, out int secondId), Is.True);
            int secondIndex = state.FindPlayer(secondId);
            PlayerState dead = state.Players[secondIndex];
            dead.Alive = false;
            dead.Health = 0;
            dead.RespawnTick = 1;
            state.Players[secondIndex] = dead;
            Vec2 originalPosition = dead.Position();

            int[,] backup = (int[,])GameConfig.Obstacles.Clone();
            try
            {
                SetFullyBlockedArena();
                Simulation.Step(state, new InputCommand[0], new int[0], 0);

                secondIndex = state.FindPlayer(secondId);
                Assert.That(state.Players[secondIndex].Alive, Is.False);
                Assert.That(state.Players[secondIndex].Health, Is.EqualTo(0));
                Assert.That(state.Players[secondIndex].Position().X, Is.EqualTo(originalPosition.X));
                Assert.That(state.Players[secondIndex].Position().Y, Is.EqualTo(originalPosition.Y));
                Assert.That(state.EventCount, Is.EqualTo(0));
            }
            finally
            {
                Array.Copy(backup, GameConfig.Obstacles, backup.Length);
            }
        }

        [Test]
        public void MatchReset_WhenArenaHasNoSafeSpawn_DoesNotTeleportPlayers()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Assert.That(Simulation.TryAddPlayer(state, out int firstId), Is.True);
            Assert.That(Simulation.TryAddPlayer(state, out int secondId), Is.True);
            int firstIndex = state.FindPlayer(firstId);
            int secondIndex = state.FindPlayer(secondId);
            PlayerState first = state.Players[firstIndex];
            first.Kills = GameConfig.MatchScoreLimit;
            state.Players[firstIndex] = first;
            Vec2 firstPosition = first.Position();
            Vec2 secondPosition = state.Players[secondIndex].Position();

            int[,] backup = (int[,])GameConfig.Obstacles.Clone();
            try
            {
                SetFullyBlockedArena();
                Simulation.Step(state, new InputCommand[0], new int[0], 0);

                firstIndex = state.FindPlayer(firstId);
                secondIndex = state.FindPlayer(secondId);
                Assert.That(state.Players[firstIndex].Position().X, Is.EqualTo(firstPosition.X));
                Assert.That(state.Players[firstIndex].Position().Y, Is.EqualTo(firstPosition.Y));
                Assert.That(state.Players[firstIndex].Kills, Is.EqualTo(GameConfig.MatchScoreLimit));
                Assert.That(state.Players[secondIndex].Position().X, Is.EqualTo(secondPosition.X));
                Assert.That(state.Players[secondIndex].Position().Y, Is.EqualTo(secondPosition.Y));
            }
            finally
            {
                Array.Copy(backup, GameConfig.Obstacles, backup.Length);
            }
        }

        private static uint FindTickWithEightUnobstructedCandidates(int playerId)
        {
            for (uint tick = 1; tick < 20000; tick++)
            {
                bool allUnobstructed = true;
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    Vec2 candidate = Simulation.SpawnPosition(playerId, tick, attempt);
                    if (GameConfig.PointHitsObstacle(candidate.X, candidate.Y, GameConfig.PlayerRadiusCm))
                    {
                        allUnobstructed = false;
                        break;
                    }
                }
                if (allUnobstructed) return tick;
            }
            Assert.Fail("no deterministic tick found with eight unobstructed spawn candidates");
            return 0;
        }

        private static PlayerState PlayerAt(int id, Vec2 position, bool alive)
        {
            return new PlayerState
            {
                Id = id,
                X = position.X,
                Y = position.Y,
                Health = alive ? GameConfig.PlayerMaxHealth : 0,
                Alive = alive,
                RespawnTick = 1,
                FacingX = 1,
                Stance = GameConfig.StanceStand,
                Stamina = GameConfig.MaxStamina,
                Ammo = GameConfig.MagazineSize,
                Weapon = GameConfig.WeaponRifle,
            };
        }

        private static void PlaceEightPlayersOnHashedCandidates(GameState state, int playerId, uint candidateTick, uint stateTick)
        {
            state.PlayerCount = 8;
            state.NextPlayerId = playerId;
            state.Tick = stateTick;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vec2 candidate = Simulation.SpawnPosition(playerId, candidateTick, attempt);
                Assert.That(GameConfig.PointHitsObstacle(candidate.X, candidate.Y, GameConfig.PlayerRadiusCm), Is.False);
                state.Players[attempt] = PlayerAt(attempt + 1, candidate, true);
            }
        }

        [Test]
        public void TryAddPlayer_WhenAllHashedCandidatesAreCrowded_UsesSeparatedFallback()
        {
            var state = new GameState();
            Simulation.Reset(state);
            const int joiningPlayerId = 9;
            uint tick = FindTickWithEightUnobstructedCandidates(joiningPlayerId);
            PlaceEightPlayersOnHashedCandidates(state, joiningPlayerId, tick, tick);

            Assert.That(Simulation.TryAddPlayer(state, out int actualId), Is.True);
            Assert.That(actualId, Is.EqualTo(joiningPlayerId));
            Vec2 spawn = state.Players[state.FindPlayer(actualId)].Position();
            Assert.That(GameConfig.PointHitsObstacle(spawn.X, spawn.Y, GameConfig.PlayerRadiusCm), Is.False);
            for (int i = 0; i < state.PlayerCount - 1; i++)
                Assert.That(Vec2.DistanceSquared(spawn, state.Players[i].Position()), Is.GreaterThanOrEqualTo((long)300 * 300));
        }

        [Test]
        public void MatchReset_WhenArenaHasRoom_RepositionsEveryPlayerWithRequiredSeparation()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);

            PlayerState winner = state.Players[0];
            winner.Kills = GameConfig.MatchScoreLimit;
            state.Players[0] = winner;

            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            Assert.That(state.ProjectileCount, Is.EqualTo(0));
            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState player = state.Players[i];
                Assert.That(player.Alive, Is.True, $"player {player.Id} was not reset alive");
                Assert.That(player.Kills, Is.EqualTo(0));
                Assert.That(GameConfig.PointHitsObstacle(player.X, player.Y, GameConfig.PlayerRadiusCm), Is.False);
                for (int j = i + 1; j < state.PlayerCount; j++)
                {
                    Assert.That(
                        Vec2.DistanceSquared(player.Position(), state.Players[j].Position()),
                        Is.GreaterThanOrEqualTo((long)300 * 300),
                        $"players {player.Id} and {state.Players[j].Id} reset too close");
                }
            }
        }

        [Test]
        public void Respawn_WhenAllHashedCandidatesAreCrowded_UsesSeparatedFallback()
        {
            var state = new GameState();
            Simulation.Reset(state);
            const int respawningPlayerId = 9;
            uint spawnTick = FindTickWithEightUnobstructedCandidates(respawningPlayerId);
            PlaceEightPlayersOnHashedCandidates(state, respawningPlayerId, spawnTick, spawnTick - 1);
            state.PlayerCount = 9;
            state.NextPlayerId = 10;
            state.Players[8] = PlayerAt(respawningPlayerId, new Vec2(100, 100), false);
            state.Players[8].RespawnTick = spawnTick;

            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            int respawnedIndex = state.FindPlayer(respawningPlayerId);
            Assert.That(respawnedIndex, Is.EqualTo(8));
            PlayerState respawned = state.Players[respawnedIndex];
            Assert.That(respawned.Alive, Is.True);
            Assert.That(GameConfig.PointHitsObstacle(respawned.X, respawned.Y, GameConfig.PlayerRadiusCm), Is.False);
            Assert.That(state.EventCount, Is.EqualTo(1));
            for (int i = 0; i < state.PlayerCount; i++)
            {
                if (i == respawnedIndex || !state.Players[i].Alive) continue;
                Assert.That(Vec2.DistanceSquared(respawned.Position(), state.Players[i].Position()), Is.GreaterThanOrEqualTo((long)300 * 300));
            }
        }
    }
}

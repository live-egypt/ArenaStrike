using System;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class AimAndRoundTimerTests
    {
        private static GameState NewTwoPlayersInClearLane(out int shooter, out int target)
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out shooter);
            Simulation.TryAddPlayer(state, out target);
            int si = state.FindPlayer(shooter);
            int ti = state.FindPlayer(target);
            state.Players[si].X = 400;
            state.Players[si].Y = 1500;
            state.Players[si].FacingX = 0;
            state.Players[si].FacingY = 1;
            state.Players[ti].X = 800;
            state.Players[ti].Y = 1500;
            return state;
        }

        [Test]
        public void StationaryFire_WithAim_ShootsTowardAimLane()
        {
            GameState state = NewTwoPlayersInClearLane(out int shooter, out int target);
            int ti = state.FindPlayer(target);
            var fire = new InputCommand[] { new InputCommand(1, 0, 0, true, 0, 0, false, false, 0, 1, 0) };
            var ids = new[] { shooter };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Projectiles[0].VelX, Is.EqualTo(GameConfig.ProjectileSpeedCmPerTick));
            Assert.That(state.Projectiles[0].VelY, Is.EqualTo(0));
            var none = new InputCommand[0];
            var noIds = new int[0];
            for (int t = 0; t < 30 && state.Players[ti].Health == GameConfig.PlayerMaxHealth; t++)
            {
                Simulation.Step(state, none, noIds, 0);
            }
            Assert.That(state.Players[ti].Health, Is.LessThan(GameConfig.PlayerMaxHealth));
        }

        [Test]
        public void StationaryFire_WithoutAim_KeepsLegacyFacingFromLastMovement()
        {
            GameState state = NewTwoPlayersInClearLane(out int shooter, out int target);
            int ti = state.FindPlayer(target);
            var fire = new InputCommand[] { new InputCommand(1, 0, 0, true) };
            var ids = new[] { shooter };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Projectiles[0].VelX, Is.EqualTo(0));
            Assert.That(state.Projectiles[0].VelY, Is.EqualTo(GameConfig.ProjectileSpeedCmPerTick));
            var none = new InputCommand[0];
            var noIds = new int[0];
            for (int t = 0; t < 30; t++)
            {
                Simulation.Step(state, none, noIds, 0);
            }
            Assert.That(state.Players[ti].Health, Is.EqualTo(GameConfig.PlayerMaxHealth));
        }

        [Test]
        public void Aim_OverridesMovementFacing_AndAppliesWhileMoving()
        {
            GameState state = NewTwoPlayersInClearLane(out int shooter, out _);
            int si = state.FindPlayer(shooter);
            var move = new InputCommand[] { new InputCommand(1, 1, 0, false, 0, 0, false, false, 0, 0, 1) };
            var ids = new[] { shooter };
            Simulation.Step(state, move, ids, 1);
            Assert.That(state.Players[si].FacingX, Is.EqualTo(0));
            Assert.That(state.Players[si].FacingY, Is.EqualTo(1));
        }

        [Test]
        public void ClampInput_ClampsAimToUnitLane()
        {
            var clamped = Validation.ClampInput(new InputCommand(5, 2, -9, true, 1, 4, true, false, 7, 3, -8));
            Assert.That(clamped.AimX, Is.EqualTo(1));
            Assert.That(clamped.AimY, Is.EqualTo(-1));
            Assert.That(clamped.MoveX, Is.EqualTo(1));
            Assert.That(clamped.MoveY, Is.EqualTo(-1));
        }

        [Test]
        public void Wire_InputRoundtrip_PreservesAim()
        {
            var input = new InputCommand(77, 1, -1, true, 2, -1, true, true, 1, 0, -1);
            string encoded = Wire.EncodeInput(input);
            Assert.That(Wire.TryDecodeInput(encoded, out InputCommand decoded), Is.True);
            Assert.That(decoded.AimX, Is.EqualTo(0));
            Assert.That(decoded.AimY, Is.EqualTo(-1));
        }

        [Test]
        public void Wire_InputWithoutAimFields_DecodesToZeroAim()
        {
            string legacy = "{\"v\":1,\"type\":\"input\",\"t\":9,\"x\":1,\"y\":0,\"f\":1}";
            Assert.That(Wire.TryDecodeInput(legacy, out InputCommand decoded), Is.True);
            Assert.That(decoded.AimX, Is.EqualTo(0));
            Assert.That(decoded.AimY, Is.EqualTo(0));
        }

        [Test]
        public void Wire_InputRejectsOutOfRangeAim()
        {
            string bad = "{\"v\":1,\"type\":\"input\",\"t\":9,\"x\":1,\"y\":0,\"f\":1,\"ax\":5,\"ay\":0}";
            Assert.That(Wire.TryDecodeInput(bad, out _), Is.False);
        }

        [Test]
        public void RoundTimer_ResetsRoundAtMatchDuration_AndKeepsTickMonotonic()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int p1);
            Simulation.TryAddPlayer(state, out int p2);
            int i1 = state.FindPlayer(p1);
            int i2 = state.FindPlayer(p2);
            state.Players[i1].Kills = 4;
            state.Players[i2].Deaths = 4;
            state.Players[i2].Health = 1;
            state.Players[i2].Alive = false;
            state.Players[i2].RespawnTick = uint.MaxValue;

            var none = new InputCommand[0];
            var noIds = new int[0];
            for (uint t = 0; t < GameConfig.MatchDurationTicks; t++)
            {
                Simulation.Step(state, none, noIds, 0);
            }

            Assert.That(state.Tick, Is.EqualTo((uint)GameConfig.MatchDurationTicks));
            Assert.That(state.Players[i1].Kills, Is.EqualTo(0));
            Assert.That(state.Players[i2].Deaths, Is.EqualTo(0));
            Assert.That(state.Players[i2].Alive, Is.True);
            Assert.That(state.Players[i2].Health, Is.EqualTo(GameConfig.PlayerMaxHealth));
            Assert.That(state.ProjectileCount, Is.EqualTo(0));

            bool sawRoundResetEvent = false;
            for (int e = 0; e < state.EventCount; e++)
            {
                if (state.Events[e].Type == GameEvent.RoundReset) sawRoundResetEvent = true;
            }
            Assert.That(sawRoundResetEvent, Is.True);
        }

        [Test]
        public void RoundTimer_ResetsAgainAtEveryDurationMultiple()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int p1);
            int i1 = state.FindPlayer(p1);
            var none = new InputCommand[0];
            var noIds = new int[0];
            for (uint t = 0; t < (uint)GameConfig.MatchDurationTicks * 2; t++)
            {
                Simulation.Step(state, none, noIds, 0);
                if (t > 0 && (t + 1) % (uint)GameConfig.MatchDurationTicks == 0)
                {
                    Assert.That(state.Players[i1].Kills, Is.EqualTo(0));
                    Assert.That(state.Players[i1].Health, Is.EqualTo(GameConfig.PlayerMaxHealth));
                }
                if (t > 0 && (t + 1) % (uint)GameConfig.MatchDurationTicks == 10)
                {
                    state.Players[i1].Kills = 3;
                }
            }
            Assert.That(state.Tick, Is.EqualTo((uint)GameConfig.MatchDurationTicks * 2));
        }

        [Test]
        public void Simulation_AimExtremeValues_AreClampedToUnitLane()
        {
            GameState state = NewTwoPlayersInClearLane(out int shooter, out _);
            var fire = new InputCommand[] { new InputCommand(1, 0, 0, true, 0, 0, false, false, 0, int.MinValue, int.MaxValue) };
            var ids = new[] { shooter };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Projectiles[0].VelX, Is.EqualTo(-35));
            Assert.That(state.Projectiles[0].VelY, Is.EqualTo(35));
        }

        [Test]
        public void Wire_AdjacentKeyNames_DoNotPoisonAimDecode()
        {
            string tricky = "{\"v\":1,\"type\":\"input\",\"t\":9,\"x\":1,\"y\":0,\"f\":1,\"wax\":0,\"day\":0}";
            Assert.That(Wire.TryDecodeInput(tricky, out InputCommand decoded), Is.True);
            Assert.That(decoded.AimX, Is.EqualTo(0));
            Assert.That(decoded.AimY, Is.EqualTo(0));
            Assert.That(decoded.MoveX, Is.EqualTo(1));
        }

        [Test]
        public void Aim_WithLean_OffsetsMuzzlePerpendicularToAimLane()
        {
            GameState state = NewTwoPlayersInClearLane(out int shooter, out _);
            var fire = new InputCommand[] { new InputCommand(1, 0, 0, true, 0, 1, false, false, 0, 1, 0) };
            var ids = new[] { shooter };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Projectiles[0].X, Is.EqualTo(400 + 50 + GameConfig.ProjectileRadiusCm + 2 + GameConfig.ProjectileSpeedCmPerTick));
            Assert.That(state.Projectiles[0].Y, Is.EqualTo(1500 + GameConfig.LeanOffsetCm));
        }

        [Test]
        public void BotBrain_AimMatchesTargetDirection_WhenFiringStationary()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int bot);
            int bi = state.FindPlayer(bot);
            state.Players[bi].X = 400;
            state.Players[bi].Y = 1500;
            Simulation.TryAddPlayer(state, out int foe);
            int fi = state.FindPlayer(foe);
            state.Players[fi].X = 1500;
            state.Players[fi].Y = 1500;

            InputCommand cmd = BotBrain.Decide(state, bot);
            Assert.That(cmd.AimX, Is.EqualTo(1));
            Assert.That(cmd.AimY, Is.EqualTo(0));
        }
        [Test]
        public void RoundReset_SpawnsSixteenPlayersOutsideObstaclesAndAtLeastThreeMetersApart()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);
            }

            // Exercise the timer boundary exactly, independent of elapsed test time.
            state.Tick = (uint)GameConfig.MatchDurationTicks - 1;
            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            Assert.That(state.Tick, Is.EqualTo((uint)GameConfig.MatchDurationTicks));
            Assert.That(state.EventCount, Is.GreaterThan(0));
            Assert.That(state.Events[state.EventCount - 1].Type, Is.EqualTo(GameEvent.RoundReset));

            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState player = state.Players[i];
                Assert.That(player.Alive, Is.True);
                Assert.That(GameConfig.PointHitsObstacle(player.X, player.Y, GameConfig.PlayerRadiusCm), Is.False,
                    "Player " + player.Id + " spawned inside tactical cover.");

                for (int j = 0; j < i; j++)
                {
                    long distanceSq = Vec2.DistanceSquared(player.Position(), state.Players[j].Position());
                    Assert.That(distanceSq, Is.GreaterThanOrEqualTo(300L * 300L),
                        "Players " + state.Players[j].Id + " and " + player.Id + " spawned less than 300 cm apart.");
                }
            }
        }

        [Test]
        public void PlayerJoin_SixteenPlayersSpawnOutsideObstaclesAndThreeMetersApart()
        {
            var state = new GameState();
            Simulation.Reset(state);
            state.Tick = 1920;

            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);
            }

            AssertSpawnPositionsAreSafeAndSeparated(state);
        }

        [Test]
        public void SimultaneousRespawn_SixteenPlayersSpawnOutsideObstaclesAndThreeMetersApart()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);
                state.Players[i].Alive = false;
                state.Players[i].RespawnTick = 1920;
            }

            state.Tick = 1919;
            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            Assert.That(state.Tick, Is.EqualTo(1920u));
            AssertSpawnPositionsAreSafeAndSeparated(state);
        }

        private static void AssertSpawnPositionsAreSafeAndSeparated(GameState state)
        {
            Assert.That(state.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers));
            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState player = state.Players[i];
                Assert.That(player.Alive, Is.True);
                Assert.That(GameConfig.PointHitsObstacle(player.X, player.Y, GameConfig.PlayerRadiusCm), Is.False,
                    "Player " + player.Id + " spawned inside tactical cover.");

                for (int j = 0; j < i; j++)
                {
                    long distanceSq = Vec2.DistanceSquared(player.Position(), state.Players[j].Position());
                    Assert.That(distanceSq, Is.GreaterThanOrEqualTo(300L * 300L),
                        "Players " + state.Players[j].Id + " and " + player.Id + " spawned less than 300 cm apart.");
                }
            }
        }

        [TestCase(0, false)]
        [TestCase(1, false)]
        [TestCase(7, false)]
        [TestCase(17, false)]
        [TestCase(101, false)]
        [TestCase(0, true)]
        [TestCase(1, true)]
        [TestCase(7, true)]
        [TestCase(17, true)]
        [TestCase(101, true)]
        public void RoundReset_SpawnsSixteenPlayersSafelyAcrossSeedsAndTriggers(int seed, bool scoreTriggered)
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);

            state.Tick = scoreTriggered
                ? (uint)(seed * 137)
                : (uint)((seed + 1) * GameConfig.MatchDurationTicks - 1);

            if (scoreTriggered)
                state.Players[0].Kills = GameConfig.MatchScoreLimit;

            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            Assert.That(state.EventCount, Is.GreaterThan(0));
            Assert.That(state.Events[state.EventCount - 1].Type, Is.EqualTo(GameEvent.RoundReset),
                "A valid full-player reset must emit RoundReset.");
            AssertSpawnPositionsAreSafeAndSeparated(state);
        }

        [Test]
        public void RoundReset_RepeatedTimerAndScoreResetsRemainSeparated()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);

            var none = new InputCommand[0];
            var noIds = new int[0];
            uint[] seeds = { 1, 7, 19 };
            for (int i = 0; i < seeds.Length; i++)
            {
                state.Tick = seeds[i] * (uint)GameConfig.MatchDurationTicks - 1;
                Simulation.Step(state, none, noIds, 0);
                Assert.That(state.Events[state.EventCount - 1].Type, Is.EqualTo(GameEvent.RoundReset));
                AssertSpawnPositionsAreSafeAndSeparated(state);

                state.Players[i].Kills = GameConfig.MatchScoreLimit;
                Simulation.Step(state, none, noIds, 0);
                Assert.That(state.Events[state.EventCount - 1].Type, Is.EqualTo(GameEvent.RoundReset));
                AssertSpawnPositionsAreSafeAndSeparated(state);
            }
        }

        [Test]
        public void Simulation_Step_RoundReset_IsAllocationFree()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);
            InputCommand[] noInputs = Array.Empty<InputCommand>();
            int[] noIds = Array.Empty<int>();

            // Warm JIT and the exact timer-reset path before measuring.
            for (int i = 0; i < 3; i++)
            {
                state.Tick = (uint)GameConfig.MatchDurationTicks - 1;
                Simulation.Step(state, noInputs, noIds, 0);
            }

            state.Tick = (uint)GameConfig.MatchDurationTicks - 1;
            long before = GC.GetAllocatedBytesForCurrentThread();
            Simulation.Step(state, noInputs, noIds, 0);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0),
                "Simulation.Step must not allocate while committing a timer-triggered round reset.");
        }


        [Test]
        public void TimerRoundReset_WhenPlacementFails_RetriesAtNextDurationBoundary()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);

            state.Projectiles[0] = new ProjectileState
            {
                Id = 1,
                OwnerId = 0,
                X = 3900,
                Y = 100,
                VelX = 0,
                VelY = 0,
                LifeTicks = 100
            };
            state.ProjectileCount = 1;

            var originalObstacles = (int[,])GameConfig.Obstacles.Clone();
            var originalPositions = new Vec2[state.PlayerCount];
            for (int i = 0; i < state.PlayerCount; i++)
                originalPositions[i] = state.Players[i].Position();

            try
            {
                // Force every deterministic candidate and grid fallback to fail
                // on the first timer boundary.
                GameConfig.Obstacles[0, 0] = -1000;
                GameConfig.Obstacles[0, 1] = -1000;
                GameConfig.Obstacles[0, 2] = 3850;
                GameConfig.Obstacles[0, 3] = 2850;

                state.Tick = (uint)GameConfig.MatchDurationTicks - 1;
                Simulation.Step(state, Array.Empty<InputCommand>(), Array.Empty<int>(), 0);

                Assert.That(state.Tick, Is.EqualTo((uint)GameConfig.MatchDurationTicks),
                    "The simulation tick must advance even when reset placement fails.");
                Assert.That(state.EventCount, Is.EqualTo(0),
                    "A failed timer reset must not emit RoundReset.");
                Assert.That(state.ProjectileCount, Is.EqualTo(1),
                    "A failed timer reset must preserve projectiles.");
                Assert.That(state.Projectiles[0].Id, Is.EqualTo(1));
                for (int i = 0; i < state.PlayerCount; i++)
                    Assert.That(state.Players[i].Position(), Is.EqualTo(originalPositions[i]),
                        "A failed timer reset must not partially move players.");

                // Restore valid geometry and prove the documented retry policy:
                // the next attempt occurs at the next full duration boundary.
                Array.Copy(originalObstacles, GameConfig.Obstacles, originalObstacles.Length);
                state.Tick = (uint)(2 * GameConfig.MatchDurationTicks) - 1;
                Simulation.Step(state, Array.Empty<InputCommand>(), Array.Empty<int>(), 0);

                Assert.That(state.Tick, Is.EqualTo((uint)(2 * GameConfig.MatchDurationTicks)));
                Assert.That(state.EventCount, Is.EqualTo(1));
                Assert.That(state.Events[0].Type, Is.EqualTo(GameEvent.RoundReset));
                Assert.That(state.ProjectileCount, Is.EqualTo(0));
                AssertSpawnPositionsAreSafeAndSeparated(state);
            }
            finally
            {
                Array.Copy(originalObstacles, GameConfig.Obstacles, originalObstacles.Length);
            }
        }

        [Test]
        public void RoundReset_WhenNoValidPlacementExists_PreservesStateWithoutPartialCommit()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);

            var originalObstacles = (int[,])GameConfig.Obstacles.Clone();
            var originalPositions = new Vec2[state.PlayerCount];
            var originalHealth = new int[state.PlayerCount];
            var originalKills = new int[state.PlayerCount];
            var originalAlive = new bool[state.PlayerCount];
            for (int i = 0; i < state.PlayerCount; i++)
            {
                originalPositions[i] = state.Players[i].Position();
                originalHealth[i] = state.Players[i].Health;
                originalKills[i] = state.Players[i].Kills;
                originalAlive[i] = state.Players[i].Alive;
            }

            state.Players[0].Kills = GameConfig.MatchScoreLimit;
            state.Projectiles[0] = new ProjectileState
            {
                Id = 1,
                OwnerId = 0,
                X = 3900,
                Y = 100,
                VelX = 0,
                VelY = 0,
                LifeTicks = 100
            };
            state.ProjectileCount = 1;

            try
            {
                // Block every hashed and grid candidate while leaving the
                // test projectile in the clear corner outside the obstacle.
                GameConfig.Obstacles[0, 0] = -1000;
                GameConfig.Obstacles[0, 1] = -1000;
                GameConfig.Obstacles[0, 2] = 3850;
                GameConfig.Obstacles[0, 3] = 2850;

                Simulation.Step(state, Array.Empty<InputCommand>(), Array.Empty<int>(), 0);

                Assert.That(state.EventCount, Is.EqualTo(0),
                    "An aborted reset must not emit RoundReset.");
                Assert.That(state.ProjectileCount, Is.EqualTo(1),
                    "An aborted reset must not clear projectiles.");
                for (int i = 0; i < state.PlayerCount; i++)
                {
                    Assert.That(state.Players[i].Position(), Is.EqualTo(originalPositions[i]),
                        $"Player {i} position changed during an aborted reset.");
                    Assert.That(state.Players[i].Health, Is.EqualTo(originalHealth[i]));
                    Assert.That(state.Players[i].Alive, Is.EqualTo(originalAlive[i]));
                    Assert.That(state.Players[i].Kills,
                        Is.EqualTo(i == 0 ? GameConfig.MatchScoreLimit : originalKills[i]));
                }
            }
            finally
            {
                Array.Copy(originalObstacles, GameConfig.Obstacles, originalObstacles.Length);
            }
        }

        [Test]
        public void PlayerJoin_WhenNoValidPlacementExists_RejectsWithoutConsumingIdOrMutatingCount()
        {
            var state = new GameState();
            Simulation.Reset(state);
            var originalObstacles = (int[,])GameConfig.Obstacles.Clone();

            try
            {
                // Every hashed candidate and every grid fallback candidate
                // is inside this test-only blocker.
                GameConfig.Obstacles[0, 0] = -1000;
                GameConfig.Obstacles[0, 1] = -1000;
                GameConfig.Obstacles[0, 2] = 3850;
                GameConfig.Obstacles[0, 3] = 2850;

                bool added = Simulation.TryAddPlayer(state, out int playerId);

                Assert.That(added, Is.False);
                Assert.That(playerId, Is.EqualTo(0));
                Assert.That(state.PlayerCount, Is.EqualTo(0));
                Assert.That(state.NextPlayerId, Is.EqualTo(1));
                Assert.That(state.Players[0].Id, Is.EqualTo(0));
            }
            finally
            {
                Array.Copy(originalObstacles, GameConfig.Obstacles, originalObstacles.Length);
            }
        }

        [Test]
        public void TimedRespawn_WhenNoValidPlacementExists_RemainsDeadWithoutPartialMutation()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Assert.That(Simulation.TryAddPlayer(state, out int playerId), Is.True);
            int playerIndex = state.FindPlayer(playerId);
            PlayerState player = state.Players[playerIndex];
            player.Alive = false;
            player.Health = 0;
            player.RespawnTick = 1;
            player.Kills = 3;
            player.Deaths = 2;
            player.Ammo = 4;
            player.ReloadTicks = 5;
            state.Players[playerIndex] = player;

            Vec2 originalPosition = player.Position();
            int originalNextPlayerId = state.NextPlayerId;
            var originalObstacles = (int[,])GameConfig.Obstacles.Clone();

            try
            {
                // Force all deterministic hashed and grid candidates to fail.
                GameConfig.Obstacles[0, 0] = -1000;
                GameConfig.Obstacles[0, 1] = -1000;
                GameConfig.Obstacles[0, 2] = 3850;
                GameConfig.Obstacles[0, 3] = 2850;

                Simulation.Step(state, Array.Empty<InputCommand>(), Array.Empty<int>(), 0);

                PlayerState after = state.Players[playerIndex];
                Assert.That(state.Tick, Is.EqualTo(1u));
                Assert.That(state.PlayerCount, Is.EqualTo(1));
                Assert.That(state.NextPlayerId, Is.EqualTo(originalNextPlayerId));
                Assert.That(after.Alive, Is.False);
                Assert.That(after.Position(), Is.EqualTo(originalPosition));
                Assert.That(after.Health, Is.EqualTo(0));
                Assert.That(after.RespawnTick, Is.EqualTo(1u));
                Assert.That(after.Kills, Is.EqualTo(3));
                Assert.That(after.Deaths, Is.EqualTo(2));
                Assert.That(after.Ammo, Is.EqualTo(4));
                Assert.That(after.ReloadTicks, Is.EqualTo(5));
                Assert.That(state.EventCount, Is.EqualTo(0));
            }
            finally
            {
                Array.Copy(originalObstacles, GameConfig.Obstacles, originalObstacles.Length);
            }
        }
    }
}

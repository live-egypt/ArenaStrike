using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class BotBrainTests
    {
        [Test]
        public void Bot_EvadesIncomingProjectile_Orthogonally()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            state.Players[bIdx].X = 2000;
            state.Players[bIdx].Y = 1500;

            // Place an enemy projectile 200 cm to the left, heading straight right (+50, 0).
            state.Projectiles[0] = new ProjectileState
            {
                Id = 1,
                OwnerId = enemyId,
                X = 1800,
                Y = 1500,
                VelX = 50,
                VelY = 0,
                LifeTicks = 60,
            };
            state.ProjectileCount = 1;

            InputCommand decision = BotBrain.Decide(state, botId);

            Assert.That(decision.MoveY, Is.Not.EqualTo(0), "Bot should dodge orthogonally along Y.");
            Assert.That(decision.Fire, Is.False);
        }

        [Test]
        public void Bot_AlignsAndFires_WhenEnemyInLane()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            int eIdx = state.FindPlayer(enemyId);
            state.Players[bIdx].X = 1000;
            state.Players[bIdx].Y = 1500;
            state.Players[bIdx].FireCooldown = 0;

            state.Players[eIdx].X = 1600;
            state.Players[eIdx].Y = 1500;

            InputCommand decision = BotBrain.Decide(state, botId);

            Assert.That(decision.MoveX, Is.EqualTo(1));
            Assert.That(decision.MoveY, Is.EqualTo(0));
            Assert.That(decision.Fire, Is.True);
        }

        [Test]
        public void BotSimulation_IsCompletelyDeterministic()
        {
            string RunBots()
            {
                var s = new GameState();
                Simulation.Reset(s);
                int[] ids = new int[4];
                for (int i = 0; i < 4; i++) Simulation.TryAddPlayer(s, out ids[i]);

                var cmds = new InputCommand[4];
                for (int tick = 0; tick < 100; tick++)
                {
                    for (int i = 0; i < 4; i++) cmds[i] = BotBrain.Decide(s, ids[i]);
                    Simulation.Step(s, cmds, ids, 4);
                }
                return Wire.EncodeSnapshot(s);
            }

            string firstRun = RunBots();
            string secondRun = RunBots();
            Assert.That(firstRun, Is.EqualTo(secondRun));
        }

        [Test]
        public void DiagonalMovement_MatchesAxialSpeedFairness()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int p1);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 1000;
            state.Players[idx].Y = 1000;

            var inputs = new[] { new InputCommand(1, 1, 1, false) };
            var ids = new[] { p1 };
            Simulation.Step(state, inputs, ids, 1);

            int dx = state.Players[idx].X - 1000;
            int dy = state.Players[idx].Y - 1000;
            long distSq = (long)dx * dx + (long)dy * dy;
            Assert.That(distSq, Is.LessThanOrEqualTo(GameConfig.PlayerSpeedCmPerTick * GameConfig.PlayerSpeedCmPerTick));
        }

        [Test]
        public void Bot_DoesNotFire_ThroughObstacle()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            int eIdx = state.FindPlayer(enemyId);
            // Place bot at (900, 1000) and enemy at (1600, 1000) across Obstacle 0 [1100..1400, 800..1200]
            state.Players[bIdx].X = 900;
            state.Players[bIdx].Y = 1000;
            state.Players[bIdx].FireCooldown = 0;
            state.Players[eIdx].X = 1600;
            state.Players[eIdx].Y = 1000;

            InputCommand cmd = BotBrain.Decide(state, botId);
            Assert.That(cmd.Fire, Is.False);
        }

        [Test]
        public void Bot_SteersAroundObstacle_InsteadOfGettingStuck()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            int eIdx = state.FindPlayer(enemyId);
            // Bot directly left of Obstacle 0 [1100..1400, 800..1200]
            state.Players[bIdx].X = 1040;
            state.Players[bIdx].Y = 1000;
            state.Players[eIdx].X = 1600;
            state.Players[eIdx].Y = 1000;

            InputCommand cmd = BotBrain.Decide(state, botId);
            Assert.That(GameConfig.PointHitsObstacle(
                state.Players[bIdx].X + cmd.MoveX * 30,
                state.Players[bIdx].Y + cmd.MoveY * 30,
                GameConfig.PlayerRadiusCm), Is.False);
        }

        [Test]
        public void Bot_Evade_PrefersObstacleFreePerpendicular_WhenThreatFromLeft()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            // Bot just below obstacle 0 [1100..1400, 800..1200]: the up step
            // enters the obstacle's padded box, the down step is free.
            state.Players[bIdx].X = 1250;
            state.Players[bIdx].Y = 720;

            // Projectile approaching from the left at the bot's height.
            state.Projectiles[0] = new ProjectileState
            {
                Id = 1,
                OwnerId = enemyId,
                X = 1000,
                Y = 720,
                VelX = 50,
                VelY = 0,
                LifeTicks = 60,
            };
            state.ProjectileCount = 1;

            InputCommand cmd = BotBrain.Decide(state, botId);
            Assert.That(cmd.Fire, Is.False, "Evade layer suppresses fire.");
            Assert.That(cmd.MoveY, Is.EqualTo(-1), "Evade must pick the free downward step.");
            Assert.That(GameConfig.PointHitsObstacle(
                state.Players[bIdx].X + cmd.MoveX * 30,
                state.Players[bIdx].Y + cmd.MoveY * 30,
                GameConfig.PlayerRadiusCm), Is.False, "Evade step must not enter cover.");
        }

        [Test]
        public void Bot_Evade_PrefersObstacleFreePerpendicular_WhenThreatFromRight()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            state.Players[bIdx].X = 1250;
            state.Players[bIdx].Y = 720;

            // Mirrored threat: projectile approaching from the right.
            state.Projectiles[0] = new ProjectileState
            {
                Id = 1,
                OwnerId = enemyId,
                X = 1500,
                Y = 720,
                VelX = -50,
                VelY = 0,
                LifeTicks = 60,
            };
            state.ProjectileCount = 1;

            InputCommand cmd = BotBrain.Decide(state, botId);
            Assert.That(cmd.Fire, Is.False, "Evade layer suppresses fire.");
            Assert.That(GameConfig.PointHitsObstacle(
                state.Players[bIdx].X + cmd.MoveX * 30,
                state.Players[bIdx].Y + cmd.MoveY * 30,
                GameConfig.PlayerRadiusCm), Is.False, "Evade step must not enter cover.");
        }
        [Test]
        public void Bot_Evade_HoldsPosition_WhenBothPerpendicularStepsAreBlocked()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int botId);
            Simulation.TryAddPlayer(state, out int enemyId);

            int bIdx = state.FindPlayer(botId);
            // This defensive regression models an overlapping/invalid state
            // inside cover, where neither perpendicular escape step is safe.
            state.Players[bIdx].X = 1250;
            state.Players[bIdx].Y = 1000;

            state.Projectiles[0] = new ProjectileState
            {
                Id = 1,
                OwnerId = enemyId,
                X = 1000,
                Y = 1000,
                VelX = 50,
                VelY = 0,
                LifeTicks = 60,
            };
            state.ProjectileCount = 1;

            Assert.That(GameConfig.PointHitsObstacle(1250, 1030, GameConfig.PlayerRadiusCm), Is.True);
            Assert.That(GameConfig.PointHitsObstacle(1250, 970, GameConfig.PlayerRadiusCm), Is.True);

            InputCommand cmd = BotBrain.Decide(state, botId);
            Assert.That(cmd.Fire, Is.False, "Evade must continue suppressing fire.");
            Assert.That(cmd.MoveX, Is.EqualTo(0), "No clear perpendicular step exists.");
            Assert.That(cmd.MoveY, Is.EqualTo(0), "Hold position rather than choose a blocked step.");
        }

    }
}

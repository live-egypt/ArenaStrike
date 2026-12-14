using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class SimulationTests
    {
        private static GameState NewStateWithTwoPlayers(out int p1, out int p2)
        {
            var state = new GameState();
            Simulation.Reset(state);
            Assert.That(Simulation.TryAddPlayer(state, out p1), Is.True);
            Assert.That(Simulation.TryAddPlayer(state, out p2), Is.True);
            return state;
        }

        [Test]
        public void Spawn_IsInsideArena_AndDeterministic()
        {
            Vec2 a = Simulation.SpawnPosition(1, 100, 0);
            Vec2 b = Simulation.SpawnPosition(1, 100, 0);
            Assert.That(a.X, Is.EqualTo(b.X));
            Assert.That(a.Y, Is.EqualTo(b.Y));
            Assert.That(a.X, Is.InRange(0, GameConfig.ArenaWidthCm));
            Assert.That(a.Y, Is.InRange(0, GameConfig.ArenaHeightCm));
        }

        [Test]
        public void Move_AdvancesBySpeedPerTick_AndClampsToArena()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 100;
            state.Players[idx].Y = 100;
            var inputs = new[] { new InputCommand(1, 1, 0, false) };
            var ids = new[] { p1 };
            Simulation.Step(state, inputs, ids, 1);
            Assert.That(state.Players[idx].X, Is.EqualTo(100 + GameConfig.PlayerSpeedCmPerTick));
            Assert.That(state.Players[idx].Y, Is.EqualTo(100));

            // Drive into the wall: must stop before the wall plane, never
            // leave the arena nor stand on the boundary line.
            state.Players[idx].X = GameConfig.ArenaWidthCm - 1;
            for (int i = 0; i < 10; i++)
            {
                Simulation.Step(state, inputs, ids, 1);
            }
            Assert.That(state.Players[idx].X, Is.EqualTo(GameConfig.ArenaWidthCm - 1));
        }

        [Test]
        public void Fire_RespectsCooldown_AndCreatesProjectile()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 700;
            state.Players[idx].Y = 1000;
            var fire = new[] { new InputCommand(1, 1, 0, true) };
            var ids = new[] { p1 };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Players[idx].FireCooldown, Is.EqualTo(GameConfig.FireCooldownTicks));

            // Firing again during cooldown creates nothing.
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
        }

        [Test]
        public void Projectile_Hits_AndDamages_Opponent()
        {
            var state = NewStateWithTwoPlayers(out int p1, out int p2);
            int i1 = state.FindPlayer(p1);
            int i2 = state.FindPlayer(p2);
            state.Players[i1].X = 700;
            state.Players[i1].Y = 1000;
            state.Players[i1].FacingX = 1;
            state.Players[i1].FacingY = 0;
            state.Players[i2].X = 900;
            state.Players[i2].Y = 1000;
            state.Players[i2].Health = GameConfig.PlayerMaxHealth;
            var fire = new[] { new InputCommand(1, 0, 0, true) };
            var ids = new[] { p1 };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));

            // Projectile moves 50 cm/tick. Target is ~100 cm away.
            // A few ticks must hit: health drops, projectile is consumed.
            var none = new InputCommand[0];
            var noIds = new int[0];
            for (int i = 0; i < 5; i++)
            {
                Simulation.Step(state, none, noIds, 0);
                if (state.Players[state.FindPlayer(p2)].Health < GameConfig.PlayerMaxHealth) break;
            }
            Assert.That(state.Players[state.FindPlayer(p2)].Health, Is.EqualTo(GameConfig.PlayerMaxHealth - 1));
            Assert.That(state.ProjectileCount, Is.EqualTo(0));
        }

        [Test]
        public void Death_AndRespawn_FollowTheRules()
        {
            var state = NewStateWithTwoPlayers(out int p1, out int p2);
            int i1 = state.FindPlayer(p1);
            int i2 = state.FindPlayer(p2);
            state.Players[i1].X = 700;
            state.Players[i1].Y = 1000;
            state.Players[i1].FacingX = 1;
            state.Players[i1].FacingY = 0;
            state.Players[i2].X = 900;
            state.Players[i2].Y = 1000;
            state.Players[i2].Health = 1;

            var fire = new[] { new InputCommand(1, 0, 0, true) };
            var ids = new[] { p1 };
            var none = new InputCommand[0];
            var noIds = new int[0];
            Simulation.Step(state, fire, ids, 1);
            for (int i = 0; i < 5; i++) Simulation.Step(state, none, noIds, 0);

            int deadIdx = state.FindPlayer(p2);
            Assert.That(state.Players[deadIdx].Alive, Is.False);
            Assert.That(state.Players[deadIdx].Deaths, Is.EqualTo(1));
            Assert.That(state.Players[state.FindPlayer(p1)].Kills, Is.EqualTo(1));
            Assert.That(state.EventCount, Is.GreaterThanOrEqualTo(0));

            // Step until respawn. Respawn restores health and aliveness.
            uint respawnTick = state.Players[deadIdx].RespawnTick;
            while (state.Tick < respawnTick)
            {
                Simulation.Step(state, none, noIds, 0);
            }
            // One more step triggers the respawn branch (Tick >= RespawnTick).
            Simulation.Step(state, none, noIds, 0);
            int aliveIdx = state.FindPlayer(p2);
            Assert.That(state.Players[aliveIdx].Alive, Is.True);
            Assert.That(state.Players[aliveIdx].Health, Is.EqualTo(GameConfig.PlayerMaxHealth));
        }

        [Test]
        public void Determinism_SameInputs_SameSnapshotJson()
        {
            string Run()
            {
                var s = new GameState();
                Simulation.Reset(s);
                Simulation.TryAddPlayer(s, out int a);
                Simulation.TryAddPlayer(s, out int b);
                var inputs = new[] { new InputCommand(1, 1, 0, true), new InputCommand(1, 0, 1, false) };
                var ids = new[] { a, b };
                for (int i = 0; i < 20; i++) Simulation.Step(s, inputs, ids, 2);
                return Wire.EncodeSnapshot(s);
            }
            string firstRun = Run();
            string secondRun = Run();
            Assert.That(firstRun, Is.EqualTo(secondRun));
        }

        [Test]
        public void RemovePlayer_RemovesTheirProjectiles()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 700;
            state.Players[idx].Y = 1000;
            var fire = new[] { new InputCommand(1, 1, 0, true) };
            var ids = new[] { p1 };
            Simulation.Step(state, fire, ids, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Simulation.RemovePlayer(state, p1);
            Assert.That(state.PlayerCount, Is.EqualTo(1));
            Assert.That(state.ProjectileCount, Is.EqualTo(0));
            Assert.That(state.FindPlayer(p1), Is.EqualTo(-1));
        }

        [Test]
        public void TryAddPlayer_RejectsSeventeenthPlayer()
        {
            var state = new GameState();
            Simulation.Reset(state);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(state, out _), Is.True);
            }
            Assert.That(Simulation.TryAddPlayer(state, out int rejectedId), Is.False);
            Assert.That(rejectedId, Is.EqualTo(0));
            Assert.That(state.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers));
        }

        [Test]
        public void SegmentDistance_ZeroLengthSegment_DoesNotDivideByZero()
        {
            long d2 = Vec2.SegmentPointDistanceSquared(new Vec2(100, 100), new Vec2(100, 100), new Vec2(103, 104));
            Assert.That(d2, Is.EqualTo(25));
        }

        [Test]
        public void Obstacle_BlocksPlayerMovement_AndConsumesProjectile()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            // Obstacle 0 is [1100..1400, 800..1200]. Place player just left of it and fire right.
            state.Players[idx].X = 1040;
            state.Players[idx].Y = 1000;
            state.Players[idx].FacingX = 1;
            state.Players[idx].FacingY = 0;

            var fireRight = new[] { new InputCommand(1, 1, 0, true) };
            var ids = new[] { p1 };
            Simulation.Step(state, fireRight, ids, 1);

            // Player should not enter obstacle X >= 1100 - PlayerRadiusCm (1050)
            Assert.That(state.Players[idx].X, Is.LessThan(1050));

            // Advance a few ticks: projectile hits obstacle and is consumed
            var none = new InputCommand[0];
            var noIds = new int[0];
            for (int i = 0; i < 6; i++) Simulation.Step(state, none, noIds, 0);
            Assert.That(state.ProjectileCount, Is.EqualTo(0));
        }

        [Test]
        public void Match_ResetsCleanly_WhenScoreLimitReached()
        {
            var state = NewStateWithTwoPlayers(out int p1, out int p2);
            int i1 = state.FindPlayer(p1);
            int i2 = state.FindPlayer(p2);
            state.Players[i1].Kills = GameConfig.MatchScoreLimit;
            state.Players[i2].Deaths = 4;

            Simulation.Step(state, new InputCommand[0], new int[0], 0);

            Assert.That(state.Players[state.FindPlayer(p1)].Kills, Is.EqualTo(0));
            Assert.That(state.Players[state.FindPlayer(p2)].Deaths, Is.EqualTo(0));
            Assert.That(state.Players[state.FindPlayer(p2)].Alive, Is.True);
        }

        [Test]
        public void Stances_AndSprint_ChangeMovementSpeed_AndDrainStamina()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 500;
            state.Players[idx].Y = 500;

            var sprint = new[] { new InputCommand(1, 1, 0, false, GameConfig.StanceStand, 0, true, false, 0) };
            Simulation.Step(state, sprint, new[] { p1 }, 1);
            Assert.That(state.Players[idx].X, Is.EqualTo(500 + GameConfig.SprintSpeedCmPerTick));
            Assert.That(state.Players[idx].Stamina, Is.LessThan(GameConfig.MaxStamina));

            int beforeProne = state.Players[idx].X;
            var prone = new[] { new InputCommand(2, 1, 0, false, GameConfig.StanceProne, 0, false, false, 0) };
            Simulation.Step(state, prone, new[] { p1 }, 1);
            Assert.That(state.Players[idx].X, Is.EqualTo(beforeProne + GameConfig.ProneSpeedCmPerTick));
        }

        [Test]
        public void Lean_ShiftsMuzzleLaterally_AndReloadRefillsAmmo()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 700;
            state.Players[idx].Y = 1000;
            state.Players[idx].FacingX = 1;
            state.Players[idx].FacingY = 0;
            state.Players[idx].Ammo = 1;

            var leanFire = new[] { new InputCommand(1, 0, 0, true, GameConfig.StanceCrouch, 1, false, false, 0) };
            Simulation.Step(state, leanFire, new[] { p1 }, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(1));
            Assert.That(state.Projectiles[0].Y, Is.EqualTo(1000 + GameConfig.LeanOffsetCm));
            Assert.That(state.Players[idx].Ammo, Is.EqualTo(0));

            var reload = new[] { new InputCommand(2, 0, 0, false, GameConfig.StanceCrouch, 0, false, true, 0) };
            Simulation.Step(state, reload, new[] { p1 }, 1);
            Assert.That(state.Players[idx].ReloadTicks, Is.GreaterThan(0));
            for (int t = 0; t < GameConfig.ReloadDurationTicks; t++)
            {
                Simulation.Step(state, new InputCommand[0], new int[0], 0);
            }
            Assert.That(state.Players[state.FindPlayer(p1)].Ammo, Is.EqualTo(GameConfig.MagazineSize));
        }

        [Test]
        public void BurstWeapon_FiresThreeProjectiles_AndConsumesThreeAmmo()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 700;
            state.Players[idx].Y = 1000;

            var burst = new[] { new InputCommand(1, 1, 0, true, GameConfig.StanceStand, 0, false, false, GameConfig.WeaponBurst) };
            Simulation.Step(state, burst, new[] { p1 }, 1);

            Assert.That(state.ProjectileCount, Is.EqualTo(3));
            Assert.That(state.Players[idx].Ammo, Is.EqualTo(GameConfig.MagazineSize - 3));
        }

        [Test]
        public void CannotFire_WhileSprinting_OrReloading()
        {
            var state = NewStateWithTwoPlayers(out int p1, out _);
            int idx = state.FindPlayer(p1);
            state.Players[idx].X = 700;
            state.Players[idx].Y = 1000;

            var sprintFire = new[] { new InputCommand(1, 1, 0, true, GameConfig.StanceStand, 0, true, false, 0) };
            Simulation.Step(state, sprintFire, new[] { p1 }, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(0));

            // Reload is only accepted when the magazine is not already full.
            state.Players[idx].Ammo = GameConfig.MagazineSize - 1;
            var reloadFire = new[] { new InputCommand(2, 0, 0, true, GameConfig.StanceStand, 0, false, true, 0) };
            Simulation.Step(state, reloadFire, new[] { p1 }, 1);
            Assert.That(state.ProjectileCount, Is.EqualTo(0));
        }
    }
}

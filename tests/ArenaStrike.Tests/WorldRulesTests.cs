using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class WorldRulesTests
    {
        [Test]
        public void Obstacles_AreStrictlyInsideArena_WithValidBounds()
        {
            int count = GameConfig.Obstacles.GetLength(0);
            Assert.That(count, Is.EqualTo(4));
            for (int i = 0; i < count; i++)
            {
                int xMin = GameConfig.Obstacles[i, 0];
                int yMin = GameConfig.Obstacles[i, 1];
                int xMax = GameConfig.Obstacles[i, 2];
                int yMax = GameConfig.Obstacles[i, 3];

                Assert.That(xMin, Is.GreaterThan(0));
                Assert.That(yMin, Is.GreaterThan(0));
                Assert.That(xMax, Is.LessThan(GameConfig.ArenaWidthCm));
                Assert.That(yMax, Is.LessThan(GameConfig.ArenaHeightCm));
                Assert.That(xMax, Is.GreaterThan(xMin));
                Assert.That(yMax, Is.GreaterThan(yMin));
            }
        }

        [Test]
        public void StanceLaws_EnforceSpeedAndHitboxTradeoffs()
        {
            Assert.That(GameConfig.SprintSpeedCmPerTick, Is.GreaterThan(GameConfig.PlayerSpeedCmPerTick));
            Assert.That(GameConfig.PlayerSpeedCmPerTick, Is.GreaterThan(GameConfig.CrouchSpeedCmPerTick));
            Assert.That(GameConfig.CrouchSpeedCmPerTick, Is.GreaterThan(GameConfig.ProneSpeedCmPerTick));

            Assert.That(GameConfig.PlayerRadiusCm, Is.GreaterThan(GameConfig.CrouchRadiusCm));
            Assert.That(GameConfig.CrouchRadiusCm, Is.GreaterThan(GameConfig.ProneRadiusCm));
        }

        [Test]
        public void MatchTimerLaw_IsTickAnchored()
        {
            Assert.That(GameConfig.MatchDurationTicks, Is.GreaterThan(0));
            Assert.That(GameConfig.MatchDurationTicks % GameConfig.TickRate, Is.EqualTo(0));
        }

        [Test]
        public void AimOverrideLaw_AimLaneIsEightWayUnit()
        {
            var clamped = Validation.ClampInput(new InputCommand(1, 0, 0, false, 0, 0, false, false, 0, 1, -1));
            Assert.That(clamped.AimX, Is.InRange(-1, 1));
            Assert.That(clamped.AimY, Is.InRange(-1, 1));
        }
    }
}

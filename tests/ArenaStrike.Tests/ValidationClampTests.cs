using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Regression tests for Validation.ClampInput — the sanitization
    /// boundary every client input passes through in ConnectionManager
    /// before it can affect the simulation.
    /// </summary>
    [TestFixture]
    public class ValidationClampTests
    {
        private static InputCommand Make(int mx = 0, int my = 0, int stance = 0, int lean = 0, int weapon = 0)
        {
            return new InputCommand(42, mx, my, true, stance, lean, true, true, weapon);
        }

        [Test]
        public void ClampInput_ClampsMoveAxesToUnitRange()
        {
            Assert.That(Validation.ClampInput(Make(mx: int.MaxValue)).MoveX, Is.EqualTo(1));
            Assert.That(Validation.ClampInput(Make(mx: int.MinValue)).MoveX, Is.EqualTo(-1));
            Assert.That(Validation.ClampInput(Make(mx: 5)).MoveX, Is.EqualTo(1));
            Assert.That(Validation.ClampInput(Make(mx: -5)).MoveX, Is.EqualTo(-1));
            Assert.That(Validation.ClampInput(Make(my: int.MaxValue)).MoveY, Is.EqualTo(1));
            Assert.That(Validation.ClampInput(Make(my: int.MinValue)).MoveY, Is.EqualTo(-1));
        }

        [Test]
        public void ClampInput_PreservesValidMoveAxes()
        {
            var clamped = Validation.ClampInput(Make(mx: -1, my: 1));
            Assert.That(clamped.MoveX, Is.EqualTo(-1));
            Assert.That(clamped.MoveY, Is.EqualTo(1));
            Assert.That(Validation.ClampInput(Make()).MoveX, Is.EqualTo(0));
            Assert.That(Validation.ClampInput(Make()).MoveY, Is.EqualTo(0));
        }

        [Test]
        public void ClampInput_ClampsStanceToKnownValues()
        {
            Assert.That(Validation.ClampInput(Make(stance: -1)).Stance, Is.EqualTo(GameConfig.StanceStand));
            Assert.That(Validation.ClampInput(Make(stance: GameConfig.StanceCrouch)).Stance, Is.EqualTo(GameConfig.StanceCrouch));
            Assert.That(Validation.ClampInput(Make(stance: GameConfig.StanceProne)).Stance, Is.EqualTo(GameConfig.StanceProne));
            Assert.That(Validation.ClampInput(Make(stance: GameConfig.StanceProne + 1)).Stance, Is.EqualTo(GameConfig.StanceProne));
            Assert.That(Validation.ClampInput(Make(stance: int.MaxValue)).Stance, Is.EqualTo(GameConfig.StanceProne));
        }

        [Test]
        public void ClampInput_ClampsLeanToUnitRange()
        {
            Assert.That(Validation.ClampInput(Make(lean: -5)).Lean, Is.EqualTo(-1));
            Assert.That(Validation.ClampInput(Make(lean: -1)).Lean, Is.EqualTo(-1));
            Assert.That(Validation.ClampInput(Make(lean: 0)).Lean, Is.EqualTo(0));
            Assert.That(Validation.ClampInput(Make(lean: 1)).Lean, Is.EqualTo(1));
            Assert.That(Validation.ClampInput(Make(lean: 5)).Lean, Is.EqualTo(1));
        }

        [Test]
        public void ClampInput_OnlyKnownWeaponsSurvive()
        {
            Assert.That(Validation.ClampInput(Make(weapon: GameConfig.WeaponRifle)).Weapon, Is.EqualTo(GameConfig.WeaponRifle));
            Assert.That(Validation.ClampInput(Make(weapon: GameConfig.WeaponBurst)).Weapon, Is.EqualTo(GameConfig.WeaponBurst));
            Assert.That(Validation.ClampInput(Make(weapon: 2)).Weapon, Is.EqualTo(GameConfig.WeaponRifle));
            Assert.That(Validation.ClampInput(Make(weapon: -1)).Weapon, Is.EqualTo(GameConfig.WeaponRifle));
            Assert.That(Validation.ClampInput(Make(weapon: int.MaxValue)).Weapon, Is.EqualTo(GameConfig.WeaponRifle));
        }

        [Test]
        public void ClampInput_PreservesTickAndBooleanIntent()
        {
            var clamped = Validation.ClampInput(Make(mx: 99));
            Assert.That(clamped.Tick, Is.EqualTo(42u));
            Assert.That(clamped.Fire, Is.True);
            Assert.That(clamped.Sprint, Is.True);
            Assert.That(clamped.Reload, Is.True);
        }
    }
}

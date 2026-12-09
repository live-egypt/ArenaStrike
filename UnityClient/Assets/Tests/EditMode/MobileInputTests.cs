#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using ArenaStrike.Client;
using ArenaStrike.Core;
using NUnit.Framework;
using UnityEngine;

namespace ArenaStrike.Client.Tests
{
    public class MobileInputTests
    {
        [Test]
        public void FloatingJoystick_TracksFingerId_AndIndependentFireTouch()
        {
            var collector = new InputCollector();

            // Frame 1: left thumb touches down at (200, 300), right thumb taps fire at (850, 250).
            var frame1 = new[]
            {
                new Touch { fingerId = 1, phase = TouchPhase.Began, position = new Vector2(200f, 300f) },
                new Touch { fingerId = 2, phase = TouchPhase.Began, position = new Vector2(850f, 250f) }
            };
            int mx = 0, my = 0;
            bool fire = false;
            collector.ProcessTouches(frame1, 1000, 1000, ref mx, ref my, ref fire);
            Assert.IsTrue(collector.IsJoystickActive);
            Assert.IsTrue(fire);

            // Frame 2: left thumb drags right-up to (320, 420), right thumb lifts.
            var frame2 = new[]
            {
                new Touch { fingerId = 1, phase = TouchPhase.Moved, position = new Vector2(320f, 420f) },
                new Touch { fingerId = 2, phase = TouchPhase.Ended, position = new Vector2(850f, 250f) }
            };
            mx = 0; my = 0; fire = false;
            collector.ProcessTouches(frame2, 1000, 1000, ref mx, ref my, ref fire);
            Assert.AreEqual(1, InputCollector.ClampAxis(mx));
            Assert.AreEqual(1, InputCollector.ClampAxis(my));
            Assert.IsFalse(fire);
        }

        [Test]
        public void FloatingJoystick_ResetsWhenTouchEnds()
        {
            var collector = new InputCollector();
            var start = new[] { new Touch { fingerId = 7, phase = TouchPhase.Began, position = new Vector2(180f, 250f) } };
            int mx = 0, my = 0; bool fire = false;
            collector.ProcessTouches(start, 1000, 1000, ref mx, ref my, ref fire);
            Assert.IsTrue(collector.IsJoystickActive);

            var end = new[] { new Touch { fingerId = 7, phase = TouchPhase.Ended, position = new Vector2(180f, 250f) } };
            collector.ProcessTouches(end, 1000, 1000, ref mx, ref my, ref fire);
            Assert.IsFalse(collector.IsJoystickActive);
        }

        [Test]
        public void TacticalToggles_UpdateStanceLeanAndWeapon()
        {
            var collector = new InputCollector();
            collector.ToggleCrouch();
            Assert.AreEqual(GameConfig.StanceCrouch, collector.Stance);
            collector.ToggleProne();
            Assert.AreEqual(GameConfig.StanceProne, collector.Stance);
            collector.ToggleSprint();
            Assert.IsTrue(collector.IsSprinting);
            Assert.AreEqual(GameConfig.StanceStand, collector.Stance);
            collector.ToggleLean(-1);
            Assert.AreEqual(-1, collector.Lean);
            collector.SwitchWeapon();
            Assert.AreEqual(GameConfig.WeaponBurst, collector.Weapon);
        }
    }
}
#endif

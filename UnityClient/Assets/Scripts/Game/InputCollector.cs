using ArenaStrike.Core;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// PUBG-style multi-touch + keyboard input collector.
    /// Supports floating joystick, Fire, Sprint, Crouch, Prone, Lean L/R,
    /// Reload, and Weapon Switch.
    /// </summary>
    public sealed class InputCollector
    {
        private int _moveFingerId = -1;
        private int _fireFingerId = -1;
        private Vector2 _moveOrigin;
        private Vector2 _moveCurrent;

        public int Stance { get; private set; }
        public int Lean { get; private set; }
        public int Weapon { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool ReloadRequested { get; private set; }

        public bool IsJoystickActive => _moveFingerId != -1;
        public Vector2 JoystickOrigin => _moveOrigin;
        public Vector2 JoystickCurrent => _moveCurrent;
        public bool IsFirePressed { get; private set; }

        public void ToggleCrouch()
        {
            Stance = Stance == GameConfig.StanceCrouch ? GameConfig.StanceStand : GameConfig.StanceCrouch;
        }

        public void ToggleProne()
        {
            Stance = Stance == GameConfig.StanceProne ? GameConfig.StanceStand : GameConfig.StanceProne;
        }

        public void ToggleSprint()
        {
            IsSprinting = !IsSprinting;
            if (IsSprinting) Stance = GameConfig.StanceStand;
        }

        public void ToggleLean(int dir)
        {
            Lean = Lean == dir ? 0 : dir;
        }

        public void TriggerReload()
        {
            ReloadRequested = true;
        }

        public void SwitchWeapon()
        {
            Weapon = Weapon == GameConfig.WeaponRifle ? GameConfig.WeaponBurst : GameConfig.WeaponRifle;
        }

        public InputCommand Collect(uint tick)
        {
            int mx = 0;
            int my = 0;
            bool fire = false;

            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) mx += 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) mx -= 1;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) my += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) my -= 1;
            if (Input.GetKey(KeyCode.Space)) fire = true;

            if (Input.GetKeyDown(KeyCode.C)) ToggleCrouch();
            if (Input.GetKeyDown(KeyCode.Z)) ToggleProne();
            if (Input.GetKeyDown(KeyCode.Q)) ToggleLean(-1);
            if (Input.GetKeyDown(KeyCode.E)) ToggleLean(1);
            if (Input.GetKeyDown(KeyCode.R)) ReloadRequested = true;
            if (Input.GetKeyDown(KeyCode.Tab)) SwitchWeapon();

            bool sprint = IsSprinting || Input.GetKey(KeyCode.LeftShift);
            if (sprint) Stance = GameConfig.StanceStand;

            ProcessTouches(Input.touches, Screen.width, Screen.height, ref mx, ref my, ref fire);
            IsFirePressed = fire;

            bool reloadNow = ReloadRequested;
            ReloadRequested = false;

            return new InputCommand(
                tick,
                ClampAxis(mx),
                ClampAxis(my),
                fire,
                Stance,
                Lean,
                sprint,
                reloadNow,
                Weapon);
        }

        public void ProcessTouches(
            Touch[] touches,
            int screenWidth,
            int screenHeight,
            ref int moveX,
            ref int moveY,
            ref bool fire)
        {
            if (touches == null || screenWidth <= 0 || screenHeight <= 0)
            {
                _moveFingerId = -1;
                _fireFingerId = -1;
                return;
            }

            float halfWidth = screenWidth * 0.5f;
            float maxRadius = Mathf.Max(40f, Mathf.Min(screenWidth, screenHeight) * 0.14f);
            float deadZone = maxRadius * 0.22f;

            bool moveSeen = false;
            bool fireSeen = false;

            for (int i = 0; i < touches.Length; i++)
            {
                Touch t = touches[i];
                bool active = t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled;

                if (!active)
                {
                    if (t.fingerId == _moveFingerId) _moveFingerId = -1;
                    if (t.fingerId == _fireFingerId) _fireFingerId = -1;
                    continue;
                }

                if (t.fingerId != _moveFingerId && t.fingerId != _fireFingerId)
                {
                    if (t.position.x < halfWidth && t.position.y < screenHeight * 0.78f && _moveFingerId == -1)
                    {
                        _moveFingerId = t.fingerId;
                        _moveOrigin = t.position;
                        _moveCurrent = t.position;
                    }
                    else if (t.position.x >= halfWidth && _fireFingerId == -1)
                    {
                        // Fire zone: bottom-right quadrant so top-right tactical buttons remain clickable.
                        if (t.position.y < screenHeight * 0.45f)
                        {
                            _fireFingerId = t.fingerId;
                        }
                    }
                }

                if (t.fingerId == _moveFingerId)
                {
                    moveSeen = true;
                    Vector2 delta = t.position - _moveOrigin;
                    if (delta.magnitude > maxRadius)
                    {
                        delta = delta.normalized * maxRadius;
                    }
                    _moveCurrent = _moveOrigin + delta;

                    if (delta.x > deadZone) moveX += 1;
                    else if (delta.x < -deadZone) moveX -= 1;

                    if (delta.y > deadZone) moveY += 1;
                    else if (delta.y < -deadZone) moveY -= 1;
                }
                else if (t.fingerId == _fireFingerId)
                {
                    fireSeen = true;
                    fire = true;
                }
            }

            if (!moveSeen) _moveFingerId = -1;
            if (!fireSeen) _fireFingerId = -1;
        }

        public static int ClampAxis(int value)
        {
            if (value > 1) return 1;
            if (value < -1) return -1;
            return value;
        }
    }
}

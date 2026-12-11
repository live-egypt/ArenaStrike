using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// All client-supplied data is validated here, before it can affect
    /// the simulation. The server never trusts a name, a tick or an input
    /// that has not passed through this class.
    /// </summary>
    public static class Validation
    {
        public static bool IsValidName(string name)
        {
            if (name == null) return false;
            if (name.Length < GameConfig.MinNameLength) return false;
            if (name.Length > GameConfig.MaxNameLength) return false;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-';
                if (!ok) return false;
            }
            return true;
        }

        public static InputCommand ClampInput(InputCommand input)
        {
            int mx = input.MoveX < -1 ? -1 : (input.MoveX > 1 ? 1 : input.MoveX);
            int my = input.MoveY < -1 ? -1 : (input.MoveY > 1 ? 1 : input.MoveY);
            int stance = input.Stance < 0 ? 0 : (input.Stance > GameConfig.StanceProne ? GameConfig.StanceProne : input.Stance);
            int lean = input.Lean < -1 ? -1 : (input.Lean > 1 ? 1 : input.Lean);
            int weapon = input.Weapon == GameConfig.WeaponBurst ? GameConfig.WeaponBurst : GameConfig.WeaponRifle;
            int aimX = input.AimX < -1 ? -1 : (input.AimX > 1 ? 1 : input.AimX);
            int aimY = input.AimY < -1 ? -1 : (input.AimY > 1 ? 1 : input.AimY);
            return new InputCommand(input.Tick, mx, my, input.Fire, stance, lean, input.Sprint, input.Reload, weapon, aimX, aimY);
        }

        /// <summary>
        /// Reject inputs that are absurdly far in the future (clock games)
        /// or absurdly stale (replay). Normal latency is a few ticks.
        /// </summary>
        public static bool IsTickPlausible(uint inputTick, uint serverTick)
        {
            if (inputTick > serverTick)
            {
                return inputTick - serverTick <= 30;
            }
            return serverTick - inputTick <= 300;
        }
    }
}

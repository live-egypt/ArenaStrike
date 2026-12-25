using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// One tick of player intent. Supports movement, firing, stance
    /// (stand/crouch/prone), sprint, lean (-1/0/1), reload, and weapon switch.
    /// </summary>
    public struct InputCommand
    {
        public uint Tick;
        public int MoveX;
        public int MoveY;
        public bool Fire;
        public int Stance;
        public int Lean;
        public bool Sprint;
        public bool Reload;
        public int Weapon;

        public InputCommand(uint tick, int moveX, int moveY, bool fire)
        {
            Tick = tick;
            MoveX = moveX;
            MoveY = moveY;
            Fire = fire;
            Stance = 0;
            Lean = 0;
            Sprint = false;
            Reload = false;
            Weapon = 0;
        }

        public InputCommand(
            uint tick,
            int moveX,
            int moveY,
            bool fire,
            int stance,
            int lean,
            bool sprint,
            bool reload,
            int weapon)
        {
            Tick = tick;
            MoveX = moveX;
            MoveY = moveY;
            Fire = fire;
            Stance = stance;
            Lean = lean;
            Sprint = sprint;
            Reload = reload;
            Weapon = weapon;
        }
    }
}

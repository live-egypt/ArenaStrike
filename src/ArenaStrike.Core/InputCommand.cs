using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// One tick of player intent. Supports movement, firing, stance
    /// (stand/crouch/prone), sprint, lean (-1/0/1), reload, weapon switch,
    /// and an optional 8-way aim lane (AimX/AimY in {-1,0,1}). When aim is
    /// present it sets facing even while standing still; when absent (0,0)
    /// facing keeps deriving from movement, which preserves the legacy
    /// wire behaviour for older clients.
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
        public int AimX;
        public int AimY;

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
            AimX = 0;
            AimY = 0;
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
            AimX = 0;
            AimY = 0;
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
            int weapon,
            int aimX,
            int aimY)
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
            AimX = aimX;
            AimY = aimY;
        }
    }
}

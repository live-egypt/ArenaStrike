using System;

namespace ArenaStrike.Core
{
    public struct PlayerState
    {
        public int Id;
        public int X;
        public int Y;
        public int Health;
        public bool Alive;
        public uint RespawnTick;
        public int FireCooldown;
        public int FacingX;
        public int FacingY;
        public int Kills;
        public int Deaths;
        public int Stance;      // 0 = Stand, 1 = Crouch, 2 = Prone
        public int Lean;        // -1 = Left, 0 = Center, 1 = Right
        public int Stamina;     // 0..100
        public int Ammo;        // 0..MagazineSize
        public int ReloadTicks; // >0 while reloading
        public int Weapon;      // 0 = Rifle, 1 = Burst

        public Vec2 Position()
        {
            return new Vec2(X, Y);
        }
    }
}

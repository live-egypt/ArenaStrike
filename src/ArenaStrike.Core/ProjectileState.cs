using System;

namespace ArenaStrike.Core
{
    public struct ProjectileState
    {
        public int Id;
        public int OwnerId;
        public int X;
        public int Y;
        public int VelX;
        public int VelY;
        public int LifeTicks;

        public Vec2 Position()
        {
            return new Vec2(X, Y);
        }
    }
}

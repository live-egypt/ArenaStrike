using System;

namespace ArenaStrike.Core
{
    /// <summary>Integer 2D vector in centimetres. No float anywhere.</summary>
    public struct Vec2
    {
        public int X;
        public int Y;

        public Vec2(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Vec2 Add(Vec2 other)
        {
            return new Vec2(X + other.X, Y + other.Y);
        }

        public Vec2 Scale(int factor)
        {
            return new Vec2(X * factor, Y * factor);
        }

        public long LengthSquared()
        {
            long x = X;
            long y = Y;
            return x * x + y * y;
        }

        public Vec2 ClampedToArena()
        {
            int x = X;
            int y = Y;
            if (x < 0) x = 0;
            if (x > GameConfig.ArenaWidthCm - 1) x = GameConfig.ArenaWidthCm - 1;
            if (y < 0) y = 0;
            if (y > GameConfig.ArenaHeightCm - 1) y = GameConfig.ArenaHeightCm - 1;
            return new Vec2(x, y);
        }

        public static long DistanceSquared(Vec2 a, Vec2 b)
        {
            long dx = (long)a.X - b.X;
            long dy = (long)a.Y - b.Y;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Distance squared from point p to segment [a, b].
        /// Used for swept projectile collision: a fast projectile must not
        /// tunnel through a player between ticks. All integer arithmetic.
        /// </summary>
        public static long SegmentPointDistanceSquared(Vec2 a, Vec2 b, Vec2 p)
        {
            long abx = (long)b.X - a.X;
            long aby = (long)b.Y - a.Y;
            long apx = (long)p.X - a.X;
            long apy = (long)p.Y - a.Y;
            long abLenSq = abx * abx + aby * aby;
            if (abLenSq == 0)
            {
                return DistanceSquared(a, p);
            }
            // t in [0, 1000] (fixed-point 0..1) to stay in integers.
            long tNum = apx * abx + apy * aby;
            long t;
            if (tNum <= 0) t = 0;
            else if (tNum >= abLenSq) t = 1000;
            else t = tNum * 1000 / abLenSq;
            long cx = a.X + abx * t / 1000;
            long cy = a.Y + aby * t / 1000;
            long dx = (long)p.X - cx;
            long dy = (long)p.Y - cy;
            return dx * dx + dy * dy;
        }
    }
}

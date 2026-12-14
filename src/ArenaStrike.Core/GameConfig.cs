using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// Single source of truth for every gameplay constant.
    /// All values are integers. No float, no double, no TimeSpan here:
    /// the simulation must produce bit-identical results on Mono/IL2CPP
    /// (Unity) and on .NET 10 (server). Integer centimetres + integer ticks
    /// are the only units the simulation understands.
    /// </summary>
    public static class GameConfig
    {
        public const int ProtocolVersion = 1;

        // Simulation
        public const int TickRate = 30; // ticks per second
        public const int MaxPlayers = 16;
        public const int MaxProjectiles = 64;
        // Worst tick: MaxPlayers respawns (step 1) + MaxPlayers kills (step 2).
        public const int MaxEventsPerTick = 2 * MaxPlayers;

        // Arena, in centimetres. 4000 x 3000 cm = 40m x 30m.
        public const int ArenaWidthCm = 4000;
        public const int ArenaHeightCm = 3000;

        // Stances
        public const int StanceStand = 0;
        public const int StanceCrouch = 1;
        public const int StanceProne = 2;

        // Players
        public const int PlayerRadiusCm = 50;
        public const int CrouchRadiusCm = 40;
        public const int ProneRadiusCm = 28;
        public const int PlayerSpeedCmPerTick = 20; // 600 cm/s at 30 Hz
        public const int SprintSpeedCmPerTick = 28;
        public const int CrouchSpeedCmPerTick = 13;
        public const int ProneSpeedCmPerTick = 7;
        // Diagonal equivalents: integer approximations of speed / sqrt(2) so the
        // Euclidean diagonal speed matches the same gait's straight-line speed.
        public const int DiagonalSprintSpeedCmPerTick = 20;  // 28 / sqrt(2) ~= 19.8
        public const int DiagonalPlayerSpeedCmPerTick = 14;  // 20 / sqrt(2) ~= 14.1
        public const int DiagonalCrouchSpeedCmPerTick = 9;   // 13 / sqrt(2) ~= 9.2
        public const int DiagonalProneSpeedCmPerTick = 5;    // 7 / sqrt(2) ~= 4.9
        public const int MaxStamina = 100;
        public const int LeanOffsetCm = 35;
        public const int PlayerMaxHealth = 5;
        public const int FireCooldownTicks = 15; // 0.5 s
        public const int BurstCooldownTicks = 24;
        public const int RespawnDelayTicks = 150; // 5 s

        // Equipment & Ammo
        public const int WeaponRifle = 0;
        public const int WeaponBurst = 1;
        public const int MagazineSize = 12;
        public const int ReloadDurationTicks = 45; // 1.5 s

        // Projectiles
        public const int ProjectileRadiusCm = 12;
        public const int ProjectileSpeedCmPerTick = 50; // 1500 cm/s
        public const int DiagonalProjectileSpeedCmPerTick = 35; // 50 / sqrt(2) ~= 35.4
        public const int ProjectileLifeTicks = 120; // 4 s

        // Client prediction
        public const int InputHistorySize = 64;

        // Names
        public const int MinNameLength = 1;
        public const int MaxNameLength = 16;

        // Wire limits (bytes). Enforced by server before parsing.
        public const int MaxInputMessageBytes = 256;
        public const int MaxHelloMessageBytes = 256;
        public const int MaxSnapshotMessageBytes = 65536;

        // Match rules
        public const int MatchScoreLimit = 15;
        public const int MatchDurationTicks = TickRate * 180; // 3 minutes

        // Abuse limits
        public const int MaxInputsPerSecondPerPlayer = 60;

        // Symmetric tactical cover blocks (xMin, yMin, xMax, yMax in cm)
        public static readonly int[,] Obstacles = new int[,]
        {
            { 1100, 800, 1400, 1200 },
            { 2600, 800, 2900, 1200 },
            { 1100, 1800, 1400, 2200 },
            { 2600, 1800, 2900, 2200 }
        };

        public static bool PointHitsObstacle(int x, int y, int padCm)
        {
            int count = Obstacles.GetLength(0);
            for (int i = 0; i < count; i++)
            {
                if (x >= Obstacles[i, 0] - padCm && x <= Obstacles[i, 2] + padCm &&
                    y >= Obstacles[i, 1] - padCm && y <= Obstacles[i, 3] + padCm)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

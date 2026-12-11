using System;

namespace ArenaStrike.Core
{
    public enum BotRole
    {
        Aggressor = 0,
        Flanker = 1,
        Guardian = 2
    }

    /// <summary>
    /// Multi-agent deterministic integer-only tactical AI.
    /// Supports 3 distinct agent roles (Aggressor, Flanker, Guardian) so
    /// arena matches exhibit varied positioning, flanking, and evasion.
    /// </summary>
    public static class BotBrain
    {
        private const long DangerRangeSq = 600L * 600L;
        private const long FireRangeSq = 1800L * 1800L;
        private const int WallMarginCm = 250;

        public static BotRole GetRole(int botPlayerId)
        {
            int idx = botPlayerId % 3;
            if (idx < 0) idx += 3;
            return (BotRole)idx;
        }

        public static InputCommand Decide(GameState state, int botPlayerId)
        {
            int selfIdx = state.FindPlayer(botPlayerId);
            if (selfIdx < 0) return new InputCommand(state.Tick + 1, 0, 0, false);

            PlayerState self = state.Players[selfIdx];
            if (!self.Alive) return new InputCommand(state.Tick + 1, 0, 0, false);

            uint nextTick = state.Tick + 1;

            // Layer 1: Threat Avoidance (all agents evade incoming projectiles).
            if (TryComputeEvadeMove(state, self, out int evadeX, out int evadeY))
            {
                return new InputCommand(nextTick, evadeX, evadeY, false);
            }

            // Layer 2: Target Acquisition.
            int targetIdx = FindNearestEnemy(state, self);
            if (targetIdx < 0)
            {
                int px = self.X < GameConfig.ArenaWidthCm / 2 - 200 ? 1 : (self.X > GameConfig.ArenaWidthCm / 2 + 200 ? -1 : 0);
                int py = self.Y < GameConfig.ArenaHeightCm / 2 - 200 ? 1 : (self.Y > GameConfig.ArenaHeightCm / 2 + 200 ? -1 : 0);
                return new InputCommand(nextTick, px, py, false);
            }

            PlayerState target = state.Players[targetIdx];
            // Smart predictive lead: estimate target displacement during projectile flight (integer-only).
            int rawDx = target.X - self.X;
            int rawDy = target.Y - self.Y;
            int approxDist = (rawDx < 0 ? -rawDx : rawDx) + (rawDy < 0 ? -rawDy : rawDy);
            int leadTicks = approxDist / 120;
            if (leadTicks > 6) leadTicks = 6;
            int aimTargetX = target.X + target.FacingX * leadTicks * 12;
            int aimTargetY = target.Y + target.FacingY * leadTicks * 12;
            int dx = aimTargetX - self.X;
            int dy = aimTargetY - self.Y;
            long distSq = (long)dx * dx + (long)dy * dy;

            bool aligned = IsAlignedOnEightWayLane(dx, dy, GameConfig.PlayerRadiusCm + GameConfig.ProjectileRadiusCm + 20);
            bool clearLos = aligned && HasClearLineOfSight(self.X, self.Y, target.X, target.Y);
            bool shouldFire = clearLos && distSq <= FireRangeSq && self.FireCooldown == 0;

            BotRole role = GetRole(botPlayerId);
            int moveX = Sign(dx);
            int moveY = Sign(dy);

            if (role == BotRole.Flanker && !aligned)
            {
                // Flanker aims for a perpendicular offset (~400 cm) to approach from the side.
                int aimX = target.X + (-target.FacingY * 400);
                int aimY = target.Y + (target.FacingX * 400);
                moveX = Sign(aimX - self.X);
                moveY = Sign(aimY - self.Y);
            }
            else if (role == BotRole.Guardian)
            {
                // Guardian holds mid-range (450-750 cm) and retreats if enemy is too close.
                if (distSq < 450L * 450L)
                {
                    moveX = -Sign(dx);
                    moveY = -Sign(dy);
                }
                else if (aligned && distSq <= 750L * 750L)
                {
                    moveX = 0;
                    moveY = 0;
                }
            }
            else
            {
                // Aggressor closes in until comfortable firing distance.
                if (aligned && distSq < 320L * 320L)
                {
                    moveX = 0;
                    moveY = 0;
                }
            }

            // Keep inside arena wall margin when not firing.
            if (!shouldFire && WallClearanceScore(self.X + moveX * 100, self.Y + moveY * 100) < 0)
            {
                if (self.X < WallMarginCm) moveX = 1;
                else if (self.X > GameConfig.ArenaWidthCm - WallMarginCm) moveX = -1;
                if (self.Y < WallMarginCm) moveY = 1;
                else if (self.Y > GameConfig.ArenaHeightCm - WallMarginCm) moveY = -1;
            }

            // Steer around obstacles if the chosen step would collide with cover.
            if ((moveX != 0 || moveY != 0) &&
                GameConfig.PointHitsObstacle(self.X + moveX * 30, self.Y + moveY * 30, GameConfig.PlayerRadiusCm))
            {
                if (role == BotRole.Flanker &&
                    TryComputeCornerDetour(self.X, self.Y, moveX, moveY, aligned, target.X, target.Y, out int detourX, out int detourY))
                {
                    moveX = detourX;
                    moveY = detourY;
                }
                else
                {
                    SteerAroundObstacle(self.X, self.Y, ref moveX, ref moveY);
                }
            }

            bool needReload = self.Ammo <= 0 && self.ReloadTicks == 0;
            bool shouldSprint = !shouldFire && !needReload && distSq > 900L * 900L && self.Stamina > 20;
            int stance = shouldSprint
                ? GameConfig.StanceStand
                : (distSq <= 650L * 650L ? GameConfig.StanceCrouch : GameConfig.StanceStand);
            int lean = 0;
            if (!shouldSprint && aligned && GameConfig.PointHitsObstacle(self.X + self.FacingX * 80, self.Y + self.FacingY * 80, 30))
            {
                lean = (botPlayerId % 2 == 0) ? 1 : -1;
            }
            int weapon = (role == BotRole.Aggressor && distSq < 550L * 550L)
                ? GameConfig.WeaponBurst
                : GameConfig.WeaponRifle;

            return new InputCommand(nextTick, moveX, moveY, shouldFire, stance, lean, shouldSprint, needReload, weapon);
        }

        private static bool TryComputeEvadeMove(GameState state, PlayerState self, out int moveX, out int moveY)
        {
            moveX = 0;
            moveY = 0;
            long closestThreatSq = DangerRangeSq;
            bool found = false;
            Vec2 selfPos = self.Position();

            for (int i = 0; i < state.ProjectileCount; i++)
            {
                ProjectileState pr = state.Projectiles[i];
                if (pr.OwnerId == self.Id) continue;

                long toSelfX = (long)self.X - pr.X;
                long toSelfY = (long)self.Y - pr.Y;
                long dot = toSelfX * pr.VelX + toSelfY * pr.VelY;
                if (dot <= 0) continue;

                long distSq = Vec2.DistanceSquared(selfPos, pr.Position());
                if (distSq >= closestThreatSq) continue;

                Vec2 future = new Vec2(pr.X + pr.VelX * 12, pr.Y + pr.VelY * 12);
                long passSq = Vec2.SegmentPointDistanceSquared(pr.Position(), future, selfPos);
                long hitThreshold = (long)(GameConfig.PlayerRadiusCm + GameConfig.ProjectileRadiusCm + 45);
                if (passSq > hitThreshold * hitThreshold) continue;

                closestThreatSq = distSq;
                found = true;

                int ax = Sign(-pr.VelY);
                int ay = Sign(pr.VelX);
                int bx = -ax;
                int by = -ay;

                int scoreA = WallClearanceScore(self.X + ax * 100, self.Y + ay * 100);
                int scoreB = WallClearanceScore(self.X + bx * 100, self.Y + by * 100);
                if (scoreA >= scoreB)
                {
                    moveX = ax;
                    moveY = ay;
                }
                else
                {
                    moveX = bx;
                    moveY = by;
                }
            }

            return found;
        }

        private static int FindNearestEnemy(GameState state, PlayerState self)
        {
            int bestIdx = -1;
            long bestDistSq = long.MaxValue;
            Vec2 selfPos = self.Position();

            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState other = state.Players[i];
                if (other.Id == self.Id || !other.Alive) continue;
                long d2 = Vec2.DistanceSquared(selfPos, other.Position());
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private static bool IsAlignedOnEightWayLane(int dx, int dy, int corridorCm)
        {
            int adx = dx < 0 ? -dx : dx;
            int ady = dy < 0 ? -dy : dy;
            if (adx <= corridorCm || ady <= corridorCm) return true;
            int diagDiff = adx - ady;
            if (diagDiff < 0) diagDiff = -diagDiff;
            return diagDiff <= corridorCm;
        }

        private static bool TryComputeCornerDetour(
            int x, int y, int moveX, int moveY, bool aligned, int targetX, int targetY,
            out int detourX, out int detourY)
        {
            detourX = 0;
            detourY = 0;
            int obstacleIdx = GameConfig.FindBlockingObstacle(x + moveX * 30, y + moveY * 30, GameConfig.PlayerRadiusCm);
            if (obstacleIdx < 0) return false;

            int oxMin = GameConfig.Obstacles[obstacleIdx, 0];
            int oyMin = GameConfig.Obstacles[obstacleIdx, 1];
            int oxMax = GameConfig.Obstacles[obstacleIdx, 2];
            int oyMax = GameConfig.Obstacles[obstacleIdx, 3];
            int pad = GameConfig.PlayerRadiusCm;
            int cy = (oyMin + oyMax) / 2;

            bool inXShadow = x >= oxMin - pad && x <= oxMax + pad;
            bool inYShadow = y >= oyMin - pad && y <= oyMax + pad;
            bool targetBeyondX = targetX < oxMin || targetX > oxMax;
            bool targetBeyondY = targetY < oyMin || targetY > oyMax;

            int exitX = (x - (oxMin - pad)) <= ((oxMax + pad) - x) ? -1 : 1;
            int exitY = (y - (oyMin - pad)) <= ((oyMax + pad) - y) ? -1 : 1;

            int slideX;
            int slideY;
            if (inXShadow && !inYShadow)
            {
                // Above or below the bunker inside its x-shadow. For diagonal
                // targets keep the desired x push; otherwise commit to the
                // nearer shadow edge so the aim-lane wobble cannot reverse us.
                slideX = targetBeyondX && !aligned && moveX != 0 ? moveX : exitX;
                slideY = 0;
            }
            else if (inYShadow && !inXShadow)
            {
                // Beside the bunker with x already clear. Slide along y toward
                // the face on the target's side (stable for the whole approach
                // so the slide direction never wobbles).
                slideX = 0;
                slideY = targetBeyondX
                    ? (targetY <= cy ? -1 : 1)
                    : (moveY != 0 ? moveY : exitY);
            }
            else
            {
                // Diagonal corner region (outside both shadows): push along
                // the axis that still leads toward the target's far side.
                if (targetBeyondX)
                {
                    slideX = moveX != 0 ? moveX : exitX;
                    slideY = 0;
                }
                else
                {
                    slideX = 0;
                    slideY = moveY != 0 ? moveY : exitY;
                }
            }

            if (slideX == 0 && slideY == 0) return false;
            if (!GameConfig.PointHitsObstacle(x + slideX * 30, y + slideY * 30, GameConfig.PlayerRadiusCm))
            {
                detourX = slideX;
                detourY = slideY;
                return true;
            }
            return false;
        }

        private static int WallClearanceScore(int x, int y)
        {
            int left = x;
            int right = GameConfig.ArenaWidthCm - x;
            int bottom = y;
            int top = GameConfig.ArenaHeightCm - y;
            int minX = left < right ? left : right;
            int minY = bottom < top ? bottom : top;
            int minAll = minX < minY ? minX : minY;
            return minAll < WallMarginCm ? minAll - WallMarginCm : minAll;
        }

        private static void SteerAroundObstacle(int x, int y, ref int moveX, ref int moveY)
        {
            int ox = moveX;
            int oy = moveY;
            if (ox != 0 && !GameConfig.PointHitsObstacle(x + ox * 30, y, GameConfig.PlayerRadiusCm))
            {
                moveY = 0;
                return;
            }
            if (oy != 0 && !GameConfig.PointHitsObstacle(x, y + oy * 30, GameConfig.PlayerRadiusCm))
            {
                moveX = 0;
                return;
            }
            // Perpendicular slide
            int px = -oy != 0 ? -oy : 1;
            int py = ox != 0 ? ox : 1;
            if (!GameConfig.PointHitsObstacle(x + px * 30, y + py * 30, GameConfig.PlayerRadiusCm))
            {
                moveX = px;
                moveY = py;
                return;
            }
            moveX = -px;
            moveY = -py;
        }

        private static bool HasClearLineOfSight(int x0, int y0, int x1, int y1)
        {
            const int steps = 8;
            for (int s = 1; s < steps; s++)
            {
                int sx = x0 + (x1 - x0) * s / steps;
                int sy = y0 + (y1 - y0) * s / steps;
                if (GameConfig.PointHitsObstacle(sx, sy, GameConfig.ProjectileRadiusCm))
                {
                    return false;
                }
            }
            return true;
        }

        private static int Sign(int v)
        {
            if (v > 0) return 1;
            if (v < 0) return -1;
            return 0;
        }
    }
}

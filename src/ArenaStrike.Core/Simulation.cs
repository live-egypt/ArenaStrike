using System;

namespace ArenaStrike.Core
{
    /// <summary>
    /// The only place gameplay outcomes are decided. Deterministic:
    /// same state + same inputs + same call order = same next state,
    /// on every runtime. No Random, no DateTime, no float, no Dictionary
    /// iteration, no environment access.
    ///
    /// Spawn positions are a pure function of (playerId, tick, attempt)
    /// so that prediction replay after a snapshot reproduces respawns
    /// without needing the server's RNG state (which is never sent).
    /// </summary>
    public static class Simulation
    {
        public static void Reset(GameState state)
        {
            state.Tick = 0;
            state.PlayerCount = 0;
            state.ProjectileCount = 0;
            state.EventCount = 0;
            state.NextPlayerId = 1;
            state.NextProjectileId = 1;
        }

        public static bool TryAddPlayer(GameState state, out int playerId)
        {
            playerId = 0;
            if (state.PlayerCount >= GameConfig.MaxPlayers) return false;
            playerId = state.NextPlayerId;
            Vec2 spawn = default(Vec2);
            bool hasSafeSpawn = false;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vec2 candidate = SpawnPosition(playerId, state.Tick, attempt);
                if (!IsSafeSpawnCandidate(state, candidate, -1)) continue;
                spawn = candidate;
                hasSafeSpawn = true;
                break;
            }
            if (!hasSafeSpawn && !TryFindSafeSpawn(state, -1, out spawn))
            {
                playerId = 0;
                return false;
            }
            int idx = state.PlayerCount;
            state.NextPlayerId++;
            state.PlayerCount++;
            state.Players[idx] = new PlayerState
            {
                Id = playerId,
                X = spawn.X,
                Y = spawn.Y,
                Health = GameConfig.PlayerMaxHealth,
                Alive = true,
                RespawnTick = 0,
                FireCooldown = 0,
                FacingX = 1,
                FacingY = 0,
                Kills = 0,
                Deaths = 0,
                Stance = GameConfig.StanceStand,
                Lean = 0,
                Stamina = GameConfig.MaxStamina,
                Ammo = GameConfig.MagazineSize,
                ReloadTicks = 0,
                Weapon = GameConfig.WeaponRifle,
            };
            return true;
        }

        public static void RemovePlayer(GameState state, int playerId)
        {
            int idx = state.FindPlayer(playerId);
            if (idx < 0) return;
            // Remove projectiles owned by this player (compact, swap-remove).
            int j = 0;
            while (j < state.ProjectileCount)
            {
                if (state.Projectiles[j].OwnerId == playerId)
                {
                    state.ProjectileCount--;
                    state.Projectiles[j] = state.Projectiles[state.ProjectileCount];
                }
                else
                {
                    j++;
                }
            }
            state.PlayerCount--;
            if (idx < state.PlayerCount)
            {
                state.Players[idx] = state.Players[state.PlayerCount];
            }
        }

        /// <summary>
        /// Advance one tick. inputs[i] belongs to player inputPlayerIds[i].
        /// A player with no input in this tick stands still and does not fire.
        /// </summary>
        public static void Step(GameState state, InputCommand[] inputs, int[] inputPlayerIds, int inputCount)
        {
            state.EventCount = 0;
            state.Tick++;

            // 1. Players: respawn, move, fire.
            for (int i = 0; i < state.PlayerCount; i++)
            {
                PlayerState p = state.Players[i];
                if (!p.Alive)
                {
                    if (state.Tick >= p.RespawnTick)
                    {
                        Vec2 spawn = default(Vec2);
                        bool hasSafeSpawn = false;
                        for (int attempt = 0; attempt < 8; attempt++)
                        {
                            Vec2 candidate = SpawnPosition(p.Id, state.Tick, attempt);
                            if (!IsSafeSpawnCandidate(state, candidate, i)) continue;
                            spawn = candidate;
                            hasSafeSpawn = true;
                            break;
                        }
                        if (!hasSafeSpawn && !TryFindSafeSpawn(state, i, out spawn))
                        {
                            state.Players[i] = p;
                            continue;
                        }
                        p.X = spawn.X;
                        p.Y = spawn.Y;
                        p.Health = GameConfig.PlayerMaxHealth;
                        p.Alive = true;
                        p.FireCooldown = 0;
                        p.FacingX = 1;
                        p.FacingY = 0;
                        p.Stance = GameConfig.StanceStand;
                        p.Lean = 0;
                        p.Stamina = GameConfig.MaxStamina;
                        p.Ammo = GameConfig.MagazineSize;
                        p.ReloadTicks = 0;
                        Emit(state, new GameEvent(GameEvent.Respawn, p.Id, 0, state.Tick));
                    }
                    state.Players[i] = p;
                    continue;
                }
                if (p.FireCooldown > 0) p.FireCooldown--;

                InputCommand input = FindInput(inputs, inputPlayerIds, inputCount, p.Id);
                int mx = ClampMove(input.MoveX);
                int my = ClampMove(input.MoveY);
                if (mx != 0 || my != 0)
                {
                    p.FacingX = mx;
                    p.FacingY = my;
                }

                p.Stance = input.Stance < 0 ? 0 : (input.Stance > GameConfig.StanceProne ? GameConfig.StanceProne : input.Stance);
                p.Lean = input.Lean < -1 ? -1 : (input.Lean > 1 ? 1 : input.Lean);
                p.Weapon = input.Weapon == GameConfig.WeaponBurst ? GameConfig.WeaponBurst : GameConfig.WeaponRifle;

                bool isMoving = mx != 0 || my != 0;
                bool isSprinting = input.Sprint && p.Stance == GameConfig.StanceStand && isMoving && p.Stamina > 0;
                if (isSprinting)
                {
                    p.Stamina = p.Stamina >= 2 ? p.Stamina - 2 : 0;
                    p.Lean = 0;
                }
                else if (p.Stamina < GameConfig.MaxStamina)
                {
                    p.Stamina += 1;
                }

                int stepSpeed = GetStepSpeed(p.Stance, isSprinting, mx != 0 && my != 0);
                int bodyRadius = GetStanceRadius(p.Stance);
                int nextX = p.X + mx * stepSpeed;
                int nextY = p.Y + my * stepSpeed;
                Vec2 clampedX = new Vec2(nextX, p.Y).ClampedToArena();
                if (!GameConfig.PointHitsObstacle(clampedX.X, clampedX.Y, bodyRadius))
                {
                    p.X = clampedX.X;
                }
                Vec2 clampedY = new Vec2(p.X, nextY).ClampedToArena();
                if (!GameConfig.PointHitsObstacle(clampedY.X, clampedY.Y, bodyRadius))
                {
                    p.Y = clampedY.Y;
                }

                if (p.ReloadTicks > 0)
                {
                    p.ReloadTicks--;
                    if (p.ReloadTicks == 0)
                    {
                        p.Ammo = GameConfig.MagazineSize;
                    }
                }
                else if ((input.Reload && p.Ammo < GameConfig.MagazineSize) || (input.Fire && p.Ammo <= 0))
                {
                    p.ReloadTicks = GameConfig.ReloadDurationTicks;
                }

                if (input.Fire && !isSprinting && p.ReloadTicks == 0 && p.Ammo > 0 && p.FireCooldown == 0 && state.ProjectileCount < GameConfig.MaxProjectiles)
                {
                    int lateralX = -p.FacingY * p.Lean * GameConfig.LeanOffsetCm;
                    int lateralY = p.FacingX * p.Lean * GameConfig.LeanOffsetCm;
                    int muzzleX = p.X + lateralX + p.FacingX * (bodyRadius + GameConfig.ProjectileRadiusCm + 2);
                    int muzzleY = p.Y + lateralY + p.FacingY * (bodyRadius + GameConfig.ProjectileRadiusCm + 2);
                    int projSpeed = (p.FacingX != 0 && p.FacingY != 0) ? 35 : GameConfig.ProjectileSpeedCmPerTick;

                    if (p.Weapon == GameConfig.WeaponBurst)
                    {
                        int pellets = p.Ammo >= 3 ? 3 : p.Ammo;
                        for (int k = 0; k < pellets && state.ProjectileCount < GameConfig.MaxProjectiles; k++)
                        {
                            int spread = k == 0 ? 0 : (k == 1 ? 8 : -8);
                            int vx = p.FacingX * projSpeed + (-p.FacingY * spread);
                            int vy = p.FacingY * projSpeed + (p.FacingX * spread);
                            SpawnProjectile(state, p.Id, muzzleX, muzzleY, vx, vy);
                            p.Ammo--;
                        }
                        p.FireCooldown = GameConfig.BurstCooldownTicks;
                    }
                    else
                    {
                        SpawnProjectile(state, p.Id, muzzleX, muzzleY, p.FacingX * projSpeed, p.FacingY * projSpeed);
                        p.Ammo--;
                        p.FireCooldown = GameConfig.FireCooldownTicks;
                    }
                }
                state.Players[i] = p;
            }

            // 2. Projectiles: move, swept hit test, expire.
            int pi = 0;
            while (pi < state.ProjectileCount)
            {
                ProjectileState pr = state.Projectiles[pi];
                Vec2 prev = pr.Position();
                pr.X += pr.VelX;
                pr.Y += pr.VelY;
                pr.LifeTicks--;
                bool consumed = false;
                if (pr.LifeTicks <= 0 || pr.X < 0 || pr.X > GameConfig.ArenaWidthCm || pr.Y < 0 || pr.Y > GameConfig.ArenaHeightCm || GameConfig.PointHitsObstacle(pr.X, pr.Y, GameConfig.ProjectileRadiusCm) || GameConfig.PointHitsObstacle((prev.X + pr.X) / 2, (prev.Y + pr.Y) / 2, GameConfig.ProjectileRadiusCm))
                {
                    consumed = true;
                }
                else
                {
                    for (int qi = 0; qi < state.PlayerCount; qi++)
                    {
                        PlayerState target = state.Players[qi];
                        if (!target.Alive) continue;
                        if (target.Id == pr.OwnerId) continue;
                        long hitRadius = (long)GetStanceRadius(target.Stance) + GameConfig.ProjectileRadiusCm;
                        long hitRadiusSq = hitRadius * hitRadius;
                        long d2 = Vec2.SegmentPointDistanceSquared(prev, pr.Position(), target.Position());
                        if (d2 <= hitRadiusSq)
                        {
                            target.Health -= 1;
                            if (target.Health <= 0)
                            {
                                target.Alive = false;
                                target.RespawnTick = state.Tick + (uint)GameConfig.RespawnDelayTicks;
                                target.Deaths += 1;
                                int ownerIdx = state.FindPlayer(pr.OwnerId);
                                if (ownerIdx >= 0)
                                {
                                    PlayerState owner = state.Players[ownerIdx];
                                    owner.Kills += 1;
                                    state.Players[ownerIdx] = owner;
                                }
                                Emit(state, new GameEvent(GameEvent.Kill, target.Id, pr.OwnerId, state.Tick));
                            }
                            state.Players[qi] = target;
                            consumed = true;
                            break;
                        }
                    }
                }
                if (consumed)
                {
                    state.ProjectileCount--;
                    if (pi < state.ProjectileCount)
                    {
                        state.Projectiles[pi] = state.Projectiles[state.ProjectileCount];
                    }
                    // Do not advance pi: the swapped-in projectile still needs this tick.
                }
                else
                {
                    state.Projectiles[pi] = pr;
                    pi++;
                }
            }

            // 3. Match reset when any player reaches MatchScoreLimit.
            bool roundWon = false;
            for (int i = 0; i < state.PlayerCount; i++)
            {
                if (state.Players[i].Kills >= GameConfig.MatchScoreLimit)
                {
                    roundWon = true;
                    break;
                }
            }
            if (roundWon)
            {
                // Preflight every reset position before mutating any player or
                // clearing projectiles. Reset positions are checked against the
                // placements already planned for this round, not stale positions.
                Vec2[] resetSpawns = new Vec2[GameConfig.MaxPlayers];
                int plannedCount = 0;
                for (int i = 0; i < state.PlayerCount; i++)
                {
                    PlayerState p = state.Players[i];
                    Vec2 resetPos = default(Vec2);
                    bool hasSafeReset = false;
                    for (int attempt = 0; attempt < 8; attempt++)
                    {
                        Vec2 candidate = SpawnPosition(p.Id, state.Tick, i + attempt);
                        if (!IsSafeSpawnCandidateAgainstPlacements(candidate, resetSpawns, plannedCount)) continue;
                        resetPos = candidate;
                        hasSafeReset = true;
                        break;
                    }
                    if (!hasSafeReset && !TryFindSafeSpawnAgainstPlacements(resetSpawns, plannedCount, out resetPos))
                        return;

                    resetSpawns[plannedCount] = resetPos;
                    plannedCount++;
                }

                // All positions are known to be legal and mutually separated.
                state.ProjectileCount = 0;
                for (int i = 0; i < state.PlayerCount; i++)
                {
                    PlayerState p = state.Players[i];
                    Vec2 resetPos = resetSpawns[i];
                    p.X = resetPos.X;
                    p.Y = resetPos.Y;
                    p.Health = GameConfig.PlayerMaxHealth;
                    p.Alive = true;
                    p.Kills = 0;
                    p.Deaths = 0;
                    p.FireCooldown = 0;
                    p.RespawnTick = 0;
                    p.Stance = GameConfig.StanceStand;
                    p.Lean = 0;
                    p.Stamina = GameConfig.MaxStamina;
                    p.Ammo = GameConfig.MagazineSize;
                    p.ReloadTicks = 0;
                    state.Players[i] = p;
                }
            }
        }

        private static bool IsSafeSpawnCandidateAgainstPlacements(Vec2 candidate, Vec2[] placements, int placementCount)
        {
            if (GameConfig.PointHitsObstacle(candidate.X, candidate.Y, GameConfig.PlayerRadiusCm))
                return false;

            const long minimumDistanceSquared = (long)300 * 300;
            for (int i = 0; i < placementCount; i++)
            {
                if (Vec2.DistanceSquared(candidate, placements[i]) < minimumDistanceSquared)
                    return false;
            }
            return true;
        }

        private static bool TryFindSafeSpawnAgainstPlacements(Vec2[] placements, int placementCount, out Vec2 point)
        {
            const int searchStepCm = 10;
            point = default(Vec2);
            for (int y = GameConfig.PlayerRadiusCm; y < GameConfig.ArenaHeightCm - GameConfig.PlayerRadiusCm; y += searchStepCm)
            {
                for (int x = GameConfig.PlayerRadiusCm; x < GameConfig.ArenaWidthCm - GameConfig.PlayerRadiusCm; x += searchStepCm)
                {
                    Vec2 candidate = new Vec2(x, y);
                    if (!IsSafeSpawnCandidateAgainstPlacements(candidate, placements, placementCount)) continue;
                    point = candidate;
                    return true;
                }
            }
            return false;
        }

        private static bool IsSafeSpawnCandidate(GameState state, Vec2 candidate, int excludedPlayerIndex)
        {
            if (GameConfig.PointHitsObstacle(candidate.X, candidate.Y, GameConfig.PlayerRadiusCm))
                return false;

            const long minimumDistanceSquared = (long)300 * 300;
            for (int i = 0; i < state.PlayerCount; i++)
            {
                if (i == excludedPlayerIndex || !state.Players[i].Alive) continue;
                if (Vec2.DistanceSquared(candidate, state.Players[i].Position()) < minimumDistanceSquared)
                    return false;
            }
            return true;
        }

        private static bool TryFindSafeSpawn(GameState state, int excludedPlayerIndex, out Vec2 point)
        {
            const int searchStepCm = 10;
            point = default(Vec2);
            for (int y = GameConfig.PlayerRadiusCm; y < GameConfig.ArenaHeightCm - GameConfig.PlayerRadiusCm; y += searchStepCm)
            {
                for (int x = GameConfig.PlayerRadiusCm; x < GameConfig.ArenaWidthCm - GameConfig.PlayerRadiusCm; x += searchStepCm)
                {
                    Vec2 candidate = new Vec2(x, y);
                    if (!IsSafeSpawnCandidate(state, candidate, excludedPlayerIndex)) continue;
                    point = candidate;
                    return true;
                }
            }
            return false;
        }

        public static bool TryFindFirstUnobstructedArenaPoint(out Vec2 point)
        {
            const int searchStepCm = 10;
            point = default(Vec2);
            for (int y = GameConfig.PlayerRadiusCm; y < GameConfig.ArenaHeightCm - GameConfig.PlayerRadiusCm; y += searchStepCm)
            {
                for (int x = GameConfig.PlayerRadiusCm; x < GameConfig.ArenaWidthCm - GameConfig.PlayerRadiusCm; x += searchStepCm)
                {
                    if (!GameConfig.PointHitsObstacle(x, y, GameConfig.PlayerRadiusCm))
                    {
                        point = new Vec2(x, y);
                        return true;
                    }
                }
            }
            return false;
        }

        public static Vec2 SpawnPosition(int playerId, uint tick, int attempt)
        {
            // Integer hash, no Random. Same inputs -> same position, everywhere.
            uint h = (uint)(playerId * 2654435761u);
            h ^= tick * 40503u;
            h ^= (uint)(attempt * 97 + 13);
            h ^= h >> 16;
            h *= 2246822519u;
            h ^= h >> 13;
            uint h2 = h ^ 0x9E3779B9u;
            h2 ^= h2 >> 15;
            h2 *= 2246822519u;
            h2 ^= h2 >> 13;
            int usableW = GameConfig.ArenaWidthCm - 400;
            int usableH = GameConfig.ArenaHeightCm - 400;
            int x = 200 + (int)(h % (uint)usableW);
            int y = 200 + (int)(h2 % (uint)usableH);
            return new Vec2(x, y);
        }

        private static void Emit(GameState state, GameEvent ev)
        {
            if (state.EventCount >= GameConfig.MaxEventsPerTick) return;
            state.Events[state.EventCount] = ev;
            state.EventCount++;
        }

        private static InputCommand FindInput(InputCommand[] inputs, int[] inputPlayerIds, int inputCount, int playerId)
        {
            if (inputs == null || inputPlayerIds == null) return default(InputCommand);
            int n = inputCount;
            if (n > inputs.Length) n = inputs.Length;
            if (n > inputPlayerIds.Length) n = inputPlayerIds.Length;
            for (int i = 0; i < n; i++)
            {
                if (inputPlayerIds[i] == playerId) return inputs[i];
            }
            return default(InputCommand);
        }

        public static int GetStanceRadius(int stance)
        {
            if (stance == GameConfig.StanceCrouch) return GameConfig.CrouchRadiusCm;
            if (stance == GameConfig.StanceProne) return GameConfig.ProneRadiusCm;
            return GameConfig.PlayerRadiusCm;
        }

        private static int GetStepSpeed(int stance, bool sprinting, bool diagonal)
        {
            if (sprinting) return diagonal ? 20 : GameConfig.SprintSpeedCmPerTick;
            if (stance == GameConfig.StanceCrouch) return diagonal ? 9 : GameConfig.CrouchSpeedCmPerTick;
            if (stance == GameConfig.StanceProne) return diagonal ? 5 : GameConfig.ProneSpeedCmPerTick;
            return diagonal ? 14 : GameConfig.PlayerSpeedCmPerTick;
        }

        private static void SpawnProjectile(GameState state, int ownerId, int x, int y, int vx, int vy)
        {
            int pid = state.NextProjectileId;
            state.NextProjectileId++;
            state.Projectiles[state.ProjectileCount] = new ProjectileState
            {
                Id = pid,
                OwnerId = ownerId,
                X = x,
                Y = y,
                VelX = vx,
                VelY = vy,
                LifeTicks = GameConfig.ProjectileLifeTicks,
            };
            state.ProjectileCount++;
        }

        private static int ClampMove(int v)
        {
            if (v < -1) return -1;
            if (v > 1) return 1;
            return v;
        }
    }
}

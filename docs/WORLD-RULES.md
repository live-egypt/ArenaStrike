# World Rules & Laws — ArenaStrike

This document defines the enforceable physical, combat, environmental, and authority laws governing the **ArenaStrike** world. Rules are backed by `ArenaStrike.Core` constants. `WorldRulesTests.cs` verifies the config-level laws (obstacle bounds and stance speed/hitbox trade-offs); the spawn/respawn/match-reset placement laws are enforced by `Simulation` and their dedicated regression coverage is tracked in `docs/IMPROVEMENT_ROADMAP.md`.

---

## 1. Spatial & Environmental Separation Laws
1. **Combat Arena Bounds:** All authoritative gameplay occurs strictly inside `[0 .. 4000 cm] × [0 .. 3000 cm]` (`40m × 30m`). No player may leave these bounds.
2. **Tactical Cover Law (`GameConfig.Obstacles`):** The 4 cover bunkers inside the arena are solid, impassable AABBs. Players cannot walk through them, projectiles are consumed on impact (including swept midpoint checks), and neither initial spawns, respawns, nor match resets may place a player inside an obstacle.
3. **Perimeter World Isolation (`WorldAmbientLife`):** Multi-story buildings, city asphalt roads, patrolling/parked cars and motorcycles, spectator NPCs, dogs, trees, and overhead birds must remain **outside** the `[0..40m, 0..30m]` combat perimeter (or high overhead for birds) and **must never** affect deterministic `Simulation` state.

---

## 2. Physics, Stance & Fairness Laws
1. **Integer Determinism:** All world coordinates use integer centimetres (`int`/`long`), and all time uses integer ticks at `30 Hz`. Floating-point arithmetic is forbidden inside `ArenaStrike.Core`.
2. **Stance Hierarchy (`Speed` & `Hitbox` Trade-off):**
   - **Sprint** (Stand + moving + Stamina > 0): `28 cm/tick` (`20` diagonal), drains `2` stamina/tick, disables firing and leaning.
   - **Stand:** `20 cm/tick` (`14` diagonal), hitbox radius `50 cm`.
   - **Crouch:** `13 cm/tick` (`9` diagonal), hitbox radius `40 cm`.
   - **Prone:** `7 cm/tick` (`5` diagonal), hitbox radius `28 cm`.
3. **Diagonal Fairness:** Diagonal speeds are scaled by $\approx 1/\sqrt{2}$ in integers so diagonal movement and projectiles never exceed axial speed.

---

## 3. Combat, Equipment & Match Laws
1. **Lean & Line-of-Sight:** Leaning (`-1` Left / `+1` Right) shifts the firing muzzle laterally by `35 cm` perpendicular to facing direction, allowing cover peeks without wall-clipping.
2. **Magazine & Reload:** Every weapon holds `12` rounds (`MagazineSize`). Firing with `0` ammo or pressing Reload triggers a `45-tick` (`1.5s`) reload lock during which firing is disabled.
3. **Respawn & Round Reset:** Eliminated players respawn after `150 ticks` (`5s`) at a deterministic position clear of obstacles and at least `300 cm` from alive opponents when possible. When any player reaches `15` kills (`MatchScoreLimit`), the round resets scores, health, and positions for all players cleanly.

---

## 4. Authority & AI Equality Laws
1. **Server Authority:** Clients transmit intent (`InputCommand`) only; the server computes all movement, hits, deaths, and scores.
2. **Equal AI Citizenship (`BotBrain`):** AI agents (`Aggressor`, `Flanker`, `Guardian`) emit standard `InputCommand`s, obey stamina, cooldowns, ammo, and obstacles (`HasClearLineOfSight`), and automatically yield slots to joining human players.

# Phase Log — 2026-12-16: Fail-Closed Spawn Fallback

## Finding

Review of PR #47 (head `6988034fb4ad6240036d67ebd9584f34891bba13`) found that `FirstUnobstructedArenaPoint()` returned `(200, 200)` when its search found no free location. That fallback could itself be inside an obstacle. The existing dense-obstacle test retained a central free region and therefore did not cover a fully obstructed arena.

## Changes

- Replaced the unsafe value-returning fallback with `TryFindFirstUnobstructedArenaPoint(out Vec2)`; it reports failure instead of fabricating a position.
- `TryAddPlayer` now determines a safe spawn before incrementing `NextPlayerId` or `PlayerCount`. If no safe point exists, it returns false with no player-slot or ID mutation.
- Respawn remains dead and retries on a later tick when the arena has no safe spawn.
- Match reset is deferred before clearing projectiles or moving players if no safe spawn exists anywhere in the arena.
- Fallback search uses deterministic integer coordinates only. No Unity APIs, floats, random generator, wall clock, or new dependency added.

## Tests Added

- Fully obstructed arena: safe-point search returns false and TryAddPlayer fails without mutating player count or next ID.
- Respawn in a fully obstructed arena: player remains dead, position/health unchanged, and no respawn event is emitted.
- Match reset in a fully obstructed arena: players are not teleported into obstacles and the score-limit state remains intact.
- Existing dense-obstacle fallback test now asserts the explicit TryFind success contract.

## Files

- `src/ArenaStrike.Core/Simulation.cs`
- `tests/ArenaStrike.Tests/SpawnBoundaryTests.cs`
- `docs/PHASE_LOG_2026-12-16_SPAWN_FAIL_CLOSED.md`
- `docs/IMPROVEMENT_ROADMAP.md`

## Validation

- Implementation commits: `9a2cf3d37f9708fdf39e7b0d2ae5004cf6e01c0d`, `056aa77175c11285eec991168cc476fdea2a22f2`, `45efe06ad000052ba4cd9f9f09c409a826bd8cae`.
- .NET build/tests and deterministic replay: **PENDING** exact-head CI.
- Cross-runtime .NET/Unity/IL2CPP state-hash parity: **NOT RUN**.
- Human Core/gameplay specialist review: **NOT RECORDED**.
- No merge, release, deployment, or main-branch change.

## Risks / Follow-up

- The fallback scan is deterministic and bounded to 10 cm steps. It may conservatively fail to discover an extremely narrow free region; this fails closed rather than placing a player in an obstacle. The current ArenaStrike obstacle layout is much larger than this resolution. A future map editor must validate that at least one legal player-radius spawn region exists before publishing a map.
- The caller must handle `TryAddPlayer == false` as capacity/unavailable-spawn rejection. Existing server join handling already treats a failed add as rejection; confirm that behavior on the stacked PR.
- PR #53 is stacked on PR #47 and remains Draft pending exact-head CI and specialist review.


## Follow-up finding — 2026-12-16: crowding must also fail closed

### Finding
The first fail-closed revision marked any unobstructed hashed candidate as usable before checking the 300 cm player-separation rule. When all eight candidates were unobstructed but crowded, join/respawn could still select the last crowded point. The obstacle-only fallback had the same missing separation condition.

### Corrective change
- Apply one shared safe-spawn predicate: obstacle clearance plus at least 300 cm from every other living player.
- Apply the predicate to all eight deterministic hashed candidates and the deterministic fallback scan.
- Join remains transactional: when no fully safe point exists, return false without incrementing PlayerId or PlayerCount.
- Respawn remains dead and retries on a later tick when no fully safe point exists.
- Add deterministic regression tests that put eight living players exactly on the eight unobstructed hashed candidates, separately covering join and respawn.

### Validation
- Exact-head CI: **PENDING**.
- Deterministic replay / cross-runtime state hashes: **NOT RUN**.
- Core/gameplay specialist review: **NOT RECORDED**.
- No merge, release, deployment, or main-branch modification.


## Match-reset separation correction — 2026-12-16

### Finding
The round-reset path still selected positions using obstacle clearance only. It could place multiple players on the same fallback point or within the 300 cm separation boundary. The crowded-respawn regression test also seeded players at tick N-1 while calculating their candidate positions at N-1, although respawn executes after the simulation increments to N.

### Corrective change
- Round reset now preflights a complete placement set in stable player-array order.
- Each planned position must pass obstacle clearance and remain at least 300 cm from every previously planned reset position.
- The deterministic fallback grid uses the same predicate.
- If any player cannot be assigned a legal separated point, the reset returns before clearing projectiles or mutating player positions, scores, or life state.
- The reset scratch array is allocated only on the round-won path, not on ordinary simulation ticks.
- Corrected the respawn test fixture so its eight crowded candidates are calculated for the exact tick on which respawn is evaluated.

### Regression coverage
- Added a full-capacity round-reset test asserting every player is alive, outside obstacles, has its score reset, and is at least 300 cm from every other player.
- Retained the fully obstructed round-reset test to assert fail-closed behavior without teleporting players or clearing the score-limit condition.
- Retained join/respawn crowding tests and aligned the respawn fixture's candidate tick with the Step tick.

### Validation status at implementation
- Source and tests were written to PR #53 branch only.
- Exact-head .NET Release build/tests: PENDING.
- Repository verifier and real protocol smoke: PENDING.
- Deterministic replay / .NET-to-Unity IL2CPP state-hash parity: NOT RUN.
- Unity EditMode/PlayMode and Android/iOS device validation: BLOCKED / NOT RUN as applicable.
- Qualified Core/gameplay specialist review: NOT RECORDED.
- PR #53 remains Draft; no merge, main change, release, or deployment.

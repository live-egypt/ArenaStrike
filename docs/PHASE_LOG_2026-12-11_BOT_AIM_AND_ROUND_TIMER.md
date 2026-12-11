# Phase Log - 2026-12-11 - Bot Aim Lane and Match Timer Reset

## Scope

Two defects found by the deterministic stress campaign were fixed in
`ArenaStrike.Core` only (no server or Unity client source changes).

## Defect 1: Stationary shots flew along stale facing

- Evidence: 16-bot deterministic match, 120,000 ticks. Total kills froze at 3
  after ~10 s of game time; summed player health stayed at 70/80 for the
  remaining ~110,000 ticks while ~61,605 projectiles spawned
  (1.03 spawns/tick). Of 145,937 stationary fire decisions only 7 (0.005%)
  had `Facing` on the target lane, because `Simulation` updates facing from
  movement only and `BotBrain` fires while standing still.
- Controlled physics check (clear lane, two players 400 cm apart) confirmed
  projectile physics, swept hit test, and damage are correct; the defect was
  intent-to-direction decoupling, not the hit pipeline.
- Fix: optional `AimX`/`AimY` 8-way lane on `InputCommand`, applied by
  `Simulation.Step` to facing when present; `BotBrain` emits aim toward its
  lead-adjusted target point. Legacy inputs (no aim) keep the exact legacy
  behaviour, covered by `StationaryFire_WithoutAim_KeepsLegacyFacingFromLastMovement`.

## Defect 2: MatchDurationTicks declared but never enforced

- Evidence: `rg MatchDurationTicks` matched only `GameConfig.cs:71`. A bot-only
  match never reached `MatchScoreLimit`, so the round reset never fired.
- Fix: `Simulation.Step` resets the round at every multiple of
  `MatchDurationTicks` and on score limit through one shared `ResetRound`,
  emitting `GameEvent.RoundReset` (3). `Tick` never rewinds, preserving
  prediction replay ordering.

## References consulted

- Valve Developer Community, "Latency Compensating Methods in Client/Server
  In-game Protocol Design and Optimization" (weapon/firing state belongs in
  shared authoritative code; aim is part of client input).
- Server-authoritative shooter design guides (clients send inputs including
  aim direction; server owns outcomes).
- Deterministic lockstep literature (integer-only state, tick-anchored timers,
  state-hash verification) supporting the tick-modulo timer design.

## Checks

| Check | Result |
| --- | --- |
| `dotnet build ArenaStrike.sln -c Release` | PASS |
| `dotnet test ArenaStrike.sln -c Release` | PASS, 59/59 (44 existing + 15 new tests incl. WorldRules law assertions) |
| `bash tools/verify-repo.sh` | PASS |
| `bash tools/smoke-test.sh` | PASS |
| `bash tools/build-core-dll.sh` | PASS (Unity consumption path; script now copies only the DLL, no stray `.deps.json`) |
| Determinism stress suite (external harness, aim-enabled fuzz, 23.5M assertions, 6 JIT configs) | PASS, identical SHA-256 across configurations (`96a32fa9…`) |
| Soak: 16 bots x 500,000 ticks (~4.6 h game time) | PASS: 92 timer round resets verified, 382,716 projectiles spawned, max 35 alive (< cap 64), zero bounds violations, zero exceptions |
| Legacy-input equivalence | PASS: pre-fix fuzz state hashes reproduced bit-identically on post-fix Core |
| Wire adversarial keys (`"wax"`, `"day"`) | PASS: adjacent key names cannot poison aim decode (`TryFindValueStart` requires exact quoted key after `{`/`,`) |

## Limits

- Unity EditMode/PlayMode, device builds, and real IL2CPP cross-runtime state
  hashes are NOT RUN in this environment; the Unity EditMode guard must run in
  Unity CI before release.
- UnityClient does not send aim yet; an on-screen aim stick is a client-only
  follow-up and does not block this change (add-only protocol extension).


## Follow-up finding — deterministic round-spawn separation

- A deterministic reproduction of the existing reset placement rule found a
  concrete 16-player collision at tick 5400: player IDs 7 and 8 were placed
  approximately 149.65 cm apart, below the 300 cm minimum separation already
  used by respawn logic. The previous reset loop rejected obstacles but did
  not reject occupied spawn space.
- The round reset now selects a candidate that is clear of obstacles and at
  least 300 cm from players already placed in this reset. It first tries 128
  deterministic hashed candidates, then uses a bounded 11x8 deterministic
  grid fallback at 350 cm spacing. No random source, wall clock, float, or
  external dependency is introduced.
- Added the maximum-player-count regression test
  RoundReset_SpawnsSixteenPlayersOutsideObstaclesAndAtLeastThreeMetersApart
  to assert the timer boundary, reset event, obstacle clearance, and pairwise
  spacing for the maximum player count.
- CI for this follow-up commit: NOT RUN at authoring time. The test must pass
  on the exact pushed head before this finding is considered closed.
- Scope limit: this patch hardens round resets only. Initial join and timed
  respawn still have separate placement paths and need a later shared-spawn
  invariant review; this change does not claim those paths are fixed.

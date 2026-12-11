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
| `dotnet test ArenaStrike.sln -c Release` | PASS, 60/60 (includes the 16-player round-reset spawn separation regression) |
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
- Exact-head CI PASS: run 48772279717 on PR merge ref 84df8d94e2a68f361dc568006caae98752166238
  (head d60de2a527f6efc8334897a48e27c9a9a9df1984). Build succeeded with
  zero errors; all 60 tests passed, including the new 16-player regression;
  repository invariants and asset catalog validation passed; the real
  Kestrel/WebSocket smoke test received welcome and passed.
- Unity workflow BLOCKED at activation preflight: UNITY_LICENSE,
  UNITY_EMAIL, and UNITY_PASSWORD are absent. Unity EditMode/PlayMode did
  not start; Android and iOS builds were skipped.
- Security workflow, OSV-Scanner, and Hadolint reported startup_failure with
  no job records/logs. Other completed scanners on this head (Codacy,
  OSSAR, DevSkim, Bandit, Bearer, Anchore, MobSF, PSScriptAnalyzer) passed;
  Microsoft Defender was still in progress when this log was written.
- Scope limit: this patch hardens round resets only. Initial join and timed
  respawn still have separate placement paths and need a later shared-spawn
  invariant review; this change does not claim those paths are fixed.


## Follow-up hardening — transactional round placement (2026-12-11)

- Replaced the best-effort grid fallback with an explicit `TryFindRoundSpawnPosition`
  result. A placement is accepted only when it is obstacle-clear and at least
  300 cm from every player already assigned in this reset.
- Round reset now resolves all positions into a bounded `MaxPlayers` array
  before mutating any player or clearing projectiles. If the fixed map cannot
  provide a complete valid placement, the reset is aborted without committing
  a partial or overlapping state; the timer/score trigger remains deterministic.
- Added ten parameterized full-capacity cases across five fixed tick seeds and
  both timer- and score-triggered resets, plus repeated alternating timer/score
  resets. Each case asserts the reset event, all 16 players alive, obstacle
  clearance, and pairwise separation >= 300 cm.
- These are source changes only at this point. Build, unit tests, repository
  invariants, protocol smoke, deterministic replay, Unity/IL2CPP and security
  scans are NOT RUN on this new branch until CI executes on its exact head.
- Initial admission and timed respawn remain separate best-effort placement
  paths and are explicitly out of scope for this commit; they remain open
  correctness work and must not be represented as globally fixed.

- Corrective review after implementation: candidate separation is checked against
  the staged `resetPositions` array, not the stale pre-reset `PlayerState`
  positions. This is required for transactional placement to be correct.
- Documentation in ADR-016 and WORLD-RULES now describes the transactional
  failure behavior rather than implying that a best-effort fallback is always
  accepted.

## Exact-head validation update — PR #16

- Tested head: `d426f673d14a44b0ffff5a5a83972a37b0940e4e`.
- CI run `48773150147`: PASS. Release build succeeded; all 70 NUnit tests
  passed; `tools/verify-repo.sh` passed; asset catalog validation passed;
  real Kestrel/WebSocket smoke passed, including pending-join disconnect,
  repeated hello idempotency, snapshot, ping/pong, bad-name rejection and
  rate-limit enforcement.
- Unity workflow `48773150183`: BLOCKED at
  `Validate Unity Personal activation secrets`; Unity EditMode/PlayMode
  skipped. `Build ArenaStrike.Core.dll for Unity` passed. iOS and Android
  jobs were skipped. The preflight confirms the required secrets are absent;
  this is not a Unity test result.
- Completed scanners at this observation: DevSkim, Bearer, Bandit, Codacy,
  MobSF and Anchore SBOM PASS. OSSAR and Microsoft Defender were still running.
- Security workflow `48773152388`, OSV-Scanner `48773153879`, and Hadolint
  `48773156082`: startup_failure, no jobs/logs available. Cause remains
  unverified; these are not passes.
- Deterministic replay across IL2CPP, device tests, load/soak and physical
  mobile performance remain NOT RUN.

## Final-head correction — validation reset required

- The latest PR #16 head is `66128ac11874421e8333660ffcb3d68dd35600ca`.
- It is three commits ahead of the previously tested `d426f673d14a44b0ffff5a5a83972a37b0940e4e`.
- The final source correction changes the grid-fallback separation check to compare against staged `assignedPositions`, not stale pre-reset player positions.
- The earlier 70/70 test result does **not** validate this final source correction. Exact-head CI must run and pass before PR #16 can be considered validated.
- Initial admission and timed respawn remain separate, unaudited placement paths. Unity/IL2CPP and physical-device checks remain blocked.

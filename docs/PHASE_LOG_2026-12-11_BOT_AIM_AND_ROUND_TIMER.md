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
| `dotnet test ArenaStrike.sln -c Release` | PASS, 62/62 (includes 16-player join, simultaneous-respawn, and round-reset spawn regressions) |
| `bash tools/verify-repo.sh` | PASS |
| `bash tools/smoke-test.sh` | PASS |
| `bash tools/build-core-dll.sh` | PASS (Unity consumption path; script now copies only the DLL, no stray `.deps.json`) |
| Determinism stress suite (external harness, aim-enabled fuzz, 23.5M assertions, 6 JIT configs) | PASS, identical SHA-256 across configurations (`96a32fa9…`) |
| Soak: 16 bots x 500,000 ticks (~4.6 h game time) | PASS: 92 timer round resets verified, 382,716 projectiles spawned, max 35 alive (< cap 64), zero bounds violations, zero exceptions |
| Legacy-input equivalence | PASS: pre-fix fuzz state hashes reproduced bit-identically on post-fix Core |
| Wire adversarial keys (`"wax"`, `"day"`) | PASS: adjacent key names cannot poison aim decode (`TryFindValueStart` requires exact quoted key after `{`/`,`) |
| Real-runtime E2E against live server (20 checks: handshake, welcome, bot spawn, spawn placement, flood drop + survival + rejoin, silent-idle survival > 5 s, 30 Hz cadence, live fire -> ammo, reload -> restore, `/api/info`, live `RoundReset` at tick 10800 = 2x5400 with scores wiped) | PASS, 20/20; measured cadence 30.3 ticks/s over 10 s |

## Follow-up phase: real-runtime E2E campaign (server defect found and fixed)

Running the actual server binary (`src/ArenaStrike.Server`, Kestrel on
`127.0.0.1:8080`) with real WebSocket clients reproduced a server-side defect
that deterministic Core tests cannot see:

- Symptom: every client that joined and then sent no further input frames was
  reset by the server exactly 5.0 s after connect (probe evidence: 30.2
  snapshots/s received, then `Connection reset by peer` at t=5002 ms).
- Root cause: `ConnectionManager.RunReceiveLoopAsync` re-checked
  `connection.PlayerId == 0` before issuing the next `ReceiveAsync`. The id is
  assigned asynchronously by the GameHost tick thread (up to one tick later),
  so the pending receive stayed armed with the 5-second pre-join deadline and
  was never re-armed when the id arrived.
- Fix: `Connection.MarkHelloReceived()`/`HelloReceived` (ADR-017). The 5 s
  deadline now applies only to pre-hello silence; post-join input-idle clients
  stay connected. Flood dropping, hello size limits, and pre-hello deadline
  semantics are unchanged.
- Also fixed in the E2E harness itself (not shipped): cancelling a pending
  `WebSocket.ReceiveAsync` aborts a .NET `ClientWebSocket`, so the harness now
  uses a dedicated reader thread with a queue.
- E2E result: 20/20 checks pass against the fixed server, including a live
  `GameEvent.RoundReset` observed at tick 10800 (2 x `MatchDurationTicks`)
  with all kill/death scores wiped, and a measured tick cadence of 30.3/s.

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
## Follow-up finding — shared spawn allocation across all entry paths

- Deterministic analysis found the same placement defect in initial join and
  simultaneous respawn. At tick 1920, the previous 8-candidate join/respawn
  loops could place players 4 and 15 only 35.06 cm apart; other sampled ticks
  also produced sub-300 cm overlaps. The loops rejected obstacles but accepted
  the final candidate even when all candidates were crowded.
- Replaced the three independent placement loops with one integer-only
  FindSpawnPosition allocator used by player admission, timed respawn, and
  round reset. It checks all relevant already-alive/placed players, rejects
  obstacle intersections, tries 128 deterministic hashed candidates, then
  performs a bounded 11x8 grid scan at 350 cm spacing.
- Added independent maximum-player regression tests for join at tick 1920 and
  simultaneous respawn at tick 1920; retained the round-reset regression.
  All three assert player count, alive state, obstacle clearance, and pairwise
  distance >= 300 cm.
- Supplementary deterministic hash-model sweep: 256 tick values per path
  (join, respawn, round reset) produced no obstacle intersections, no unsafe
  fallback, and minimum observed separations of 300.53 cm, 300.53 cm, and
  300.38 cm respectively. This is supplementary model evidence, not a
  substitute for the C# regression tests.
- Exact-head CI PASS on source/test head 5f5d5cb1b360618f587658fb3262020f42665c36,
  PR merge ref 7fd3f30, run 48773158666: .NET Release build (0 errors),
  62/62 tests including all three spawn regressions, repository invariants,
  asset catalog validation, and real Kestrel/WebSocket smoke.
- Unity Core DLL build PASS; Unity Editor tests BLOCKED because
  UNITY_LICENSE, UNITY_EMAIL, and UNITY_PASSWORD are absent. Android/iOS
  builds were skipped. Security startup failures remain separately tracked.


## Transactional spawn hardening — 2026-12-11

- The shared allocator now returns an explicit success/failure result. Player
  admission resolves a legal position before consuming the next player ID or
  increasing PlayerCount; if no slot exists, admission is rejected unchanged.
- Timed respawn commits only after a valid position is found. If no legal slot
  exists, the player remains dead and the deterministic retry occurs on the
  next tick; no overlapping position or Respawn event is emitted.
- Round reset resolves every position into a staging array before mutating
  players or clearing projectiles. The grid fallback compares against staged
  positions, not stale pre-reset PlayerState values. If the full roster cannot
  be placed, the reset aborts without partial state mutation or RoundReset.
  A score-triggered reset retries while the score threshold remains; a timer
  reset is reconsidered at the next duration boundary.
- Added ten parameterized full-capacity reset cases across five fixed seeds and
  both timer/score triggers, plus repeated alternating timer/score resets.
  Together with the join, simultaneous-respawn and timer-boundary tests, the
  exact suite covers all three spawn paths and repeated resets.
- Exact-head CI PASS on source/test head
  40c6d3b3e47e62a600cfa6981de3f70276cdf332, PR merge ref
  7ca0268, run 48774289919: Release build (0 errors), 73/73 NUnit tests,
  repository invariants, asset catalog validation, and real Kestrel/WebSocket
  smoke. The log explicitly shows the join, simultaneous-respawn, all ten
  seeded timer/score cases, and repeated-reset test passing.
- Unity Core DLL build PASS; Unity Editor tests BLOCKED by missing
  UNITY_LICENSE, UNITY_EMAIL, and UNITY_PASSWORD. Android/iOS jobs skipped.
- Security, OSV-Scanner, and Hadolint remain startup_failure without job
  records/logs on this source-change run; other scanners are tracked separately.


## Allocation guard for transactional round reset — 2026-12-11

- The transactional round reset initially staged positions in a newly allocated
  array. That would create a managed allocation at the 3-minute reset boundary,
  despite the steady-state 30 Hz path remaining allocation-free.
- Added a per-GameState fixed-capacity SpawnScratch array allocated with the
  GameState instance. ResetRound reuses this scratch buffer; it is transient,
  excluded from CopyFrom and authoritative state, and introduces no Span or
  newer-than-C#-9 API into Core.
- Added Simulation_Step_RoundReset_IsAllocationFree, which warms the exact
  timer-reset path and measures the reset tick with
  GC.GetAllocatedBytesForCurrentThread.
- Exact-head CI PASS on source/test head
  3149c19701d6a1f3bdd4af392b0cca467d5574a4, PR merge ref 85c3b63,
  run 48775113049: Release build (0 errors), 74/74 tests, including the
  allocation-free reset test, all 16-player spawn-path regressions,
  ten fixed-seed timer/score cases and repeated resets; repository invariants,
  asset catalog validation, and real Kestrel/WebSocket smoke all passed.
- Unity Core DLL build PASS; Unity Editor tests BLOCKED by missing activation
  secrets; Android and iOS jobs skipped. Security/OSV/Hadolint startup
  failures remain unresolved separately.


## Exact-head verification and implementation accuracy review — 2026-12-11

- Repository state rechecked from GitHub. PR #14 remains Draft and open; current head: `ecfd54ad162bf5594f4be39cb44015590a491b4d`; base: `main` at `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- PASS — GitHub Actions CI run `48775401940` on this exact PR head. Retrieved job log confirms Release build succeeded with 0 errors, NUnit `74/74` passed, repository verifier passed, asset catalog validator passed (35 concept records), and real Kestrel/WebSocket smoke passed.
- PASS — the CI log includes full-arena 16-agent stress coverage and deterministic prediction/replay tests. This is repository CI evidence, not Unity/IL2CPP parity or physical-device testing.
- PASS — DevSkim `48775402006`, MobSF `48775402004`, Codacy `48775402028`, Bandit `48775401970`, Bearer `48775401968`, PSScriptAnalyzer `48775401928`, Anchore SBOM `48775401967`, OSSAR `48775401894`, and Microsoft Defender `48775401939` completed successfully on the same head.
- FAIL / unresolved infrastructure — Security `48775405878`, OSV-Scanner `48775404009`, and Hadolint `48775407418` ended as `startup_failure`; no job logs were available to attribute a root cause. Do not treat these as passed.
- BLOCKED — Unity workflow `48775401973` failed at Unity Personal activation-secrets preflight. Unity EditMode/PlayMode did not execute; Android and iOS jobs were skipped. No Unity Editor, IL2CPP, or physical-device result is claimed.
- Accuracy correction: the implementation does **not** contain one single allocator for all three entry paths. Join and timed respawn use `TryFindSpawnPosition`; round reset uses `TryFindRoundSpawnPosition` to compare against staged positions. They implement the same deterministic clearance/separation policy, but duplicated candidate-validation logic remains a maintenance risk. No unverified refactor was made.
- Remaining acceptance gaps: no controlled test forces the no-valid-placement branch; no Unity/IL2CPP cross-runtime state-hash run; no physical-device or performance/thermal/battery measurements; startup-failing workflows require diagnosis. PR #14 stays Draft and unmerged.


## Failure-path regression completion — 2026-12-11

- A source audit compared the three placement entry paths against their explicit failure semantics:
  - admission must return false without consuming `NextPlayerId` or increasing `PlayerCount`;
  - timed respawn must leave the player dead and emit no `Respawn` event when no legal position exists;
  - round reset must preserve the existing roster/projectiles and emit no `RoundReset` event if staging cannot place every player.
- The existing `RoundReset_WhenNoValidPlacementExists_PreservesStateWithoutPartialCommit` covered only the round-reset path.
- Added two targeted regression tests to `tests/ArenaStrike.Tests/AimAndRoundTimerTests.cs`:
  - `PlayerJoin_WhenNoValidPlacementExists_RejectsWithoutConsumingIdOrMutatingCount`
  - `TimedRespawn_WhenNoValidPlacementExists_RemainsDeadWithoutPartialMutation`
- Both tests temporarily replace one AABB with a test-only blocker covering the entire hashed-candidate and grid-fallback coordinate ranges. The original obstacle matrix is restored in `finally`; production geometry is not changed.
- Commit: `68fe812b5c9a397701d87b750345538c656fefd0`.
- Exact-head CI: **NOT YET OBSERVED** at the time this entry was written. No test pass is claimed for this commit until the GitHub Actions run associated with this exact SHA completes.
- Unity EditMode/PlayMode and Android/iOS remain blocked by the missing Unity activation secrets. Security/OSV-Scanner/Hadolint startup failures remain independent blockers.
- Acceptance remains open until exact-head CI passes and a deterministic-simulation reviewer checks the new failure-path coverage.


## Timer-reset failure/retry regression coverage — 2026-12-11

- Added `TimerRoundReset_WhenPlacementFails_RetriesAtNextDurationBoundary` to `AimAndRoundTimerTests.cs`.
- The test forces all deterministic spawn candidates to fail at the first timer boundary, then asserts the tick remains monotonic, player positions and projectiles are preserved, and no `RoundReset` event is emitted.
- It restores the original obstacle geometry, advances to the next duration boundary, and asserts exactly one reset event, projectile cleanup, and safe/separated spawn positions.
- This makes the existing retry policy explicit: a failed timer reset is retried at the next `MatchDurationTicks` boundary; the additional delay can therefore be one full match duration (currently 180 seconds).
- Commit: pending exact-head CI. No test result is claimed until Actions completes on the resulting PR head.


## Exact-head validation follow-up — 2026-12-12

- Tested PR #14 head: `97352efc448724794bdfd9c8e316b05c9795bb26`.
- CI run [48829665627](https://github.com/live-egypt/ArenaStrike/actions/runs/48829665627): **PASS**. .NET build succeeded with zero errors; NUnit **78/78 PASS**, including `TimerRoundReset_WhenPlacementFails_RetriesAtNextDurationBoundary`; repository invariants PASS; asset catalog PASS (35 records); real-server/WebSocket smoke PASS.
- Unity Mobile run [48829665535](https://github.com/live-egypt/ArenaStrike/actions/runs/48829665535): **FAIL at secret preflight**, before Unity tests. The workflow requires `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`; the configured secret set did not satisfy the first two names. Android and iOS jobs were skipped as dependents; no platform build ran.
- Separate PR #21 evidence: Unity Personal activation via the Buildalon runner-time path succeeded, and its tested source revision produced EditMode **11/11 PASS** and PlayMode **1/1 PASS** in run [48999876226](https://github.com/live-egypt/ArenaStrike/actions/runs/48999876226). This is evidence for PR #21's workflow/source revision, not a mobile build or a validation run of PR #14.
- Remaining gates: migrate the mobile pipeline only after review of PR #21's licensing path; genuine Unity-authored `ProjectSettings.asset`; Android ARM64 IL2CPP build/device test; iOS Xcode export/device test; specialist review. No license secret was read or changed.

## Integration-base drift — 2026-12-12

- Current `main` at inspection: `4696443740b395a569613226456a4a460edf2bce`.
- PR #14 head: `7c5667ac039c4da680857bab6ae0cd4c5350e682`; compare against current main reports **diverged**, 42 commits ahead / 23 behind, merge base `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- This branch must not be merged against the old merge base. Reconcile with current main, inspect conflicts and rerun all exact-head checks before any merge decision. No automatic rebase/update was attempted because the branch contains substantial simulation changes and may conflict with intervening integration work.

## Full-lifecycle E2E against the live server — 2026-12-12

A rebuilt external harness (27 checks) ran every AGENTS.md connection-lifecycle
gate against the real server process (Kestrel, `127.0.0.1:8080`), covering
scenarios the deterministic Core suite cannot see:

- Session lifecycle (Phase A, 15 checks): handshake, welcome id, bot spawn for
  humans, spawn placement legality, 61 inputs/s flood -> flooder dropped
  (design), server survives, silent-idle client survives > 5 s (ADR-017 fix),
  rejoin, measured tick cadence 30.3/s over 10 s, live fire -> ammo 12->11,
  reload -> mag restored.
- Adversarial protocol paths (Phase B, 9 checks): ping -> pong echoes the
  requested tick; unknown message types and malformed JSON are ignored with the
  connection intact; input sent before join is ignored and hello still works;
  duplicate hello after join is ignored; oversized hello (332 B > 256 B limit)
  is dropped; a slow reader (reading stopped for 6 s) survives via the
  bounded-channel DropOldest backpressure policy (tick keeps advancing, no
  stall of the tick loop); a 6-cycle reconnect storm (abrupt `Abort()` closes)
  leaves the server and existing clients fully alive.
- Live reset observation (Phase C): `GameEvent.RoundReset` observed at tick
  5400 (timer path) with all kill/death scores wiped. The score-limit path is
  unit-tested but was not observed live this run: the timer wipes scores every
  180 s before bots typically reach `MatchScoreLimit` (15).
- Server log audit: all 20 warnings are `ManagedWebSocket.ThrowEOFUnexpected`
  from our own abrupt storm aborts — no unexpected server-side exceptions.
- One initial FAIL (`ping-pong-echo`) was a harness assertion bug (searched
  for a quoted tick in the pong JSON); the server's pong echoed the requested
  tick correctly. Fixed in the harness; final result 27/27 PASS.

Environment note: this sandbox lost `.dotnet` between sessions; the SDK was
reinstalled at 10.0.404 per `global.json` and the suite re-verified: `dotnet
test` 78/78 PASS, `tools/verify-repo.sh` PASS, `tools/smoke-test.sh` PASS.

## CI triage at head `cfe6651` — 2026-12-12

- PASS: .NET build/tests (78/78), Anchore, Codacy, and 17 other checks.
- FAILURE `Unity EditMode and PlayMode tests`: unchanged secret preflight
  blocker (requires `UNITY_LICENSE`/`UNITY_EMAIL`/`UNITY_PASSWORD`); tracked in
  the Integration-base drift section and PR #21's licensing path.
- FAILURE `zizmor`: 61 findings (28 `unpinned-uses`, 3 `cache-poisoning`,
  1 `dangerous-triggers`) across 26 workflow files, including main-only
  `.github/workflows/unity-license.yml`. Evidence this is NOT introduced by
  this PR: `git diff --stat 7cffd78..HEAD -- .github/` is empty — the PR has
  zero changes under `.github/`. These are repository-wide import-era debts
  plus main's parallel additions; they belong to the integration
  reconciliation, not to this PR's diff. Fixing them here would conflict with
  the active parallel pipeline work (see drift gate).
- FAILURE `scan-pr / scan-pr`: the pinned reusable workflow
  `google/osv-scanner-action@1f1242919d8a60496dd1874b24b62b2370ed4c78`
  (v1.7.1, added at import in `osv-scanner.yml`) internally invokes the
  deprecated `actions/upload-artifact@v3`, which GitHub now hard-fails. Same
  attribution: file predates this PR; bumping the reusable workflow to a v2.x
  release is a repo-wide CI decision for the reconciliation.

## CI supply-chain hardening — 2026-12-12 (head `0da3115` + this commit)

Research inputs (specialist consensus): GitHub secure-use guidance for Actions
(pin `uses:` to full 40-char SHAs; rationale: tag-repointing attacks such as
CVE-2025-30066 in tj-actions/changed-files); zizmor 1.33.1 audit docs for
`unpinned-uses`, `cache-poisoning`, `dangerous-triggers`; osv-scanner community
reports that the v1.7.1 reusable workflows call the retired
`actions/upload-artifact@v3` (GitHub now hard-fails) and that v2.x removed the
dependency (v2.7.1 = `32d3cd482bdadfb38b186c0ad1b031902d55d932`).

Changes (see ADR-018 for full rationale):
- All 29 unpinned `uses:` refs across the workflow set pinned to API-resolved
  SHAs with resolved-tag version comments; `grep uses: | grep -cvE "@[0-9a-f]{40}"`
  over `.github/workflows/` = 0.
- `osv-scanner.yml`: both reusable refs v1.7.1 → v2.7.1; `security-events: write`
  moved from workflow level to per-job.
- `.github/workflows/crda.yml` deleted: upstream `redhat-actions/crda` is 404
  (removed by Red Hat, no successor) — permanently dead workflow.
- `persist-credentials: false` added to every `actions/checkout` step (Frogbot
  included: it uses `JF_GIT_TOKEN` for its own git ops; scorecard already had it).
- Missing `permissions:` blocks added (`defender-for-devops.yml`,
  `securitycodescan.yml`); job-level `security-events: write` where SARIF upload
  is required.
- `.github/zizmor.yml` added with two documented, security-reviewed accepts:
  `appknox.yml` `workflow_run` (read-only, default-branch checkout of
  `head_sha`, no untrusted code execution) and `arenastrike-unity-mobile.yml`
  Unity Library cache (least-privilege, no publication, PR-cache scoping;
  zizmor's `lookup-only: true` auto-fix rejected — it would disable restore).

Verification (real local runs):
- `zizmor 1.33.1 --no-online-audits .github/workflows/` → "No findings to
  report. Good job! (4 ignored, 90 suppressed)", exit code 0.
- All 24 workflow files parse under PyYAML (`yaml.safe_load`), 0 errors.
- `dotnet test ArenaStrike.sln -c Release` → 78/78 PASS.
- `tools/verify-repo.sh` → VERIFY PASSED. `tools/smoke-test.sh` → exit 0.

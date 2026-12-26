# Phase log — bounded PlayerId-to-slot mapping — 2026-12-16

## Objective

Fix the server input-assembly correctness issue identified in PR #46: lifetime PlayerIds are monotonic and are not bounded by `GameConfig.MaxPlayers`, while the new arrays were indexed directly by PlayerId.

## Baseline and evidence

- Parent PR: #46, branch `vibe/gamehost-determinism-a5d174`.
- Parent head inspected: `3dacdc7b35b28ed19acc1530f6be9db421920376`.
- `Simulation.TryAddPlayer` assigns `state.NextPlayerId` and increments it for every successful join.
- `Simulation.RemovePlayer` removes the active player but does not recycle/decrement `NextPlayerId`.
- `GameConfig.MaxPlayers = 16` is a concurrent capacity limit, not a lifetime ID bound.
- The parent PR's `GameHost` arrays were `MaxPlayers + 1` and explicitly dropped IDs greater than or equal to their length. This breaks valid input and bot injection after connection churn.

## Changes

1. Added `src/ArenaStrike.Server/PlayerInputSlots.cs`.
   - Maps monotonic PlayerIds into a bounded `MaxPlayers` set of active slots.
   - Assigns and releases slots explicitly.
   - Rejects stale inputs for IDs without an active slot.
   - Collects pending inputs in ascending PlayerId order, preserving deterministic tick ordering.
   - Keeps only the latest input per active player, matching the existing input coalescing behavior.
2. Updated `src/ArenaStrike.Server/GameHost.cs`.
   - Assigns/releases slots at human and bot lifecycle boundaries.
   - Uses the slot map for human and bot inputs.
   - Removes PlayerId-as-array-index assumptions.
3. Added `tests/ArenaStrike.Tests/PlayerInputSlotsTests.cs`.
   - IDs larger than `MaxPlayers`.
   - Deterministic ascending collection independent of slot assignment order.
   - Slot release/reuse and rejection of stale old-ID input.
   - Concurrent slot capacity and latest-input-only behavior.
4. Updated the test project to reference the server project. No package was added.

## Architectural impact

- No Core simulation rule, protocol, serialization, tick ownership, or Unity behavior changed.
- The slot mapper is server-owned and is called only from the GameHost simulation thread.
- No new networking framework, service, dependency, secret, or infrastructure change.

## Validation

- Local .NET build/tests: **NOT RUN** in this environment.
- Repository verification: **NOT RUN** locally.
- GitHub Actions exact-head CI: **PENDING**; the branch has not yet been validated by an Actions run.
- Unity/mobile, physical devices, load/soak: **NOT RUN** and outside this bounded server fix.
- No human specialist review recorded.

## Acceptance criteria

1. .NET build and NUnit pass on the exact PR head.
2. New slot tests pass.
3. Existing repository verification and live Kestrel/WebSocket smoke pass.
4. Review confirms every human/bot join and leave path assigns/releases exactly one slot.
5. No stale input can cross a slot reuse boundary.
6. PR #46 remains unmerged until this follow-up is reviewed and its CI evidence is green.

## Next step

Open a stacked draft PR against PR #46, inspect exact-head CI and code review feedback, then reconcile the parent PR before any merge.


## Design-decision addendum

- Updated `docs/DECISIONS.md` to record the focused NUnit project reference to `ArenaStrike.Server`.
- This is test-only assembly visibility; no NuGet package, production dependency, TestHost, networking library, or Core dependency was added.
- The policy gate requires `docs/DECISIONS.md` to accompany project-file changes; this addendum closes that documentation requirement.

## Pre-CI source checkpoint

- Latest code/test/docs head before opening the PR was `390d11eba30e3e97f1cd9befe273ebffbf773986`; the ADR and this addendum add documentation commits after that code head.
- Exact-head CI remains **PENDING**. No local .NET SDK test result is claimed.


## PR integration checkpoint

- Draft PR: [#52](https://github.com/live-egypt/ArenaStrike/pull/52), stacked on PR #46.
- Current PR head at this checkpoint: `cb3062a6db09bf445ba25fcd127e6a68bdbe4247`.
- PR #46 parent head remains `3dacdc7b35b28ed19acc1530f6be9db421920376`; PR #52 base is that exact head.
- GitHub reports the PR as mergeable; this is not an approval or merge authorization.
- No GitHub Actions runs were returned for the PR #52 exact head at the time of this check. CommitCheck reports success, but .NET build/tests, Policy Gate, repository verification and real WebSocket smoke remain **PENDING / NOT RUN** until Actions runs are observed.
- PR #52 remains Draft and unmerged.


## Live-protocol regression coverage follow-up

- Commit: `3f1059305be4b4cccb2534763a9de17c1e98c167`.
- Extended `tools/smoke-test.py` to create and disconnect 20 sequential human sessions, waiting for the arena (including automatically populated bots) to return to zero players after each disconnect.
- The test then joins once more and requires the returned monotonic PlayerId to exceed the concurrent `MaxPlayers = 16` limit, sends a real input frame, and verifies that the authoritative snapshot still contains that player.
- This complements the focused `PlayerInputSlotsTests`: the NUnit tests validate slot mapping and stale-input behavior; the smoke test exercises the real WebSocket join/input/snapshot path.
- The smoke scenario is **NOT YET VALIDATED**. It requires the next exact-head CI run. No local execution is claimed.
- Risks: the smoke test adds sequential connection churn and bot rebalance work to CI; if timing is unstable, fix the test synchronization rather than removing the regression assertion.


## Exact-head validation — 2026-12-16

- Validated PR #52 head: `49552ddb4cac8acb69e9fa249c5a33016bf9e915`.
- **PASS** Policy Gate — CI run [49762591547](https://github.com/live-egypt/ArenaStrike/actions/runs/49762591547).
- **PASS** Release build and NUnit — same run: **51 tests passed**, no test failures.
- **PASS** repository invariant verifier and asset catalog validator — same run.
- **PASS** live Kestrel/WebSocket smoke — same run. The new churn regression executed successfully and reported: `SMOKE: monotonic PlayerId 62 above MaxPlayers remains active after churn`, followed by `SMOKE: all checks passed`.
- **PASS** Gitleaks — Security run [49762591595](https://github.com/live-egypt/ArenaStrike/actions/runs/49762591595).
- **FAIL** zizmor — same Security run. The security workflow is still red due to repository-wide workflow findings; no finding was waived by this phase.
- **NOT RUN** OSV on PR #52: its trigger does not yet include PR #46's stacked base branch. This is a workflow coverage gap, not a clean dependency result.
- **NOT RUN** Unity Editor/mobile/device/load testing; this phase changes only server-side input-slot handling and the real server smoke harness.
- No qualified human server/network specialist review is recorded. PR #52 and parent PR #46 remain Draft and unmerged.
---

## High-PlayerId authoritative movement assertion — 2026-12-26

- Follow-up commit: `a1fd109644c47511514c3ab1877d3eb86db8f372`.
- Updated `tools/smoke-test.py` so the post-churn player with `PlayerId > 16` must first appear in an authoritative snapshot, then move after real WebSocket input. The assertion compares the player's snapshot coordinates against a baseline and tries bounded directional inputs so a single obstructed direction or arena edge does not create a false failure.
- This closes a gap in the previous assertion: snapshot visibility alone proved join/replication, not that `PlayerInputSlots.TrySet` and `Collect` delivered the high-ID input into `Simulation.Step`.
- Scope: test harness only. No gameplay runtime code, protocol schema, dependencies, secrets, configuration or infrastructure changed.
- Exact-head CI for `a1fd109...`: **NOT RUN / no workflow run returned** for either `pull_request` or `push`; combined status exposes only the CommitCheck success context. This is not CI validation. The earlier 51/51 NUnit and smoke PASS on head `49552ddb...` do not validate this new smoke assertion.
- Required before acceptance: run exact-head .NET Release build, NUnit, repository verifier, and real Kestrel/WebSocket smoke; inspect the output for the new movement assertion. If CI does not start automatically for connector-authored commits, trigger the approved CI path or run the documented Termux workflow; do not infer success from CommitCheck.
- PR #52 remains Draft and stacked on PR #46. Parent/child base synchronization, OSV coverage for the stacked branch, independent server/network review and final merge approval remain open.
---

## Exact-head CI result for high-PlayerId input assertion — 2026-12-26

- Current PR #52 head: `bb7ec8aeda929c0e807cf6e35ba0a9a6120565fa`; parent PR #46 head/base remains `3dacdc7b35b28ed19acc1530f6be9db421920376`.
- **PASS — .NET Release build:** CI run [51894587744](https://github.com/live-egypt/ArenaStrike/actions/runs/51894587744), 0 warnings / 0 errors.
- **PASS — NUnit:** same run, **51/51 tests passed**.
- **PASS — repository verification and asset catalog:** same run.
- **PASS — real Kestrel/WebSocket smoke:** same run. The new assertion ran successfully: `PlayerId 62 above MaxPlayers accepted input and moved from (935, 2392) to (955, 2392)`; smoke ended with `SMOKE: all checks passed`. This validates that the higher lifetime ID was not only replicated but its real input reached the authoritative simulation.
- **PASS — Policy Gate:** same CI run.
- **PASS — Gitleaks:** Security run [51894587726](https://github.com/live-egypt/ArenaStrike/actions/runs/51894587726).
- **FAIL — zizmor:** same Security run, 149 findings: 32 high, 29 medium, 88 suppressed and 29 unsafe fixes. Findings include unpinned actions, dangerous trigger, cache-poisoning and artifact credential-persistence warnings. Do not suppress broadly or apply unsafe auto-fixes.
- **NOT RUN — OSV:** no OSV run was returned for this stacked PR #52 head; its current workflow trigger does not include the PR #46 base branch. This is a scan-coverage gap, not a clean dependency scan.
- **NOT RUN — Unity cross-runtime replay/mobile/device tests:** this server input-slot phase has no Unity test run at this exact head; cross-runtime deterministic replay remains a separate acceptance gate.
- **Non-failing test-log note:** after smoke reports success, the server log records a WebSocketException because the deliberate rate-limit flood client closes without completing the close handshake. The test job passes, but the harness should acknowledge the server close frame in a follow-up so normal abuse-test teardown is not logged as an unexpected transport error.
- PR #52 remains Draft and stacked on #46. Its parent still requires reconciliation against current main, and independent server/network specialist review plus the repository's required security checks remain open. No merge or branch deletion was performed.
---

## Current-head completion — PR #52 SHA e9ea71d — 2026-12-26

- Current head `e9ea71d4435e1bc623c64c98dfa1e38e2846d521` completed CI after the prior in-progress checkpoint.
- **PASS — CI / Policy Gate:** [run 51894889448](https://github.com/live-egypt/ArenaStrike/actions/runs/51894889448). Release build 0 warnings / 0 errors; NUnit 51/51; repository verifier and asset catalog passed; real Kestrel/WebSocket smoke passed.
- Exact smoke evidence: `SMOKE: monotonic PlayerId 62 above MaxPlayers accepted input and moved from (494, 1838) to (514, 1838)`; `SMOKE: all checks passed`.
- **PASS — Gitleaks; FAIL — zizmor:** Security run [51894889381](https://github.com/live-egypt/ArenaStrike/actions/runs/51894889381). zizmor: 149 findings (32 high, 29 medium, 88 suppressed, 29 unsafe fixes).
- **NOT RUN — OSV:** no OSV job was triggered for this stacked PR #52 branch because the current scan trigger omits PR #46's base branch.
- **NOT RUN — Unity EditMode/PlayMode, Android/iOS export, IL2CPP replay and device tests.**
- PR #52 remains Draft and stacked on PR #46; no approval, merge or branch cleanup performed. A server/network specialist review and required Security gate remain open.
---

## WebSocket close-handshake smoke hardening — exact-head result — 2026-12-26

- Test harness commit: `438a309fbe632d339bf1f7e9d73ee72741551791`.
- Updated the real-protocol smoke client to frame and parse control messages, perform the client-initiated close handshake for successful joins, and acknowledge server-initiated close frames for invalid-name and rate-limit rejection.
- **PASS — exact-head CI / Policy Gate:** run [51895222258](https://github.com/live-egypt/ArenaStrike/actions/runs/51895222258); Release build 0 warnings / 0 errors; NUnit 51/51; repository verifier, asset catalog and live Kestrel/WebSocket smoke all passed.
- High-ID regression remained active: PlayerId 62 moved authoritatively from (3208,643) to (3228,643) after WebSocket input.
- The smoke explicitly reported `bad-name rejection and close handshake ok` and `rate-limit enforcement and close handshake ok`. No `unexpected error`, remote close-handshake or `SMOKE WARNING` entries were found in the server/job logs for this run.
- **PASS — Gitleaks; FAIL — zizmor:** run [51895222257](https://github.com/live-egypt/ArenaStrike/actions/runs/51895222257); zizmor still reports 149 findings (32 high, 29 medium, 88 suppressed, 29 unsafe fixes).
- **NOT RUN — OSV:** no scan run was returned for the stacked PR #52 base branch. Existing OSV trigger uses `pull_request.branches: [main]`, which matches the PR base branch, not the PR source branch. PR #52 targets PR #46's branch, so the OSV workflow is not selected. This is a CI coverage issue to fix in the CI integration workstream; do not count it as dependency scan PASS.
- No gameplay/server runtime source, protocol schema, dependencies, secrets, infrastructure or `main` changed. PR #52 remains Draft and stacked on PR #46; no merge or branch deletion occurred.

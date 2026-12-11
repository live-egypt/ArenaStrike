# Phase log — repository operating baseline and execution plan — 2026-12-11

## Objective
Re-establish the live repository state after the Phase 2 import was merged, reconcile the one-permanent-branch policy, record current CI blockers, and define an evidence-based execution order for remaining phases.

## Pre-change repository snapshot
- Repository: `live-egypt/ArenaStrike`.
- Default branch: `main`.
- Main SHA: `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1`.
- PR #4: MERGED, merge commit `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1`, merged 2026-12-10.
- 11 open PRs were returned by GitHub search. Their heads must be reviewed before any branch cleanup.
- Branch protection read: BLOCKED (GitHub API 403 to connected integration). Repository rulesets endpoint returned an empty list; protection status remains NOT VERIFIED.
- No deployment or release was performed.

## Verified CI and workflow evidence
| Check | Result | Evidence / limitation |
|---|---|---|
| Main .NET CI | PASS | Run 48675452681; workflow conclusion success |
| Asset catalog validation | PASS | Included in run 48675452681 CI job |
| Real server + wire smoke | PASS | Included in run 48675452681 CI job |
| Unity Editor tests | BLOCKED | Run 48675452761 failed preflight; all three Unity secrets absent; tests did not execute |
| Android IL2CPP / iOS export | NOT RUN | Jobs skipped because Unity test dependency failed |
| Frogbot | FAIL | Run 48675452633; JF_URL missing; no successful Xray scan |
| Security / OSV / Hadolint | BLOCKED | Runs 48675454887 / 48675456352 / 48675457948 startup_failure; zero jobs exposed; cause unknown |
| Other scans | PASS (execution only) | Defender, OSSAR, Bearer, Codacy, Bandit, MobSF, DevSkim, PSScriptAnalyzer, Syft; findings/coverage still require triage |
| Specialist review | NOT RUN | No qualified human review record found |
| Real device, load/soak, cross-runtime replay | NOT RUN | No evidence found in current repository run set |

## Research performed
- OWASP: WebSocket Origin allowlisting, authentication separation, message size/rate limits, backpressure, idle handling and security event logging.
- Microsoft ASP.NET Core: WebSocket middleware defaults to allowing origins unless configured; Origin is not authentication.
- GitHub: protected branches can require reviews, status checks and conversation resolution. Current repository protection could not be read via the connected integration.
- Unity 6: device profiling is required for representative CPU/GPU/memory analysis; Editor estimates are not a substitute for target devices.
- GameCI: Personal license activation requires a manually acquired license secret before Unity tests can execute.
- Blender Studio and Khronos: task-reviewed asset lifecycle and glTF 2.0 interoperability/validation.
- Poly Haven and Quaternius: per-asset/per-pack license terms must be retained; no blanket rights inference.
- These are public technical references, not human specialist approvals.

## Risks and decisions
- PR #4 was merged while 11 DevSkim threads remained unresolved. Re-triage the current main source; do not assume findings were fixed or dismiss them as false positives.
- Single permanent branch policy is not yet enforced/verified. Existing open PR heads must be handled before deleting their branches.
- Unity secrets are missing. The assistant must not request or receive their values in chat.
- Proxy CIDRs, browser origins, hosting topology and native no-Origin policy remain unknown and must not be guessed.
- Security scanner startup failures need diagnostics, not `continue-on-error`.
- No external specialist was hired or recorded as having reviewed the project.

## Acceptance
- The current state and next execution sequence are recorded in `docs/ENGINEERING_EXECUTION_PLAN.md`.
- The main CI baseline is green for this exact SHA.
- All blocked/unrun items remain explicitly open.
- This phase is PARTIAL until open PR/branch hygiene and workflow reliability are resolved.

## Next bounded work package
Audit open PRs one at a time, beginning with the three gameplay/network PRs; capture head/base SHA, diff, review threads and exact-head checks. Do not merge any until its checks and required reviews pass. After the PR queue is resolved, remove only branches whose PRs are merged/closed, leaving `main` as the sole permanent branch.


## Follow-up execution record — 2026-12-11 16:31 UTC

### Repository recheck

- Repository: `live-egypt/ArenaStrike`; default branch: `main`; connected repository permission snapshot reports admin/push access.
- PR #15: OPEN / DRAFT; branch `automation/phase3-ops-baseline`; head `f9b9876147a62ad4399600710df0b49c4f15cf3f`; base `main` at `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- PR #19: OPEN / DRAFT; branch `governance/phase-1-2-agents-policy`; head `19204eebd982e7186135504896303efa72dfb1ff`; same base SHA.
- PR #15 and #19: zero submitted reviews and zero inline review threads at recheck. CodeRabbit's visible comments explicitly state draft PRs were not automatically reviewed. No human/specialist review is claimed.
- Branch protection remains BLOCKED / NOT VERIFIED; prior API access returned 403 and empty ruleset results do not prove classic protection status.

### Exact-head Actions results

**PR #15 — `f9b9876147a62ad4399600710df0b49c4f15cf3f`**
- PASS: CI run `48802370787`, job `build-test-verify-smoke`; Build, Test, repository verifier, asset catalog validation and real server/protocol smoke all completed successfully.
- PASS (execution only): Bandit `48802370869`, Bearer `48802370911`, Syft `48802371280`, PSScriptAnalyzer `48802371004`, OSSAR `48802370689`, MobSF `48802370888`, Codacy `48802370849`, DevSkim `48802370655`, Defender `48802370918`.
- BLOCKED: Security `48802376402`, OSV-Scanner `48802378411`, Hadolint `48802374286` concluded `startup_failure`. Jobs API returned an empty array for all three; therefore no job or step logs were available through the connector. Root cause remains UNKNOWN.

**PR #19 — `19204eebd982e7186135504896303efa72dfb1ff`**
- PASS: CI + Policy Gate run `48789895301`; 44/44 tests, repository verifier, asset catalog, real server/WebSocket smoke, workflow YAML validation (25 workflow files), and Policy Gate passed.
- BLOCKED: OSV-Scanner `48789901848` and Hadolint `48789899681` concluded `startup_failure`; Jobs API returned no jobs. No Security workflow run was returned for this exact PR head.
- No Unity/mobile/device tests are claimed by these workflow runs.

### Startup-failure investigation

- Inspected the current Security, OSV-Scanner and Hadolint workflow definitions on the PR #15 branch. Their YAML source was readable; the actual run metadata exposed no job graph for the failing runs.
- Checked workflow jobs for all five failed run IDs above; every returned an empty jobs list.
- This establishes a pre-job startup failure, not a confirmed YAML, runner, billing, permissions, or GitHub service root cause. Do not change workflow permissions, suppress checks, or add `continue-on-error` without diagnostics.
- GitHub's public troubleshooting documentation directs maintainers to inspect the run summary/logs; where no jobs/logs exist, the GitHub UI may expose a workflow-level diagnostic not included in the connector response. If absent, escalate with run IDs and timestamps to GitHub Support. Public community reports show similar zero-job symptoms but are not proof of this repository's cause.

### Files changed in this follow-up

- Added `docs/AGENT_WORK_QUEUE.md`: role-owned bounded work packages, statuses, dependencies, scoped outputs, cost gates, independent review, exact-head evidence and next actions.
- Updated `docs/IMPROVEMENT_ROADMAP.md` to point to the operational queue and record current blockers.
- Updated this phase log with exact-head evidence and diagnostic limitations.
- No runtime source, workflow, dependency, secret, infrastructure, deployment or release file was changed.

### Validation and disposition

- PASS: GitHub read operations confirmed the current PR metadata, review state, exact-head workflow runs, job lists and workflow source files.
- PASS: operational queue and roadmap/phase-log updates were committed to the PR #15 branch.
- NOT RUN: local .NET commands, local repository verifier, Unity Editor/IL2CPP, Android/iOS builds, physical devices, asset generation, load/soak and ingress tests.
- BLOCKED: scanner startup root cause, branch-protection confirmation, qualified specialist reviews, Unity license/device validation, paid asset generation approval.
- PR #15 and #19 remain open and draft. No merge, main write, branch deletion, workflow rerun, deployment or release occurred.

### Next bounded work package

1. Ask the repository administrator to inspect the exact failed Actions run summaries in GitHub UI and provide any workflow-level error; if absent, open a GitHub Support case with run IDs `48802376402`, `48802378411`, `48802374286`, `48789901848`, `48789899681`.
2. Continue the complete open-PR audit, prioritizing gameplay/network/security changes; do not delete active PR branches.
3. Verify the actual arena geometry in Core source/tests before approving any environment blockout.


## Follow-up source and pull-request audit — 2026-12-11

### Exact repository snapshot

- Repository: `live-egypt/ArenaStrike`; default branch `main`; open PR search returned 15 open PRs: #3, #5–#15, #17, #18, #19.
- No PR was merged/closed, no branch was deleted, and no changes were made to `main`.
- PR #15 tracking head before this follow-up: `09caf9bb714f3a6c2bfac07e22b4e57b689ec20c`; PR #19: `19204eebd982e7186135504896303efa72dfb1ff`.
- PR #13: `d224420f0835091089e411dd45d872e47b9cd648`; exact-head CI run `48789613961` passed build, test, repository verification, asset catalog validation and live server/protocol smoke. Seven of nine inline review threads remain unresolved; two are resolved/outdated. Open threads include test-only localhost context and a request to avoid overstating the paused-reader test. Current test is named `PausedReader_TickAndPingPongRemainResponsive`; its docs state it does not measure queue saturation or DropOldest.
- PR #17: `3182e71a020933b1ccead045c455b618fde535f4`; exact-head CI run `48788509982` passed the CI build/test/verifier/catalog/live smoke job. Four of six inline Origin-test review threads remain unresolved. The branch source includes fail-closed browser Origin matching, native no-Origin transport handling, wildcard rejection, and indexed proxy-array parsing. Production proxy CIDRs and browser origins remain deployment-specific and unconfigured.
- PR #14: `e619b302497eea752d1e18a93149566ff1f34501`; CI run `48788779173` passed the .NET build/test/verifier/catalog/live smoke job. Unity Mobile Build run `48788779233` failed; Unity/mobile validation is not passed.
- PR #12: `85519c6a28ae6f5cf218dead34be420f7e09024c`; prior exact-head CI job passed, but Unity Mobile Build failed and Security/OSV/Hadolint had startup failures. It has no recorded submitted review at the last review check.
- PR #18: `ab98b2c3c12274519fbd5d05ffcf88e7ccfbf0f3`; workflow-only PSScriptAnalyzer correction remains draft and requires exact-head execution evidence.
- PR #19: exact-head CI + Policy Gate run `48789895301` passed (44/44 tests plus verifier/catalog/live smoke/YAML validation); branch protection and qualified specialist review remain unverified/manual gates.

### Arena source contract — verified facts and open defect

Read directly from `main` at base SHA `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`:

- `src/ArenaStrike.Core/GameConfig.cs`, blob `7bb814045793744074ecf282617f05ef60dd3422`: 30 Hz, 4000 × 3000 cm (40 m × 30 m), four obstacle AABBs:
  1. [1100, 800, 1400, 1200]
  2. [2600, 800, 2900, 1200]
  3. [1100, 1800, 1400, 2200]
  4. [2600, 1800, 2900, 2200]
- `tests/ArenaStrike.Tests/WorldRulesTests.cs`, blob `be109f44325604f8d580e07db91ef5e08cafb3a1`: checks exactly four obstacles, positive minima, strict interior maxima and valid rectangle extents.
- `src/ArenaStrike.Core/Simulation.cs`, blob `32af01f744bb6774b093c78e0bf92b0cd348dbf7`: player spawn tries eight deterministic positions and checks obstacle overlap plus 300 cm player spacing. However, current main increments player ID and PlayerCount before spawn validation, and does not reject admission if all attempts are blocked/crowded. Respawn similarly falls back to the last candidate. Therefore the arena geometry is verified, but the spawn/respawn safety contract is **not** fully verified.
- `docs/DECISIONS.md`, blob `300786af22ace545de6e946b8819fdc970e71376`: ADR-005 confirms integer centimetres/ticks and deterministic spawn inputs; ADR-006 confirms server authority and client movement prediction. No architecture decision was changed.

### Classification

- PASS: arena dimensions, tick rate and obstacle bounds were read from Core source and the existing world-rule test.
- IN PROGRESS: spawn/respawn placement safety; PR #14 is the candidate change and needs a focused review of transactional capacity handling, all fallback paths and deterministic replay.
- PASS (exact CI job only): PR #13, #14, #17, #19 .NET CI jobs as cited above.
- FAIL: Unity Mobile Build on PR #12 and PR #14 (actual run conclusion failure; not a source-level diagnosis).
- BLOCKED: Security, OSV-Scanner and Hadolint startup failures recur across multiple PRs; the Jobs API exposes no job graph for those runs. This indicates a shared pre-job symptom, but does not prove its root cause.
- BLOCKED: branch protection confirmation, production ingress values, Unity license/device testing and independent specialist reviews.
- NOT RUN: production WSS deployment test, cross-runtime .NET/IL2CPP replay, real-device performance, load/soak and production launch.

### Files changed in this follow-up

- Updated `docs/AGENT_WORK_QUEUE.md` with current open-PR evidence, exact CI IDs, unresolved review threads, verified Core arena geometry and the remaining spawn defect.
- No source code, workflows, dependencies, secrets, infrastructure or production files changed.

### Next bounded work package

Review PR #14's spawn algorithm against the verified main-branch defect. Inspect all player admission and respawn branches, ensure failure does not consume IDs or mutate player counts/state, and ensure deterministic fallback never places a player inside an obstacle or too close to another live player. Keep the PR draft until exact-head tests and independent deterministic-simulation review are complete.


## Spawn failure-path follow-up — 2026-12-11

- Reviewed PR #14's deterministic spawn allocator and found that the previously documented "no valid placement" evidence covered round reset only.
- Added two missing test cases on PR #14:
  - `PlayerJoin_WhenNoValidPlacementExists_RejectsWithoutConsumingIdOrMutatingCount`
  - `TimedRespawn_WhenNoValidPlacementExists_RemainsDeadWithoutPartialMutation`
- Test commit: `68fe812b5c9a397701d87b750345538c656fefd0`; current PR #14 head after its phase-log update: `df9732cac8a104d37e67297b99b14633ad2e2d19`.
- Exact-head .NET CI run `48808299257` was QUEUED at the latest observation; no PASS is claimed for the two new tests yet.
- Unity run `48808299515`: FAIL at the activation-secret preflight. The retrieved log shows Core DLL build PASS (0 warnings/errors), then `HAS_UNITY_LICENSE=false`, `HAS_UNITY_EMAIL=false`, `HAS_UNITY_PASSWORD=false`; EditMode/PlayMode tests were skipped, and Android/iOS jobs were skipped.
- Security `48808301921`, OSV-Scanner `48808306567`, and Hadolint `48808304431`: STARTUP_FAILURE, with empty job lists.
- No production Core implementation, world constants, protocol, workflow, secret, infrastructure or release configuration was changed by this follow-up; the two added tests are on PR #14's existing temporary review branch.
- Acceptance remains open pending exact-head CI and independent simulation review. Unity/mobile, scanner startup, and branch-protection gates remain separately blocked.


## Spawn-test compile failure and correction — 2026-12-11

- Exact-head CI on PR #14 head `df9732cac8a104d37e67297b99b14633ad2e2d19`, run `48808299257`: **FAIL** at the Build step.
- Actual compiler diagnostics: `CS1519: Invalid token '}' in a member declaration` at `AimAndRoundTimerTests.cs(463,5)` and `CS1513: } expected` at `AimAndRoundTimerTests.cs(546,2)`. Test, verifier, catalog and smoke steps were skipped.
- Root cause: the two new test methods had been inserted after the test fixture's closing brace. This was an insertion-boundary error in the test file; no production Core source was changed by the follow-up.
- Corrected the class/namespace brace placement on PR #14 in commit `bf75cf63d5893bc8003815e3a191c2b17412f9a0`. Re-fetched the file from GitHub and confirmed each new test method appears once inside the fixture and the final braces close the method, class and namespace.
- Exact-head CI for `bf75cf63...`: NOT YET OBSERVED at this update. The failed run remains FAIL; no new test pass is claimed.
- The separate Unity failure on `df9732c...` remains a missing-secrets preflight; Core DLL build passed, while Unity Editor tests and Android/iOS jobs were skipped. Security/OSV/Hadolint startup failures remain unresolved.

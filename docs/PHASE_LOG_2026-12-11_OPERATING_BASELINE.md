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

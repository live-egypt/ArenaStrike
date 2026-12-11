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

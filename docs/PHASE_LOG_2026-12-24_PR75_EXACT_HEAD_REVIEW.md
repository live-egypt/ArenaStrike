# Phase Log — PR #75 exact-head audit and backlog checkpoint — 2026-12-24

## Repository state

| Item | Verified value |
| --- | --- |
| Repository | `live-egypt/ArenaStrike` |
| Default branch | `main` |
| Main SHA | `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` |
| Working branch | `integration/phase1-2-unity-ci-convergence-20261222` |
| Working head before this documentation commit | `a5603adff5e69609fb209175249638ecb2a2e6e9` |
| Pull request | [#75 — integration: converge CI security and Unity asset pipeline](https://github.com/live-egypt/ArenaStrike/pull/75) |
| PR state | Open / Draft / not merged |
| PR aggregate | 48 changed files; 146 commits; +1,784 / -693 |
| Open PR count | 46 |

## Goal

Refresh the evidence baseline for the integration branch, identify remaining blockers from the actual latest Actions logs and review threads, and record the next safe work items without merging or changing `main`.

## Exact-head verification

| Check | Status | Evidence |
| --- | --- | --- |
| .NET Release build | PASS | CI run [51417726913](https://github.com/live-egypt/ArenaStrike/actions/runs/51417726913), 0 warnings / 0 errors |
| NUnit | PASS | 44/44 in the same CI run |
| Repository invariants | PASS | Same CI run |
| Asset catalog | PASS | Same CI run |
| Real Kestrel/WebSocket smoke | PASS | Same CI run |
| Policy Gate | PASS | Same CI run |
| Unity EditMode | PASS | 22/22 in [51417726807](https://github.com/live-egypt/ArenaStrike/actions/runs/51417726807) |
| Unity PlayMode | PASS | 1/1, zero failures/skips |
| Gitleaks + zizmor | PASS | Security run [51417726936](https://github.com/live-egypt/ArenaStrike/actions/runs/51417726936) |
| OSV / OSSAR / Defender / DevSkim / Bearer / Hadolint / Syft | PASS at workflow/job level | Runs 51417727650, 51417726850, 51417727023, 51417726857, 51417727091, 51417727041, 51417726885 |
| Codacy | NOT CLEAN / PARTIAL | Run 51417727098, job 158877987794 |
| Android ARM64 IL2CPP APK | NOT RUN | Job skipped |
| iOS IL2CPP Xcode export | NOT RUN | Job skipped |
| Physical-device tests | NOT RUN | No device evidence |
| Human specialist review | NOT RUN | No independent approval recorded |

### Codacy evidence — exact run 51417727098

The workflow/job conclusion is success, but the decoded job log reports:

- 20 issues and 2 analysis errors.
- Checkov: 6 (five workflow_dispatch input findings; one top-level permissions finding).
- Lizard: 11 complexity findings across 8 files.
- Prospector: 2; ShellCheck: 1.
- Semgrep: 0 findings, but one partially scanned file and 7 files skipped by `.semgrepignore`.
- PMD7: one analysis error.
- ShellCheck runtime 0.9.0 is marked outdated; 0.11.0 is required.
- PMD7, Lizard and Checkov were dynamically installed during the run; stable reproducibility is not yet demonstrated.

Disposition: Codacy is not a clean pass. Do not suppress tools or findings. Inspect individual SARIF locations and fix root causes; correct the scanner environment and repeat the exact-head run.

## Review-thread inventory

13 unresolved, non-outdated automated threads were observed:

- 3 DevSkim findings on GitHub secret references in the Unity workflow. These are references to GitHub Secrets, not proof of secret-value exposure.
- 9 DevSkim findings on localhost/loopback literals in URL-policy regression tests. These literals are test data; retain the security regression coverage.
- 1 Checkov finding on manual workflow_dispatch inputs used to gate Android/iOS builds.
- The earlier ClientBootstrap localhost finding is outdated and resolved by automation.

No automated thread is closed by this phase. Each needs source/context disposition; no blanket suppressions.

## Integration risks identified

1. PR #75 removes seven workflows: Bandit, CRDA, Debricked, EthicalCheck, Frogbot, MobSF and SecurityCodeScan. The reason and replacement coverage must be documented per workflow. Mobile-specific scanning must not be assumed equivalent to generic SAST or dependency scanning.
2. The Unity workflow has boolean manual dispatch inputs. Checkov reports them as a policy violation. Evaluate a split-workflow design or formally reviewed policy exception; preserve explicit human gating for expensive platform builds.
3. Review branch filters in Unity/security workflows against ADR-001's main-only integration policy. Remove branch-specific exceptions only after confirming no required workflow trigger depends on them.
4. PR #75 is a large integration candidate (48 paths / 146 commits). Its green CI does not prove every aggregate commit or removed scanner was independently reviewed.
5. Main remains behind the integration candidate. Do not merge merely because PR #75's latest CI is green.

## Scope of this checkpoint

- Inspected repository metadata, main ref, PR #75 metadata, open PR inventory, changed filenames, inline review threads, current branch docs, exact-head CI/Unity/security jobs and the Codacy job log.
- Updated `docs/IMPROVEMENT_ROADMAP.md`, this phase log, and `docs/AI_USAGE_LOG.md`.
- No gameplay/source-code changes, workflow changes, dependency changes, secrets, infrastructure, main branch, PR state, merge, deployment or release action.
- No independent agent execution or human specialist review is claimed.

## Acceptance criteria before PR #75 can leave Draft

- Codacy findings individually triaged; scanner errors fixed; reproducible exact-head run with no partial analysis.
- Removed workflow coverage accounted for with evidence.
- All 13 current review threads dispositioned without hiding findings or weakening tests.
- Android APK and iOS Xcode export completed and artifacts inspected.
- Real Android/iOS device validation completed.
- Cross-runtime deterministic replay hashes verified between .NET and Unity/IL2CPP.
- WebSocket fragmentation, invalid UTF-8, oversized/binary frames, slow readers, disconnect races and reconnect stress covered.
- Latency/jitter/loss/load/soak and mobile performance/thermal/battery baselines recorded.
- Independent human Unity/mobile, security and QA review recorded against the exact final SHA.
- All required checks pass and the maintainer explicitly approves the merge.

## Next step

Build a dependency-aware map of all 46 open PRs, starting with PRs #54, #73 and #75 and their base/head ancestry. Then isolate Codacy's 2 errors and 20 findings into evidence-backed remediation tasks. Keep all changes on a review branch targeting `main`; do not merge or close PRs automatically.


## Follow-up exact-head verification — 2026-12-23 UTC — `05b5ec672f533006589304dc86501bdd5a8c5f34`

- **PASS — CI:** run [51449213689](https://github.com/live-egypt/ArenaStrike/actions/runs/51449213689). Release build 0 warnings / 0 errors; NUnit 44/44; repository verifier, asset catalog, real Kestrel/WebSocket smoke and Policy Gate passed. Smoke confirmed health/info, handshake, pre-join isolation, pending-join disconnect cleanup, duplicate hello idempotency, snapshot/pong, invalid-name rejection and rate limiting.
- **PASS — Unity Editor:** run [51449213666](https://github.com/live-egypt/ArenaStrike/actions/runs/51449213666). EditMode 22/22 and PlayMode 1/1, failed=0, skipped=0. Android ARM64 IL2CPP APK and iOS Xcode export jobs were **SKIPPED / NOT RUN**.
- **PASS at workflow/job level:** Security/Gitleaks/zizmor 51449215254; OSV 51449214291; OSSAR 51449213618; Defender 51449213686; repository DevSkim workflow 51449213658; Bearer 51449213953; Hadolint 51449213921; Syft 51449213694; PSScriptAnalyzer 51449213696. CodeQL dynamic run 51449204913 completed its C#, Python and Actions analysis jobs successfully.
- **NOT CLEAN / PARTIAL — Codacy:** run 51449213706 / job 158986114950. Workflow conclusion success, but decoded log repeats 20 issues and 2 errors: Checkov 6, Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep 0 findings but one partial file and 7 ignored files; PMD7 one error; ShellCheck 0.9.0 outdated versus 0.11.0 requirement. This confirms the prior Codacy problem is persistent, not resolved by a green workflow.
- **FAIL — GitHub Advanced Security code-scanning checks:** Checkov reports 1 error + 1 warning (2 annotations); DevSkim reports 3 errors + 8 notes (11 annotations). The separate DevSkim workflow job is green. Annotation details are not exposed by the connected read surface in this checkpoint; findings remain open and must not be guessed or suppressed.
- PR #75 remains open / Draft. Current aggregate: 49 changed files, 148 commits, +1,899 / -693. Main remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`; 46 open PRs. No human specialist approval, Android/iOS export, device testing, cross-runtime replay, adversarial WebSocket matrix, load/soak or mobile performance/thermal/battery evidence.
- This phase also produced a dependency map of all 46 open PRs. See `docs/PR_BACKLOG_TRIAGE_2026-12-24.md`.
- No merge, branch closure/deletion, main update, deployment, infrastructure change, secret rotation or release action was performed.

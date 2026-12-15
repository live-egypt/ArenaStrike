# ArenaStrike — execution control plan (2026-12-14)

> Status: proposed operating baseline. This document records verified repository state and the order of work; it does not authorize merging, publishing, production deployment, deleting active branches, or generating an APK.

## 1. Verified starting point

| Item | Observed state |
|---|---|
| Default branch | `main` |\n| Branch protection | `main` reports `protected: false`; repository rulesets endpoint returned an empty list. No protection rules are currently visible |
| Main SHA at plan creation | `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` |
| Repository size | 1,083 KB (GitHub repository metadata) |\n| Remote branches | 29 before opening this documentation branch; 30 after creating it |
| Open PRs | 24 before opening this documentation PR; several are based on older main SHAs |
| PR #29 | Draft; Unity Editor compilation/test repair; head `ee73957ee4a959f1dc448df98991b1c2e6bf3f38`; targets `main` |
| PR #30 | Draft; Android launcher-entry correction; head `bb8918103efa135cbb90e3c1dfa97d513c532531`; stacked on PR #29 and must follow it |
| PR #25 | Draft; workflow/security remediation; head `df181502be6b1a6f587a59cc0a17c075df6466e8`; mergeability currently false and its base is stale |
| PR #30 .NET CI | Run `49175155294`: PASS; Release build 0 warnings/errors, NUnit 44/44, repository verifier PASS, asset catalog PASS, live Kestrel/WebSocket smoke PASS |
| PR #30 Unity CI | Run `49175155271`: IN PROGRESS at inventory time; Unity Editor installation still running. No exact-head Unity pass is claimed |
| PR #30 security | Run `49175155336`: FAIL; Gitleaks PASS; zizmor reported 125 findings (24 high, 25 medium, 76 suppressed). This is a repository-wide workflow audit on the PR merge ref, not proof that every finding is introduced by PR #30 |
| APK production | Explicitly opt-in only. No APK was produced by PR #30. Do not dispatch `build_android=true` unless the owner separately asks for an APK build |
| Production release | Not authorized; product remains Prototype / Pre-release |

The inventory is a point-in-time snapshot. Re-check live PR heads, base SHAs, run attempts and job logs before making any integration decision.

## 2. Target repository shape

- One permanent integration branch: `main`.
- Short-lived topic branches exist only while a focused PR is under review.
- Every change enters through a PR to `main`; no direct commits to `main`.
- No stacked PRs unless unavoidable. If a stack exists, document its order and never merge a child before its parent.
- After a PR is merged or deliberately closed, delete its topic branch only after confirming it contains no unique unreviewed work.
- Do not delete a branch merely to make the branch list look clean. First preserve, merge, or explicitly reject its changes.
- Squash merge is the preferred integration method for focused PRs, subject to preserving required audit history and project policy.
- Disable auto-merge for this repository until branch protection and required checks have been verified.

## 3. Delivery workflow

```mermaid
flowchart TD
  A[Inventory main, branches, PRs, issues, CI] --> B[Classify risk and dependencies]
  B --> C[Create one focused topic branch from current main]
  C --> D[Implement smallest safe change]
  D --> E[Run local/static checks where available]
  E --> F[Open draft PR with exact SHA and evidence]
  F --> G[CI: build, tests, repository policy, integration smoke]
  G --> H{All required checks pass?}
  H -- No --> I[Diagnose logs; fix narrowly; rerun exact head]
  I --> G
  H -- Yes --> J[Security and specialist review]
  J --> K{Human approval and branch rules verified?}
  K -- No --> L[Keep draft; record blocker]
  K -- Yes --> M[Human-controlled merge to main]
  M --> N[Verify main SHA and post-merge CI]
  N --> O[Delete merged topic branch; update roadmap and phase log]
```

### Required PR evidence

Each PR must contain:
1. Exact base branch and base SHA, topic branch and head SHA.
2. Scope, files changed, behavior changed, and explicit non-goals.
3. Reproduction evidence for a bug, or measurable requirement for a feature.
4. Exact test commands and CI run IDs; distinguish PASS, FAIL, BLOCKED and NOT RUN.
5. Security impact, dependency/license review where applicable, and rollback path.
6. Required specialist role and the actual review record; never invent approval.
7. Explicit statement if a platform artifact, physical-device check, or manual step was not run.

## 4. Ordered implementation phases

### P0-A — Establish one trustworthy integration baseline
- Re-inventory all open PRs and classify: keep, rebase, split, supersede, or close.
- Compare every PR against current `main`; identify stale base SHAs, overlapping files, duplicate fixes and dependency chains.
- Resolve the workflow/security remediation branch before treating the CI suite as a reliable merge gate.
- Enable branch protection for `main`: require pull requests, at least one human approval, dismiss stale approvals, require the CI/security checks that are confirmed stable, require conversation resolution, block force-pushes and branch deletion, and disable bypass for routine actors. The GitHub branch object currently reports `protected: false` and the repository rulesets endpoint is empty; the connected GitHub tool exposes read-only access here, so an owner/admin must apply these settings in GitHub.
- Acceptance: one current baseline SHA, a documented PR dependency graph, no unexplained overlapping changes, and enforceable human review gates.

### P0-B — Workflow and supply-chain security
- Use the actual zizmor findings as a triage list; fix unsafe triggers, unpinned actions and excessive permissions at their source.
- Keep `persist-credentials: false` on checkout steps that do not need authenticated Git operations.
- Scope `security-events: write` to the job that uploads SARIF, not workflow-wide.
- Review every `workflow_run` consumer for artifact trust, fork-origin behavior, privilege boundaries and untrusted data. Do not assume a successful upstream workflow makes its artifact trusted.
- Verify full 40-character action SHAs against the upstream action repository; document version comments.
- Do not suppress findings just to obtain a green check. A suppression requires a documented reason, owner and expiry/revisit date.
- Repair OSV reusable-workflow startup and other scanners only after checking the vendor's current contract and permissions.
- Verified failure detail: OSV runs `49175745628` (earlier head) and `49175803983` (the corrected plan head `4460d75ee569f95fab3a61363f06f1147fff6bf5`) both failed before executing their scans because the reusable workflow requested deprecated `actions/upload-artifact` v3 (`a8a3f3ad30e3422c9c7b888a15615d19a852ae32`). `main` still references OSV reusable workflow v1.7.1; PR #25 proposes v2.7.1 at `32d3cd482bdadfb38b186c0ad1b031902d55d932` with job-scoped permissions. Treat that as a candidate remediation, not a fix, until exact-head OSV runs pass.
- Acceptance: exact-head Gitleaks, zizmor, OSV, YAML/policy validation and dependency review pass, or each remaining finding is explicitly dispositioned by a qualified reviewer.

### P0-C — Unity Editor and Android launchability
- Complete the exact-head Unity Editor installation and Personal activation run for PR #30.
- Inspect the EditMode and PlayMode XML reports; record test counts and skipped/failed cases.
- Preserve the tested Unity editor version `6000.3.30f1` and validate GameActivity requirements against the Unity 6000.3 documentation.
- Keep Android APK and iOS export manual-only. Do not create an APK as part of routine PR validation.
- When the owner explicitly requests an APK build, inspect the actual compiled manifest for the expected package ID and a single launchable entry; then arrange physical Android installation/launch testing.
- Acceptance: exact-head Unity tests pass; APK manifest test passes only after an explicitly authorized build; physical-device evidence is separately recorded.

### P1-A — Server, protocol and network reliability
- Preserve the authoritative server and deterministic shared Core.
- Expand real Kestrel/WebSocket tests for handshake lifecycle, duplicate hello, disconnect/reconnect, fragmentation, invalid UTF-8, binary frames, oversized payloads, slow readers, queue saturation and concurrent clients.
- Add network impairment tests for latency, jitter, packet loss, reorder and bandwidth constraints.
- Add bounded soak/load runs with memory, queue depth, tick duration, reconnect rate and error-rate measurements.
- Acceptance: repeatable integration/soak results with no ghost players, unbounded queues, leaked tasks or server-authority violations.

### P1-B — Determinism and gameplay correctness
- Add fixed-seed replay fixtures with recorded configuration/input streams and stable state hashes.
- Compare .NET and Unity/IL2CPP outputs using the same fixtures.
- Add property/scenario coverage for spawn contention, collision boundaries, reload interruption, projectile ordering, simultaneous events and bot decisions.
- Do not change tick rate, physics authority, protocol or gameplay balance based only on opinion; require measured evidence and gameplay/network specialist review.
- Acceptance: replay corpus is reproducible and cross-runtime parity is demonstrated for the supported test surface.

### P2 — Mobile quality and content
- Profile representative low/mid-tier Android devices before optimizing; record frame-time percentiles, GC allocations, memory, thermal behavior, battery and APK size.
- Validate iOS export and device behavior separately; an unsigned Xcode export is not a signed or TestFlight-ready release.
- Audit all 2D/3D/audio assets for source provenance, license, attribution, import settings, texture/audio budgets and runtime cost.
- Accept third-party assets/tools only after license and compatibility checks; avoid new runtime SDKs without an ADR.
- Acceptance: device-specific performance baselines, asset provenance register, and QA evidence for supported devices.

### P3 — Release readiness and operations
- Design production WSS termination, trusted proxy configuration, origin policy, authentication, rate limits, metrics, logs, alerts, backup/recovery and incident response.
- Threat-model player identity and data retention before adding persistence or external backend services.
- Publish only through a human-approved release process with immutable artifacts, provenance, staged rollout and rollback.
- Acceptance: security review, load/capacity review, operational runbook, release checklist and explicit human release approval.

## 5. Specialist and tool routing

| Work | Primary evidence/tool | Specialist gate |
|---|---|---|
| Repository, PR and CI | GitHub API / Actions / repository verifier | Maintainer review |
| Workflow security | zizmor, Gitleaks, OSV-Scanner, GitHub Dependency Review, CodeQL | CI/security engineer |
| .NET/Core correctness | .NET SDK, NUnit, deterministic replay and property tests | Simulation engineer |
| WebSocket/server | Kestrel integration tests, load/soak and ingress tests | Backend/network security engineer |
| Unity/mobile | Unity 6000.3 Editor tests, IL2CPP build, Android manifest inspection, device profiling | Unity mobile engineer / QA |
| 3D/audio assets | Asset inventory, provenance and license checks, Unity import validation | Technical artist / audio specialist |
| External research | Official vendor docs first; issue trackers/forums for corroborating real-world defects | Verify claims against reproducible tests |

Connected ChatGPT tools are developer-side helpers, not game-runtime dependencies. Tool availability does not prove provider-account authorization. External agents may propose or implement bounded branch changes, but their output remains untrusted until the diff, tests, licenses and provenance are reviewed.

## 6. Branch and PR consolidation procedure

1. Freeze creation of new branches for duplicate work; first inspect existing PRs.
2. Build a PR matrix containing: PR number, head SHA, base SHA, files, unique commits, CI, security findings, dependency parent and decision.
3. Rebase or retarget only after reviewing the complete diff against the current main SHA. Never force-push over another active contributor's branch without explicit coordination.
4. Integrate foundational security/CI changes before PRs whose required checks depend on those workflows, but only after the security branch is conflict-free and exact-head green.
5. Integrate PR #29 before PR #30. Re-run PR #30 against the resulting main; do not merge its stacked merge ref as a substitute for a normal post-merge check.
6. For overlapping gameplay PRs, select one canonical implementation, cherry-pick only needed commits into a clean branch, and close superseded PRs with a clear explanation.
7. Once a PR is merged or closed and its unique work is accounted for, delete its remote topic branch.
8. Final state: `main` plus only currently active, reviewable short-lived PR branches; no abandoned branches, duplicate PRs or unexplained worktrees.

## 7. Automation boundaries

- Scheduled automation may inventory repository state, run read-only scans, open/update reports and create draft PRs for bounded maintenance.
- Automation must not merge PRs, delete active branches, change secrets, alter billing, publish releases, deploy production, or change infrastructure.
- Any workflow that consumes artifacts from `workflow_run` must validate repository, source branch, workflow identity, conclusion, commit SHA and artifact provenance before privileged use.
- A scheduled workflow is periodic automation, not an always-running autonomous engineer. Every run must be observable and auditable.
- A failing security gate blocks merge until fixed or explicitly reviewed; it must never be bypassed silently.

## 8. Current blockers to close first

1. Exact-head Unity run `49175155271` is still in progress at this snapshot.
2. Security run `49175155336` fails zizmor with repository-wide findings; Gitleaks passes.
3. PR #25 has stale base and `mergeable=false`; its remediation cannot be treated as integrated.
4. PR #30 is stacked on PR #29; maintain this order.
5. `main` is currently unprotected (`protected: false`) and no repository rulesets were returned. An owner/admin must enable protection manually; no write-capable protection API is exposed in this session.
6. Physical Android/iOS device checks have not been performed in the evidence available for this snapshot.
7. No public release or production deployment is approved.

## 9. Change log

- 2026-12-14: Created this execution-control plan from live GitHub repository, PR, branch and Actions evidence. The pre-plan inventory contained 24 open PRs and 29 remote branches. Snapshot SHAs and run IDs are recorded above. No source/runtime code or `main` branch was changed by this document.


## 10. Live revalidation — 2026-12-15

This section supersedes conflicting point-in-time counts and protection statements above. It does not silently rewrite the historical 2026-12-14 snapshot.

| Item | Live observation |
|---|---|
| Default branch | `main` |
| Main HEAD | `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` |
| Main branch protection | GitHub branch object now reports `protected: true`. This confirms a protection object exists; it does not by itself prove the exact required-review/check configuration. |
| Remote branches | 46, including `main` |
| Open pull requests | 38 |
| Repository permission | Connected GitHub identity reports admin/maintain/push |
| Latest PR #49 head | `f0c1a0ff560716c25fdb577640f6493f3f98f930`; OPEN / DRAFT / mergeable |
| PR #49 review | CodeRabbit explicitly reports draft not reviewed; no qualified human approval is recorded in the retrieved PR comments. |

### Current CI evidence

For main HEAD `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`, the retrieved push-event run set contains 17 completed runs: 12 SUCCESS and 5 FAILURE.

Failures:
- CI: run `49111351638`
- Security: run `49111351619`
- Frogbot Scan and Fix: run `49111351634`
- Unity Mobile Build: run `49111351718`
- Unity Cloud License Activation: run `49111351650`

For PR #49 head `f0c1a0ff560716c25fdb577640f6493f3f98f930`:
- PASS: Bandit `49557767912`, Codacy `49557767820`, MobSF `49557767803`, OSSAR `49557767793`, Bearer `49557767778`, Hadolint `49557767759`, DevSkim `49557767755`.
- FAIL: Security/zizmor `49557767864` and OSV-Scanner `49557768323`.
- PASS: mainline .NET/Policy CI for the PR head, run `49557767738`, as recorded in the PR description.
- NOT EVIDENCED: Unity Editor EditMode/PlayMode, Android IL2CPP artifact, iOS export, physical-device validation and specialist sign-off on this exact PR head.

### Consolidation decisions

1. Do not merge all 38 open PRs as a batch. The live set contains stacked PRs, overlapping source edits, duplicate ADR numbers, Dependabot updates, drafts and PRs with failed checks.
2. Preserve Git commit history. A branch is a movable reference; deleting it does not erase commits reachable from `main`, other refs, PR records or GitHub retention. Never rewrite `main` history to make the repository appear to contain one commit.
3. The intended clean end state is one permanent protected branch (`main`) plus temporary topic branches only while their PRs are active. Delete a topic branch only after its unique work is merged or explicitly rejected and all evidence is retained.
4. Keep PR #49 as the dependency/license consolidation candidate, but it is not merge-ready: Security and OSV are failing, it is draft, and no qualified human review is recorded.
5. Resolve the security workflow findings and OSV reusable-workflow startup failure on a single current head before treating security CI as a reliable merge gate. Do not suppress findings merely to turn checks green.
6. Reconcile the Unity chain (#29 then #30) with workflow-security fixes before any integration. Do not merge the child first; APK generation remains opt-in and requires separate authorization.
7. Resolve the duplicated ADR-016 proposals (#42/#48) and the unrelated commercial licensing proposal (#27) by assigning unique ADR numbers and preserving proposal status until the architecture owner approves.
8. Reconcile shared append-only `docs/AI_USAGE_LOG.md` changes in chronological order. Never overwrite or drop another PR's evidence.
9. For every PR, record base/head SHA, changed paths, unique commits, overlap/dependency edges, exact-head checks, unresolved review threads, specialist role and actual review evidence before choosing merge/split/rebase/close.
10. Only after all accepted PRs are integrated and post-merge checks pass should merged topic branches be deleted. Closed/superseded PR records and commit history remain as audit evidence.

### Updated execution workflow

```mermaid
flowchart TD
  A[Freeze new duplicate work] --> B[Snapshot main, 46 branches, 38 PRs, issues and CI]
  B --> C[Build PR dependency and file-overlap graph]
  C --> D[Classify each PR: retain, rebase, split, supersede, reject]
  D --> E[Repair security/OSV CI on one exact head]
  E --> F[Revalidate required .NET and security checks]
  F --> G[Integrate foundational changes through reviewed PRs]
  G --> H[Integrate server/Core changes in dependency order]
  H --> I[Integrate Unity chain parent before child]
  I --> J[Run post-merge CI and platform validation]
  J --> K[Specialist review and release-gate evidence]
  K --> L[Delete only merged or explicitly rejected topic refs]
  L --> M[Verify one permanent protected main branch]
```

### Current gate status

| Gate | Status | Reason |
|---|---|---|
| Live repository inventory | PASS | Main SHA, branch list, open PR list and recent run set retrieved from GitHub |
| Main branch protected flag | PASS | GitHub branch object reports `protected: true`; exact required-rule configuration still needs verification |
| Main CI | FAIL | 5 of 17 retrieved push runs failed, including CI, Security and Unity workflows |
| PR #49 CI/security | FAIL | Security and OSV failed on exact head |
| PR #49 specialist review | BLOCKED | Draft PR; no qualified human review record found |
| Cross-platform Unity/device evidence | NOT RUN / NOT EVIDENCED | No exact-head Android/iOS/device proof in the current evidence set |
| Bulk merge/delete | BLOCKED | Conflicting/stacked work and failed gates; no safe basis for batch integration or branch deletion |

**Next action:** create the complete PR dependency matrix and resolve the security/OSV failures first. No merge, branch deletion, commit-history rewrite, release or deployment is part of this update.


## 11. Exact-head CI diagnosis and integration candidate — 2026-12-15

### Current control PR #32 head

- Head: `af32504ffb6e038202af1f290784388da1287522`.
- CI: PASS, run `49592025229`.
- Security: FAIL, run `49592025267`.
- OSV-Scanner: FAIL, run `49592026355`.
- Other retrieved security checks: Bandit, DevSkim, Defender, OSSAR, Codacy, Bearer, MobSF, Hadolint and Syft passed in this run set.
- zizmor job `152711765261`: Gitleaks job passed; zizmor failed with 149 findings (29 medium, 32 high, 88 suppressed). Examples include unpinned actions in `ossar.yml`, `scorecard.yml`, `securitycodescan.yml`, and `unity-license.yml`; broad workflow-level `security-events: write` in `osv-scanner.yml`; and checkout credential persistence warnings in `powershell.yml`, `securitycodescan.yml` and `unity-license.yml`. Do not suppress these findings to force green.
- OSV job `152711751865` failed during runner setup, before the scan. The log confirms the upstream reusable workflow resolved deprecated `actions/upload-artifact@v3` (commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`). This is a toolchain startup failure, not a vulnerability finding in ArenaStrike.

### PR #25 candidate — verified current head

- Branch: `ci/pin-actions-fix-recurring-20261212`.
- Head SHA: `6b3b8e34536bb030eb6c54631a6e7a20e9d1acc6`.
- PR state: OPEN / DRAFT; base `main`; mergeable flag returned true.
- Exact-head checks retrieved for this SHA:
  - PASS Security: run `49351919368`.
  - PASS OSV-Scanner: run `49351920201`.
  - PASS CI: run `49351919467`.
  - PASS OSSAR: run `49351919570`.
  - PASS PSScriptAnalyzer: run `49351919387`.
  - PASS Syft, Codacy, Hadolint, Bearer, DevSkim, MobSF and Defender: runs `49351919485`, `49351919917`, `49351919689`, `49351919541`, `49351919413`, `49351919570` and `49351919591` respectively (workflow list includes the named checks; verify individual job details before merge).
  - FAIL Unity Mobile Build: run `49351919522`; must be diagnosed separately and cannot be represented as a green overall PR.
- PR #25 updates the OSV reusable workflow from v1.7.1 to the verified candidate v2.7.1 commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`, and its own exact-head OSV run passes. It also addresses multiple workflow security findings.
- PR #25 and PR #49 both change `.github/workflows/unity-license.yml`. This is a confirmed file overlap. PR #49 additionally changes dependency/license governance files. Do not merge either blindly or overwrite one branch with the other.

### Integration decision

PR #25 is the strongest currently evidenced candidate for the first security/CI remediation wave because its exact head passes Security, OSV and .NET CI, while the current control PR head reproduces both failures. It remains draft and Unity Mobile Build fails. Before any merge:
1. Inspect the complete Unity failure log on run `49351919522`.
2. Reconcile the shared `unity-license.yml` change with PR #49, preserving the verified action pins and license activation behavior.
3. Obtain actual human maintainer/security review and resolve review threads.
4. Re-run the complete required suite on the final exact head after any reconciliation.
5. Only then consider human-controlled merge into protected `main`.

No merge, branch deletion or force-push was performed by this update.


## 12. Unity CI root cause — PR #25 exact-head run

The Unity failure on PR #25 is now diagnosed from job logs, not inferred:

- Workflow run: `49351919522`.
- Job: `Unity EditMode and PlayMode tests`, job ID `151875212751`.
- `tools/build-core-dll.sh`: PASS; Unity Core DLL built with 0 warnings and 0 errors.
- Secret-name validation: FAIL before Unity Editor tests started.
- Runner reported `HAS_UNITY_LICENSE=false`, `HAS_UNITY_EMAIL=false`, `HAS_UNITY_PASSWORD=true`. Secret values were not printed or accessed.
- EditMode/PlayMode tests: SKIPPED.
- Android APK and iOS Xcode jobs: SKIPPED.

This is a repository Actions secret configuration blocker, not a C# compilation failure and not evidence of a Unity license rejection by the Editor.

### Owner action required

In GitHub repository Settings → Secrets and variables → Actions, verify that the repository-level secret names expected by the selected workflow exist:
- `UNITY_LICENSE`
- `UNITY_EMAIL`
- `UNITY_PASSWORD`

The run only confirms that `UNITY_PASSWORD` is present. It does not confirm the values are correct. Never paste secret values into chat, issues, PRs or logs. If the account's sign-in identifier is stored under `UNITY_USERNAME`, the workflow currently does not treat that name as an alias for `UNITY_EMAIL`; update the secret name in GitHub or make a separately reviewed workflow compatibility change. The workflow requires a Unity license payload as well; successful activation in a separate workflow does not prove that `UNITY_LICENSE` is available to this workflow.

After confirming secret names, rerun PR #25 checks on the same code head. Unity Editor test execution must complete and XML reports must be inspected before the Unity gate can be marked PASS. APK/iOS jobs remain skipped unless their explicit build inputs are enabled and authorized.

**No secret values were read, changed, printed or requested.**


## 13. Revalidation of this control PR — 2026-12-15 18:32 UTC

This is an append-only correction to the earlier snapshots. The PR head was re-read from GitHub immediately before this entry.

- PR: #32, OPEN / DRAFT.
- Exact head: `685dc52859d8416e86ce7c31c205a0b83c93520c`.
- Base: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- GitHub mergeability: `mergeable=true`; merge state remains `blocked`. This is not merge approval.
- Changed files: 2; additions: 314; deletions: 0.
- Human review: CodeRabbit posted that the draft PR was not reviewed; no qualified human approval was found in the retrieved discussion.

### Exact-head workflow results

For head `685dc52859d8416e86ce7c31c205a0b83c93520c`:

| Workflow | Run | Result | Evidence |
|---|---:|---|---|
| CI | 49616000599 | PASS | Completed successfully |
| Gitleaks | 49616000613 | PASS | Security run's Gitleaks job succeeded |
| zizmor | 49616000613 | FAIL | Job `152797986236`; 149 findings: 29 medium, 32 high, 88 suppressed |
| OSV-Scanner | 49616001880 | FAIL | Job `152797988929` failed during setup before scan |
| OSSAR | 49616000923 | PASS | Completed successfully |
| DevSkim | 49616000909 | PASS | Completed successfully |
| Bandit | 49616000783 | PASS | Completed successfully |
| Bearer | 49616000590 | PASS | Completed successfully |
| Codacy Security Scan | 49616000585 | PASS | Completed successfully |
| Hadolint | 49616000672 | PASS | Completed successfully |
| MobSF | 49616000636 | PASS | Completed successfully |
| PSScriptAnalyzer | 49616000581 | PASS | Completed successfully |
| Syft SBOM | 49616000704 | PASS | Completed successfully |
| Microsoft Defender for DevOps | 49616000638 | IN PROGRESS at retrieval | No final result claimed |

The zizmor findings are not a generic failure: the exact log identifies unpinned action references in `.github/workflows/securitycodescan.yml` and `.github/workflows/unity-license.yml`, plus a checkout credential-persistence warning and additional findings in the same repository-wide workflow audit. These require source-level remediation and exact-head reruns; do not add blanket suppressions.

The OSV job failed before the scanner executed. Its setup log explicitly rejects deprecated `actions/upload-artifact` commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32` from the resolved reusable workflow. This is an upstream reusable-workflow/toolchain failure, not an ArenaStrike vulnerability result.

### Branch-protection interpretation correction

The current GitHub branch endpoint reports `protected: true`, while its embedded legacy `protection.enabled` field reports `false` and exposes no required status-check contexts. The repository rulesets query previously returned an empty list. Therefore the defensible conclusion is: a protected flag/object is present, but the exact enforcement of required PR reviews and required checks is NOT VERIFIED from the available read responses. The earlier sentence claiming simply `protected: false` is superseded by this more precise observation. An administrator must inspect Settings → Branches / Rulesets and confirm the effective rules; do not infer enforcement from the flag alone.

### Next actions

1. Keep PR #32 draft; its documentation is useful but the exact-head security and OSV checks fail.
2. Do not fold PR #25 or PR #49 into this documentation PR. Reconcile their overlapping Unity workflow changes in a dedicated security/CI branch.
3. Re-run OSV after the reusable-workflow version is corrected, and rerun zizmor after pinning the remaining actions and tightening checkout permissions.
4. Verify final Microsoft Defender result and exact-head PR #25 workflow state before selecting the CI remediation candidate.
5. Obtain qualified human review before any merge. No merge, branch deletion, force-push, secret change or deployment was performed in this revalidation.


## 14. CI rerun after section 13 — 2026-12-15 18:35 UTC

The new documentation commit `4c0aaccd06d2c7821cdf282837bd7abf401cec4d` triggered a fresh workflow set. This section records those exact-head results.

| Workflow | Run | Result |
|---|---:|---|
| PR #32 aggregate | 49616516458 | PASS |
| CI | 49616524276 | PASS |
| Gitleaks (Security run) | 49616524172 | PASS |
| zizmor (Security run) | 49616524172 | FAIL |
| OSV-Scanner | 49616524818 | FAIL before scan |
| OSSAR | 49616524262 | PASS |
| DevSkim | 49616524253 | PASS |
| Bandit | 49616524206 | PASS |
| Bearer | 49616524309 | PASS |
| MobSF | 49616524291 | PASS |
| Syft SBOM | 49616524286 | PASS |
| Hadolint | 49616524166 | PASS |
| Codacy Security Scan | 49616524145 | PASS |
| PSScriptAnalyzer | 49616524334 | PASS |
| Microsoft Defender for DevOps | 49616524322 | PASS |

Security job IDs: zizmor `152799872429`, Gitleaks `152799873248`. OSV job ID: `152799874532`.

The new zizmor log reproduces 149 findings (29 medium, 32 high, 88 suppressed). Specific live examples include unpinned `actions/checkout@v4`, `microsoft/setup-msbuild@v1.0.2`, and `github/codeql-action/upload-sarif@v3` in `.github/workflows/securitycodescan.yml`; and unpinned checkout, setup-dotnet and Buildalon actions in `.github/workflows/unity-license.yml`. It also reports `artipacked` because the Unity workflow checkout does not set `persist-credentials: false`. These findings remain unresolved on this PR head.

OSV again failed before scanning because the resolved reusable workflow attempts to use deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. The failure is reproducible on this exact head; do not label it a clean vulnerability scan.

### Main protection enforcement — verified limitation

The live branch endpoint response contains both `protected: true` and a legacy protection object with `enabled: false`, `enforcement_level: off`, and empty required-check contexts. This API response does not demonstrate active required-check enforcement. Until an administrator verifies the effective rules in repository Settings, record required-review and required-check enforcement as **NOT VERIFIED**, not PASS.

### PR #25 and PR #49 exact-head status rechecked

- PR #25 remains OPEN / DRAFT at `6b3b8e34536bb030eb6c54631a6e7a20e9d1acc6`. Its retrieved checks remain Security PASS, OSV PASS and .NET CI PASS, but Unity Mobile Build FAIL (run `49351919522`). The Unity job fails during secret-name validation before Editor tests; Unity EditMode/PlayMode and platform builds were skipped. No newer run was present for that exact SHA.
- PR #49 remains OPEN / DRAFT at `f0c1a0ff560716c25fdb577640f6493f3f98f930`. Its Security and OSV runs remain FAIL; .NET CI and the retrieved static/security tools pass. No newer run was present for that exact SHA.
- Both PRs still modify `.github/workflows/unity-license.yml`; this overlap must be reconciled in a dedicated code PR, not by mixing runtime changes into this documentation PR.

No merge, branch deletion, force-push, secret change or deployment was performed. PR #32 remains a documentation/control draft and is not merge-ready while its security and OSV checks fail.


## 15. Exact-head revalidation and active main ruleset — 2026-12-15 19:08 UTC

This section supersedes earlier branch-protection interpretations where they conflict with the live ruleset response. The legacy branch-protection endpoint still reports an inconsistent disabled/empty object, but the repository Rulesets API now returns an active ruleset that explicitly targets `refs/heads/main`.

### Effective ruleset evidence

Ruleset **Protect main** (ID `29515733`) reports `enforcement: active` and includes:
- Pull requests required, at least **1 approving review**, stale approvals dismissed, CODEOWNERS review required, last-push approval required, and review-thread resolution required.
- Required status checks with strict policy: `Codacy Security Scan`, `DevSkim`, `Policy Gate`, `Run hadolint scanning`, `bandit`, `build-test-verify-smoke`, `gitleaks`, and `scan-pr / osv-scan`.
- Branch deletion and non-fast-forward updates prohibited.
- No bypass actors listed.

This is positive API evidence of an active main ruleset. The legacy branch-protection endpoint's `enabled: false` field is not the effective ruleset representation and must not be used alone to claim that protection is absent. A repository administrator should still verify the GitHub UI's effective policy and CODEOWNERS coverage.

### PR #32 exact-head CI — `c6956e9dc84f7705b9ed9ed877fe48b626c48b98`

| Workflow / job | Run | Result |
|---|---:|---|
| CI | 49623515974 | PASS |
| Bandit | 49623515907 | PASS |
| Bearer | 49623515893 | PASS |
| Hadolint | 49623515969 | PASS |
| PSScriptAnalyzer | 49623515847 | PASS |
| Codacy Security Scan | 49623515857 | PASS |
| MobSF | 49623516036 | PASS |
| Syft SBOM | 49623515812 | PASS |
| DevSkim | 49623515992 | PASS |
| OSSAR | 49623515831 | PASS |
| Microsoft Defender for DevOps | 49623515864 | PASS |
| Security / Gitleaks | 49623516134 | PASS |
| Security / zizmor | 49623516134 | FAIL |
| OSV-Scanner | 49623516887 | FAIL before scan |

The exact-head zizmor job (job `152824963898`) reports **149 findings: 29 medium, 32 high, 88 suppressed**. The actionable examples include unpinned actions in `.github/workflows/securitycodescan.yml` and `.github/workflows/unity-license.yml`, plus checkout steps without `persist-credentials: false`. Do not suppress these findings or weaken the audit policy.

The OSV job (job `152824966353`) fails during action preparation because the resolved reusable workflow references deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. The scanner never starts; this is **BLOCKED/FAIL at workflow setup**, not a clean vulnerability result.

### PR #25 / PR #49 recheck

- PR #25 remains OPEN / DRAFT at `6b3b8e34536bb030eb6c54631a6e7a20e9d1acc6`. Exact-head Security, OSV and .NET CI runs remain PASS (runs `49351919368`, `49351920201`, `49351919467`); Unity Mobile Build remains FAIL (run `49351919522`). Its Unity secret preflight fails before Editor tests because `UNITY_LICENSE` and `UNITY_EMAIL` are absent while `UNITY_PASSWORD` exists. EditMode/PlayMode, Android and iOS jobs are skipped. Do not request or expose secret values; the owner must verify the exact secret names and valid license payload in repository settings.
- PR #49 remains OPEN / DRAFT at `f0c1a0ff560716c25fdb577640f6493f3f98f930`. Security and OSV remain FAIL (runs `49557767864`, `49557768323`); CI run `49557767738` and the retrieved static/security scans pass. It overlaps PR #25 in `.github/workflows/unity-license.yml` and is not merge-ready.

### Decision and next gate

1. Keep PR #32 draft: the documentation accurately records the current evidence, but zizmor and OSV still fail on its exact head.
2. Do not merge PR #25 or #49 until the Unity workflow overlap is reconciled, Unity tests/platform jobs actually execute, and qualified review is obtained.
3. Remediate workflow pins/checkout permissions and the upstream OSV reusable-workflow compatibility in a dedicated, narrowly scoped branch; verify upstream action commit SHAs before editing.
4. No main changes, merges, branch deletion, force-push, secret changes, releases or deployments were performed in this revalidation.

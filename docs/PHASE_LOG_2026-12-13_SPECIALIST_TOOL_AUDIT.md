# Phase Log — Specialist Tool and Exact-Head CI Audit

**Date:** 2026-12-13  
**Repository:** `live-egypt/ArenaStrike`  
**Branch:** `automation/phase3-ops-baseline` (PR #15)  
**Main baseline:** `4696443740b395a569613226456a4a460edf2bce`  
**PR #15 source head before this documentation batch:** `bcd9a49595914f511f6e3eb4bb5232bffef17fb8`  
**Scope:** Read-only repository/PR/CI/security/tool audit, followed by documentation-only updates on the existing PR #15 branch.

## Objective
Revalidate the actual repository state, identify root causes behind failing CI/security workflows, verify relevant specialist tools without spending credits or generating unapproved assets, and update the operational queue, capability matrix and roadmap.

## Repository state
- Default branch: `main`; current main SHA at audit start: `4696443740b395a569613226456a4a460edf2bce`.
- PR #15: OPEN / DRAFT, head `bcd9a49595914f511f6e3eb4bb5232bffef17fb8`, base `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- Compare `main...automation/phase3-ops-baseline`: DIVERGED, 39 commits ahead / 24 behind, merge-base `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1`.
- Open PR search: 21 results (#3, #5–#15, #17, #20–#22, #24–#28).
- PR #15 review submissions: none; inline review threads: none. CodeRabbit only posted a draft-not-reviewed notice.
- No merge, main-branch write, branch deletion, release, deployment, infrastructure change, secret change or PR closure was performed.

## CI evidence on exact PR #15 head
| Check | Status | Evidence |
|---|---|---|
| CI + Policy Gate | PASS | Run 49059674743; Policy Gate, YAML validation, .NET Release build/tests, repository invariants, asset catalog validation and real Kestrel/WebSocket smoke all succeeded. |
| Security | FAIL | Run 49059674758; Gitleaks PASS, zizmor failed with exit code 14. |
| OSV-Scanner | FAIL | Run 49059674980; job setup rejected deprecated upload-artifact v3 embedded in the old reusable workflow; scanner never ran. |
| Hadolint | PASS | Run 49059674705. |
| PSScriptAnalyzer | PASS | Run 49059674684. |
| Syft, Bandit, DevSkim, Codacy, Bearer, MobSF, OSSAR, Defender | PASS (execution only) | Runs 49059674791, 49059674662, 49059674704, 49059674668, 49059674686, 49059674800, 49059674785, 49059674708. |

## Root-cause findings
### OSV reusable workflow
The OSV job log identifies deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32` inside the reusable workflow pinned by main. This is a workflow startup failure, not an OSV vulnerability result. PR #22 upgrades the reusable workflow to v2.7.1 commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`; its exact-head run 48950137293 completed scans and uploads successfully. However, PR #22 also deletes CRDA, Debricked and Frogbot workflows and Security still fails (48950136774). Do not adopt the whole PR as an OSV-only fix.

### Zizmor
Run 49059674758 uses zizmor v1.33.1 and reports 145 findings, including 31 high and 29 medium, with 85 suppressed and 29 unsafe fixes. Confirmed examples:
- `dangerous-triggers` on `.github/workflows/appknox.yml` due to `workflow_run`.
- `unpinned-uses` in `securitycodescan.yml` and `unity-license.yml`.
- `excessive-permissions` in `securitycodescan.yml`.
- `artipacked` warnings where checkout credentials persist.
No bulk autofix, suppression, permission broadening or check disabling was performed.

## Cross-PR exact-head snapshot
- PR #17: CI PASS 49008642782; OSV PASS 49008643257; Security FAIL 49008642907; six current DevSkim review threads remain unresolved.
- PR #14: CI PASS 49002016196; Unity Mobile Build FAIL 49002016255; Security FAIL 49002016240; OSV FAIL 49002016921.
- PR #21: no exact-head workflow runs returned for `544618c1b96f55130e307f81b92e5356b997f8ec`; two unresolved DevSkim threads flag token-like strings in workflow files. Predecessor Editor test success is not current-head or mobile-build evidence.
- PR #22: OSV PASS 48950137293 and CI PASS 48950136933; Security FAIL 48950136774; removes three additional workflows.
- PR #24: Dependency Review PASS 48950145111 and CI PASS 48950145190; Security FAIL 48950145082; OSV FAIL 48950145410.
- PR #25: 27 files changed, mergeable=false, no exact-head Actions runs returned for `df181502be6b1a6f587a59cc0a17c075df6466e8`.
- PR #28: AssetCoroner PASS 49010352326 and CI PASS 49010352318; Security FAIL 49010352308; OSV FAIL 49010352668.
- PR #27 remains a Proposed licensing ADR; no legal review or licensing change is recorded.

## Specialist tools and dependency checks
- Security Advisory Scout skill and callable package checker used for four NuGet versions: NUnit 5.0.0, NUnit3TestAdapter 6.3.1, Microsoft.NET.Test.Sdk 18.12.0, NUnit.Analyzers 4.15.0. No advisory records were returned. OSV's fuzzy matching applies; this is not a security guarantee.
- Vibe Code Security Reviewer AI-application-security skill loaded for review guidance; no callable reviewer tool was exposed, so no external review is claimed.
- QtMesh Cloud project lookup succeeded, but the ArenaStrike project has no scan data and zero files/models scanned. No scan or quality-gate change was made.
- CodeAgent Mobile listed only managed wallet-backed agents, with no linked agent and no active sessions. No agent was dispatched and no wallet credits were spent.
- No asset-generation provider was invoked. USD 0 cost ceiling and lack of approved pilot brief/provenance remain in force.

## Files changed
Documentation only, on `automation/phase3-ops-baseline`:
- `docs/AGENT_WORK_QUEUE.md`: current exact-head run evidence, confirmed OSV/zizmor root causes, PR portfolio, tool status and revised work-package state.
- `docs/PLUGIN_CAPABILITY_MATRIX.md`: live callable-tool verification and explicit limits.
- `docs/IMPROVEMENT_ROADMAP.md`: updated P0/P1 execution order and blockers.
- This phase log: audit evidence and acceptance boundaries.

No source code, workflow, package, Unity project, secret, infrastructure or runtime file was modified.

## Risks and unresolved gates
- PR #15 remains 39 ahead / 24 behind main; documentation CI passing does not resolve divergence.
- Zizmor still fails and requires per-workflow security review.
- OSV fix is identified and tested on PR #22, but no isolated remediation commit has been accepted.
- Ingress specialist review and DevSkim thread disposition remain open.
- Unity exact-head and mobile build evidence remains incomplete; Android IL2CPP, iOS export and device tests are NOT RUN/BLOCKED.
- QtMesh has no asset evidence; generation and production import remain blocked.
- 21 open PRs remain to disposition; branch protection/human review gates are not verified.
- Release/deployment remains BLOCKED and NOT AUTHORIZED.

## Acceptance criteria for next phase
1. One small workflow PR isolates the OSV reusable-workflow update and validates exact-head scan execution.
2. Zizmor findings are triaged and remediated without suppressions or unsafe autofixes; rerun Security to PASS.
3. PR #15 branch history is reconciled only after owner-approved disposition; do not merge automatically.
4. PR #17/#14 obtain qualified independent reviews and close review threads with evidence.
5. PR #21 exact-head Editor tests pass before Android IL2CPP/iOS export and physical-device validation.
6. Asset production starts only after approved brief, source provenance and numeric cost ceiling.

## Next action
Prepare a single isolated CI remediation change based on the verified OSV v2.7.1 reusable workflow, then address zizmor findings file-by-file on an approved short-lived PR. Keep all existing security gates enabled.


## OSV coverage correction — 2026-12-13

A deeper read of the successful PR #22 OSV job log changes the interpretation of run 48950137293:

- The v2.7.1 reusable workflow did start a runner, pull the scanner image and execute its scan steps.
- The scanner reported zero packages in the server/Core/test project files, skipped centrally managed PackageVersion entries because they had no inline Version attribute, and ended with `No package sources found` / exit code 128.
- The reporter then reported missing old/new result files; it printed `No issues found`, but the expected scan result JSON files were absent. The job wrapper nevertheless concluded success and uploaded a minimal SARIF artifact.
- The repository uses Central Package Management in `Directory.Packages.props`; the test project declares unversioned `PackageReference` entries and no committed NuGet lockfile was found in the scanner log.
- Therefore PR #22 proves the reusable workflow can start and upload SARIF, **not** that dependency analysis completed. Reclassify its OSV outcome as **BLOCKED / INCOMPLETE COVERAGE**, not a vulnerability-clean PASS.
- PR #9's v2.7.1-only update still had `startup_failure` with zero job records. That run remains a separate pre-job failure; no root cause is established for it.
- Do not mark OSV green until a lockfile-aware scan demonstrably enumerates the actual NuGet dependency graph and produces old/new result files. A safe follow-up should generate/commit NuGet lockfiles from the real .NET restore (without inventing versions), keep base-branch absence handling explicit, and make missing scan results fail closed. The four manual package-version queries in this phase are limited evidence, not a substitute for full dependency scanning.

# ArenaStrike — Agent Work Queue

**Status:** Operational task ledger; no external task dispatch is implied.
**Updated:** 2026-12-11
**Tracking branch:** `automation/phase3-ops-baseline` (PR #15)
**Architecture authority:** `docs/DECISIONS.md`
**Companion:** `docs/PLUGIN_CAPABILITY_MATRIX.md`

## Operating rules

- This file is the single task queue for agent/plugin work. The capability matrix describes tool fit; it does not authorize invoking every provider.
- One active bounded work package at a time unless tasks have independent outputs and non-overlapping paths.
- Owners below are accountable roles, not claims that a named person or external provider accepted an assignment.
- Provider availability, license, endpoint/schema, credits, estimated cost and output rights must be checked before use.
- Cost ceiling is **USD 0 until the project owner explicitly approves a numeric ceiling**. No paid generation, purchases, fabrication, or hosted jobs are authorized.
- External outputs are untrusted. A different reviewer must accept them; the producer cannot self-approve.
- No task may change Core/server authority, protocol, dependencies, infrastructure, secrets, deployment or release without the required ADR and human authorization.
- Evidence must identify exact source SHA, asset checksum, command, result and date. Use PASS / FAIL / BLOCKED / NOT RUN.

## Queue

| ID | Priority / status | Accountable role | Scope / allowed paths | Dependencies | Deliverable and acceptance evidence | Cost / approval | Independent review |
|---|---|---|---|---|---|---|---|
| AS-ORCH-001 | P0 / IN PROGRESS | Repository Orchestrator | GitHub metadata, PRs, branches, CI; no writes to `main` | None | Current branch/PR/head/review/CI inventory; exact-SHA run links; open blockers | $0; read-only | Maintainer verifies PR disposition |
| AS-GOV-002 | P0 / BLOCKED | Governance Lead | PR #19 and governance docs only | AS-ORCH-001 | Exact-head Policy Gate + CI evidence; branch-protection and human-review confirmation | $0 | Repository administrator + qualified human reviewer |
| AS-CI-003 | P0 / BLOCKED | CI/Supply-chain Engineer | Workflow diagnosis only; no suppressions or permission broadening | AS-ORCH-001 | Root cause or GitHub Support evidence for Security, OSV-Scanner and Hadolint startup failures; exact-head rerun | $0 | Security/CI specialist |
| AS-ARCH-004 | P0 / NOT RUN | Simulation Architect | Read-only Core/world rules and ADR review | AS-GOV-002 | Verified arena dimensions, obstacles, spawn/collision contract and Unity visual boundary; cite source paths/tests | $0 | Deterministic simulation specialist |
| AS-ENV-005 | P1 / BLOCKED | Environment Art Director | Design brief only; no Unity production assets | AS-ARCH-004 | Dimensioned blockout, route/sightline/spawn proposal, visual references and approval record | $0 concept-only; no paid generation | Art Director + gameplay designer |
| AS-ART-006 | P1 / BLOCKED | Asset Production Lead | Asset manifest and art direction docs | AS-ENV-005 | Stable asset IDs, target budgets, source/provenance plan and owner-approved first batch | $0; numeric ceiling required before paid work | Technical artist + rights reviewer |
| AS-MESH-007 | P1 / BLOCKED | 3D Asset Specialist | Isolated asset workspace only; no production Unity scene | AS-ART-006 | One editable pilot source + export, dimensions/pivot/scale, topology/UV/material report, license and SHA-256 | No paid generation until explicit ceiling approval | Independent technical artist + rights reviewer |
| AS-UNITY-008 | P1 / BLOCKED | Unity Integration Engineer | Disposable validation project/scene only | AS-MESH-007; Unity license configured by maintainer | Import log, prefab candidate, editor test results, Android IL2CPP/iOS and device evidence | $0; no license secrets shared in chat | Unity/mobile specialist + QA |
| AS-SEC-009 | P0 / IN PROGRESS | Security Lead | Read-only workflow/dependency/source review | AS-ORCH-001 | Finding ledger with exact evidence and remediation; no scanner suppressions | $0 | Independent security specialist |
| AS-OPS-010 | P1 / NOT RUN | Operations Engineer | Documentation and read-only diagnostics | AS-CI-003; hosting topology supplied by owner | WSS/proxy/origin/rate-limit/observability/incident evidence; no guessed CIDRs/origins | $0; no infrastructure changes | SRE/security specialist |
| AS-RELEASE-011 | P0 / BLOCKED | Human Maintainer | Release checklist only | All P0/P1 gates | Explicit human release authorization and immutable image digest evidence | Not applicable | Owner + required specialists |

## Current evidence snapshot — 2026-12-11

### Repository and pull requests

- Repository: `live-egypt/ArenaStrike`; default branch: `main`; connected GitHub permissions report push/admin, but no merge or main write was performed in this phase.
- PR #15: open, draft; head `f9b9876147a62ad4399600710df0b49c4f15cf3f`; base `main` at `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- PR #19: open, draft; head `19204eebd982e7186135504896303efa72dfb1ff`; base `main` at `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- PR #15 and #19 currently show no submitted reviews and no inline review threads. CodeRabbit comments explicitly say draft PRs were not automatically reviewed; these are not approvals.
- Branch protection remains BLOCKED / NOT VERIFIED: the prior connected API attempt returned 403; repository rulesets returned empty and do not establish classic protection state.

### Exact-head CI

| PR / head | Check | Result | Evidence |
|---|---|---|---|
| #15 / `f9b9876147a62ad4399600710df0b49c4f15cf3f` | CI build/test/invariants/catalog/real protocol smoke | PASS | Run 189 / ID `48802370787`; job `build-test-verify-smoke` completed successfully |
| #15 / same | Bandit, Bearer, Syft, PSScriptAnalyzer, OSSAR, MobSF, Codacy, DevSkim, Defender | PASS (execution only) | Runs `48802370869`, `48802370911`, `48802371280`, `48802371004`, `48802370689`, `48802370888`, `48802370849`, `48802370655`, `48802370918` |
| #15 / same | Security, OSV-Scanner, Hadolint | BLOCKED | Runs `48802376402`, `48802378411`, `48802374286`; each is `startup_failure` and the Jobs API returns zero jobs. No job logs exist through the connector; root cause is unknown. |
| #19 / `19204eebd982e7186135504896303efa72dfb1ff` | CI + Policy Gate + workflow YAML validation | PASS | Run ID `48789895301`; 44/44 tests, verifier, catalog, real server/WebSocket smoke, Policy Gate, and 25 workflow YAML files |
| #19 / same | Security, OSV-Scanner, Hadolint | BLOCKED | Runs `48789895203` is not a security workflow; Security workflow startup issue was observed on PR #15; OSV `48789901848` and Hadolint `48789899681` each have zero jobs. Do not infer their root cause. |

The zero-job signature proves these checks did not reach a runner or execute their steps. It does **not** prove a YAML defect, runner defect, GitHub outage, or repository misconfiguration. Inspect the Actions run page in GitHub UI for any workflow-level diagnostic; if no diagnostic is shown, capture run IDs and timestamps for GitHub Support. Do not add `continue-on-error`, remove checks, or weaken permissions as a workaround.

### Asset / Unity evidence

- Asset catalog metadata is not production asset evidence.
- No asset generation, model export, Unity import, Android/iOS build, or physical-device test was performed in this phase.
- Unity activation secrets are not requested or read. Unity Editor/mobile validation remains BLOCKED until the authorized maintainer configures them in GitHub.
- Paid generation remains unauthorized; provider-specific endpoint, schema, credits and cost have not been approved.

## Immediate execution order

1. Complete the full open-PR and branch disposition audit; do not delete active PR branches.
2. Obtain administrator confirmation of branch protection and required human reviews.
3. Diagnose startup-failure workflow-level errors from the GitHub Actions UI / Support; retain the checks unchanged.
4. Verify the arena contract from Core source and tests before authoring any room geometry.
5. Obtain written art-direction, first-batch and numeric cost-ceiling approval before any paid asset generation.
6. Run one pilot asset through independent geometry, provenance and Unity acceptance before any batch expansion.

## Change control

This ledger is a planning/evidence artifact. Updating a task status requires new evidence; merely assigning a tool or starting a provider job does not change status to PASS. Record subsequent changes in a dated phase log and update the roadmap gate table.
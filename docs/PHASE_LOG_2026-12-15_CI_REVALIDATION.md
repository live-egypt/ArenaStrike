# ArenaStrike phase log — repository controls and CI revalidation — 2026-12-15

## Objective
Record the current GitHub control-plane state and exact-head CI evidence before selecting the next bounded remediation. This is a documentation-only pass; no gameplay/runtime or workflow source was changed.

## Baseline
- Repository: `live-egypt/ArenaStrike`
- Default branch SHA: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`
- Documentation work branch: `docs/phase-execution-control-20261214`
- Control PR: #32 (OPEN / DRAFT)
- Main ruleset: `Protect main`, ID `29515733`, enforcement ACTIVE.

## Verified ruleset
The ruleset targets `refs/heads/main`; requires pull requests and at least one approving review, CODEOWNERS review, approval of the last push, and resolution of review threads; enforces strict required checks (`Codacy Security Scan`, `DevSkim`, `Policy Gate`, `Run hadolint scanning`, `bandit`, `build-test-verify-smoke`, `gitleaks`, `scan-pr / osv-scan`); and blocks branch deletion and non-fast-forward updates. No bypass actors were returned. The legacy branch-protection endpoint is inconsistent and must not be used alone to infer effective enforcement.

## Exact-head findings
### PR #32 — `c6956e9dc84f7705b9ed9ed877fe48b626c48b98`
- PASS: CI run 49623515974; Bandit 49623515907; Bearer 49623515893; Hadolint 49623515969; PSScriptAnalyzer 49623515847; Codacy 49623515857; MobSF 49623516036; Syft 49623515812; DevSkim 49623515992; OSSAR 49623515831; Microsoft Defender 49623515864; Gitleaks within Security run 49623516134.
- FAIL: zizmor within Security run 49623516134 (job 152824963898): 149 findings, comprising 29 medium, 32 high and 88 suppressed. Examples include unpinned actions and checkout steps missing `persist-credentials: false`.
- FAIL/BLOCKED before scan: OSV run 49623516887 (job 152824966353), because the resolved reusable workflow references deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. Scanner did not execute.

### PR #25 — `6b3b8e34536bb030eb6c54631a6e7a20e9d1acc6`
- PASS: Security 49351919368, OSV 49351920201, .NET CI 49351919467.
- FAIL: Unity Mobile 49351919522 during secret preflight. `UNITY_LICENSE` and `UNITY_EMAIL` are absent; `UNITY_PASSWORD` is present. Unity Editor tests and Android/iOS jobs did not run. Secret values were not accessed.

### PR #49 — `f0c1a0ff560716c25fdb577640f6493f3f98f930`
- PASS: .NET CI 49557767738 and several static/security scans.
- FAIL: Security 49557767864 and OSV 49557768323.
- Overlaps PR #25 in `.github/workflows/unity-license.yml`; no merge recommendation until reconciled.

## Changes made
1. Appended exact-head CI and active ruleset evidence to `docs/EXECUTION_CONTROL_2026-12-14.md`.
2. Refreshed `docs/IMPROVEMENT_ROADMAP.md` with the current phase state and next bounded work.
3. Added this dated phase log.

## Validation
- GitHub API reads: PASS for main branch, ruleset, PR metadata, changed filenames, exact-head workflow runs, job summaries and failure logs.
- GitHub write: documentation commit created on the authorized PR #32 branch (see commit SHA in the session report).
- CI for the new documentation commit: queued at time of recording; NOT YET VERIFIED. Do not infer success from prior-head runs.
- .NET local build/tests, Unity Editor, Android IL2CPP, iOS export, device tests, deterministic replay, fuzzing, load/soak: NOT RUN in this pass.

## Risks and blockers
- zizmor findings remain; no blanket suppression is acceptable.
- OSV reusable workflow fails before scanner execution.
- Unity secrets must be configured by the repository owner under exact names; never disclose values in chat.
- PR #25/#49 Unity workflow overlap remains unresolved.
- No qualified human specialist review is recorded.
- Release readiness remains BLOCKED.

## Acceptance criteria for next phase
- Verify immutable upstream action SHAs and update only affected workflows in a dedicated remediation PR.
- Obtain a successful exact-head zizmor audit without suppressed/new findings being hidden.
- Upgrade/replace the OSV reusable workflow to a compatible immutable revision and verify scanner execution.
- Reconcile Unity workflow ownership, then run non-zero EditMode/PlayMode suites and Android/iOS jobs with owner-configured credentials.
- Obtain qualified security and Unity/mobile reviews before marking related gates complete.

## Explicitly not performed
No merge, main update, branch deletion, force-push, history rewrite, secret read/write/rotation, infrastructure change, release, publication or deployment.

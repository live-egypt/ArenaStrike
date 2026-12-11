# Phase Log — 2026-12-11 Plugin Capability Routing Audit

## Objective
Turn the existing plugin/agent catalogue into a verified task-routing reference based on the callable tools and installed skills exposed in the ChatGPT session, without implying that every listed provider was run or is authorized.

## Repository baseline
- Repository: `live-egypt/ArenaStrike`
- Working branch: `automation/phase3-ops-baseline`
- PR: #15 (open, draft)
- Base SHA: `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`
- Branch head before this documentation update: `0b9ebca5c0d3fef48ff20cfe6d89f8c89ebf7ecd`
- Architecture authority: `docs/DECISIONS.md`

## Scope and changes
- Updated `docs/PLUGIN_CAPABILITY_MATRIX.md` with the 2026-12-11 exposed-tool routing snapshot, task-to-tool ownership, unavailable/not-exposed distinction, dispatch evidence requirements, and plugin-installation limitations.
- Consolidated duplicate 3D CAD Converter mentions as one capability.
- Explicitly separated callable tools from installed skills and from products merely named by the owner.
- No runtime code, Unity project, dependencies, workflows, secrets, infrastructure, release or deployment configuration changed.

## Repository / PR / CI inspection
- Repository metadata: public repository, default branch `main`; connected GitHub identity reports admin/push permissions.
- Open PR inventory: #19, #18, #17, #15, #14, #13, #12, #11, #10, #9, #8, #7, #6, #5, #3. All remain open; #15 and #19 are draft.
- PR #15 head at inspection: `0b9ebca5c0d3fef48ff20cfe6d89f8c89ebf7ecd`; PR #15 submitted reviews: none; inline review threads: none.
- PR #19 remains open/draft at `19204eebd982e7186135504896303efa72dfb1ff`; do not merge.
- Latest inspected PR #15 Actions snapshot: CI, Bandit, Bearer, Syft, OSSAR, Codacy, PSScriptAnalyzer, Defender and DevSkim succeeded on `0b9ebca5c0d3fef48ff20cfe6d89f8c89ebf7ecd`; Security, OSV-Scanner and Hadolint ended in `startup_failure` before useful job execution. These are not treated as green.
- Historical PR #19 Policy Gate / CI evidence remains run `48789895301` on `19204eebd982e7186135504896303efa72dfb1ff`; it is not evidence for PR #15's head.
- Branch protection remains unverified; the earlier GitHub API attempt returned 403 and an empty ruleset list does not prove classic branch protection.

## Validation
- **PASS** — GitHub repository metadata, open PR inventory, PR #15/#19 metadata, PR #15 review and thread collections, latest workflow-run summaries, docs inventory, and current capability matrix were read.
- **PASS** — Capability routing was reconciled against the actual callable tool namespace inventory and installed skill catalog available in this session.
- **PASS** — Documentation update committed to the existing PR #15 branch; commit SHA: `fc24fadfc88090289cc1ce2409056272fd04625f`.
- **NOT RUN** — No external provider task was dispatched; no asset was generated; no Unity import/build or device test was run.
- **BLOCKED** — Additional third-party apps cannot be installed/connected through the currently exposed Plugin Management tool surface; no marketplace search/install/connect operation is available in this session.
- **BLOCKED** — Unity/mobile execution still depends on licensed Unity runner/device access.
- **BLOCKED** — Security, OSV-Scanner and Hadolint startup failures remain unresolved.

## Risks and boundaries
- A visible namespace does not prove account entitlement, provider authentication, project authorization, free usage, commercial-use rights or a successful job.
- Plugin-generated code/assets/research remain untrusted until independently verified.
- No new runtime dependency/service or Unity package is approved.
- No merge, deployment, infrastructure change, purchase, fabrication, secret operation or release was performed.

## Acceptance
- Capability routing and explicit tool-availability distinctions are documented in the matrix.
- Exact PR #15 head CI must be rechecked after this commit before any PR acceptance claim.
- Independent review and human maintainer disposition remain required.

## Next step
Re-fetch PR #15 and its exact-head Actions runs after the documentation commit, then continue only the highest-priority unblocked work package from `docs/AGENT_WORK_QUEUE.md`.


## Live connector verification — 2026-12-11 (read-only)

### Repository preflight
- Repository: `live-egypt/ArenaStrike`; default branch: `main`.
- Latest observed `main` commit: `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- PR #15: OPEN / DRAFT; branch `automation/phase3-ops-baseline`; exact head `d0a7d8f30fcd299b7172c8e40d703d16118c0cf9`; base `main` at `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- PR #15 has no submitted human review or inline review threads in the inspected collections. CodeRabbit states draft PRs are not automatically reviewed; this is not an approval.
- Exact-head Actions run `48829231621` (CI) completed SUCCESS. Bandit, Codacy, MobSF, Syft, PSScriptAnalyzer, Bearer, DevSkim, OSSAR and Microsoft Defender completed SUCCESS. Security, OSV-Scanner and Hadolint ended `startup_failure`; no clean result is claimed for those three workflows.
- No merge, main write, branch deletion, deployment or release occurred.

### Live connected-tool checks
- Spline profile: connected Free account, 0 calls used today; dashboard opened only. No file or scene was created or changed.
- Thrixel account: connected Free plan, 500 cubes displayed, no jobs running. No model was generated; budget ceiling remains USD 0.
- QtMesh Cloud: ArenaStrike project exists under owner role, but latest scan is `no-data`, with zero scanned files and no scan timestamp. No mesh QA is evidenced.
- CodeAgent Mobile: managed agents are listed as available, but there are no sessions. Wallet balance is USD 0.50; no wallet-backed agent task was started.
- Security Advisory Scout: supplied NuGet versions NUnit 5.0.0, NUnit3TestAdapter 6.3.1, Microsoft.NET.Test.Sdk 18.12.0 and NUnit.Analyzers 4.15.0 each returned zero OSV advisories. This is limited source evidence, not a security certification; OSV version matching may be fuzzy.
- Spline dashboard action was read-only. No Figma design operation, Thrixel generation, QtMesh scan, CodeAgent dispatch, Unity import/build or device test was performed.

### Classification
- **PASS** — live GitHub read-only inventory and exact-head CI retrieval.
- **PASS** — account/profile and capability checks completed for Spline, Thrixel, QtMesh and CodeAgent Mobile.
- **PASS (limited)** — four supplied NuGet versions returned no OSV advisories; this does not prove absence of vulnerabilities.
- **BLOCKED** — QtMesh asset acceptance: no scan data exists.
- **BLOCKED** — Unity/mobile validation: this session did not run Unity; the current #14 Unity Mobile workflow failed (run `48829665535`) and must be inspected before relying on it.
- **BLOCKED** — Security, OSV-Scanner and Hadolint startup failures on PR #15 exact head; root cause remains unknown.
- **NOT RUN** — asset generation, mesh scan, CodeAgent task, Figma authoring, Unity Editor/IL2CPP, iOS export, physical-device tests, load/soak tests.

### Guardrails and next step
No paid provider work was dispatched. Thrixel's displayed cube balance does not override the repository work queue's USD 0 ceiling. No CodeAgent wallet spend was authorized. Next, inspect exact workflow job diagnostics for the three startup failures and obtain a Unity-licensed runner before attempting Editor/mobile validation. Keep PR #15 draft and unmerged pending required review and CI disposition.


## Follow-up diagnostics — Unity and scanner startup — 2026-12-11

- Unity Mobile run `48829665535`, job `150140312713` (Unity EditMode and PlayMode tests): Core DLL build completed successfully with 0 errors. The explicit activation preflight then failed because `UNITY_LICENSE=false` and `UNITY_EMAIL=false`; `UNITY_PASSWORD=true`. The log prints only presence booleans, not secret values. EditMode/PlayMode were skipped, and Android/iOS jobs were skipped. This is a confirmed missing-two-secrets configuration blocker, not a Unity compilation or test failure.
- PR #15 exact-head Security run `48829234880`, OSV-Scanner run `48829238810`, and Hadolint run `48829236978` each returned an empty Jobs API result. There are no job steps/logs exposed through the connected GitHub API, so the startup root cause remains **UNKNOWN / BLOCKED**.
- No secret values were accessed or changed. Do not ask the owner to paste secrets into chat; repository administrators must configure them directly in GitHub Actions settings if/when Unity Personal activation is approved.

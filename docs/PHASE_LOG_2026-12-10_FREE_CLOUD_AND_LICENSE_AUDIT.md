# Phase log — 2026-12-10 — Free cloud and Unity Personal activation audit

## Objective
Revalidate the current ArenaStrike import PR, establish the zero-cost phone-first development path, and verify the exact Unity Personal activation blocker before attempting any cloud resource creation.

## Repository snapshot
- Repository: `live-egypt/ArenaStrike`
- Default branch: `main`
- Work branch: `import/phase2-source`
- PR: #4 — OPEN, DRAFT, not merged
- PR head SHA at inspection: `28cc71f5b6f0056e541dd82c4c25510b5fe646b9`
- Main/base SHA: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`
- Compare result: 98 commits ahead, 0 behind; 133 changed files.
- Current PR tree: 174 entries; Unity project, .NET Core/server, tests, docs, and tools are present on the import branch. The current `main` root contains only README and .github; do not treat main as the imported game source.
- No write to `main`, merge, release, package publication, production deployment, or secret operation was performed.

## Exact-head CI evidence

Head: `28cc71f5b6f0056e541dd82c4c25510b5fe646b9`

| Check | Result | Evidence |
|---|---|---|
| .NET CI build/tests/invariants/WebSocket smoke | PASS | [run 48544512625](https://github.com/live-egypt/ArenaStrike/actions/runs/48544512625); 44/44 tests passed; repository verifier passed; real WebSocket smoke passed. |
| Unity Mobile workflow | BLOCKED | [run 48544512596](https://github.com/live-egypt/ArenaStrike/actions/runs/48544512596); .NET tests passed, then activation preflight failed because `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` were all empty. |
| Android APK | NOT RUN / SKIPPED | Dependent on the failed Unity activation/test job. |
| iOS Xcode export | NOT RUN / SKIPPED | Dependent on the failed Unity activation/test job. |
| Security/quality workflows | MIXED | Several checks passed, including Bandit, Bearer, Anchore SBOM, MobSF, Codacy, DevSkim, OSSAR, Microsoft Defender, CodeQL, and others. |
| Startup-failure workflows | BLOCKED / UNKNOWN ROOT CAUSE | Security, OSV-Scanner, Hadolint, SecurityCodeScan, and njsscan returned `startup_failure` without exposed job records. Do not infer a YAML, runner, or permission cause without evidence. |
| Contrast Scan | FAIL / INVALID TEMPLATE CONFIGURATION | [run 48544512948](https://github.com/live-egypt/ArenaStrike/actions/runs/48544512948); missing Organization ID and placeholder Java JAR artifact path, not a valid ArenaStrike .NET scan. |

The latest successful .NET run proves the server/core checks only. It does not prove Unity Editor tests, Android/iOS builds, device behavior, or production readiness.

## Unity Personal licensing finding

- Unity project editor version: `6000.3.30f1`.
- Unity's current documentation states that Unity Personal activation/return is performed through Unity Hub; manual `.alf -> .ulf` activation is not supported for Personal.
- GameCI's current Personal workflow expects a Personal license file generated through Unity Hub plus the corresponding Unity account credentials in GitHub Actions secrets.
- Therefore, the old GitHub Actions activation-file artifact flow is not an approved/reliable route for Unity Personal. Do not add or run that workflow as a workaround.
- No Unity credentials or license contents were requested, read, written, or exposed.

## Free cloud feasibility and safety

- GitHub's official Codespaces billing documentation lists a GitHub Free personal-account allowance of 120 compute hours and 15 GB-month storage. Usage beyond the included quota is billed; if there is no valid payment method, usage is blocked when the quota is exhausted.
- The current ChatGPT-connected GitHub repository integration can inspect and modify repository files, but it does not create or start Codespaces.
- A separate browser check of `https://github.com/codespaces` redirected to GitHub sign-in. The browser session is not authenticated, so account-specific quota and billing settings could not be inspected.
- No Codespace was created, resumed, started, or modified. No billing setting was changed and no chargeable cloud action was taken.
- Codespaces can provide a browser-based development workspace for .NET and repository tooling. A graphical Unity Hub desktop inside a Codespace is a separate, unverified experiment; it is not yet proven to work within the free storage/compute allowance. Do not describe it as a completed Unity activation solution.

## PR review state
- PR #4 remains OPEN and DRAFT.
- 11 inline DevSkim review threads remain unresolved. They concern HTTP namespace/URL strings and localhost references in development/test code, plus server and Android manifest locations. Do not bulk-resolve them; inspect each context and preserve any genuine production transport/security finding.
- The existing repository inventory report contains an older PR head SHA and older run IDs. Treat this log and fresh GitHub API results as the newer evidence for this snapshot.

## Changes made in this phase
- Documentation-only phase log added to the existing import branch.
- No runtime code, Unity settings, CI workflow, secrets, billing settings, or infrastructure changed.

## Acceptance status
- Repository and branch revalidation: PASS.
- .NET build/test/invariant/smoke evidence: PASS on the inspected head.
- Unity Personal activation: BLOCKED pending a supported Unity Hub login/activation environment.
- Codespaces account quota/billing inspection: BLOCKED pending GitHub sign-in in the browser.
- Android/iOS artifacts: NOT RUN.
- Import/review gate: OPEN; do not merge PR #4.
- Overall phase: NOT CLOSED.

## Next bounded actions
1. User signs in directly at GitHub in the mobile browser; never share credentials in chat.
2. Inspect Codespaces included quota and billing/spending controls before creating anything. Proceed only if the setup can be guaranteed to remain within the free allowance with no billable overage.
3. If safely available, create a small x86-64 Codespace and test a browser-accessible desktop/Unity Hub approach as an experiment. Stop if storage, memory, licensing, or quota constraints make it unsuitable.
4. If Unity Hub Personal activation succeeds, move the resulting `.ulf` contents directly into the GitHub Actions secret UI; never commit the file or paste it into chat.
5. Re-run the exact-head Unity tests and Android build. Keep the PR draft until all required review and release gates have evidence.

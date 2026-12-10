# GitHub revalidation — 2026-12-10

## Scope
Read-only inspection of repository metadata, PR #4, its current head, workflow runs, failed job steps/logs, and review threads. This record is committed only to `import/phase2-source`; no changes were made to `main`, no merge/release/deployment was performed, and no review thread was resolved.

## Repository and pull request
- Repository: `live-egypt/ArenaStrike` (public; default branch `main`).
- PR: #4, "Import ArenaStrike Phase 2 source and hardening".
- PR state: OPEN, DRAFT, not merged; base `main`; head `import/phase2-source`.
- Head SHA inspected: `244c49af8eb80e3b28a5941f2e26804f442295df`.
- PR reports 99 commits and 134 changed files.
- 11 inline review threads remain unresolved.

## Workflow evidence for the inspected head
Successful:
- CI — success.
- OSSAR — success.
- DevSkim — success.
- Codacy Security Scan — success.
- Anchore Syft SBOM scan — success.
- MobSF — success.
- PSScriptAnalyzer — success.
- Bandit — success.
- Bearer — success.
- Microsoft Defender for DevOps — success.

Blocked or failed:
- Unity Mobile Build (run 48550299033): job `build-core-and-test` failed at "Validate Unity activation configuration". The ArenaStrike.Core DLL build succeeded and all 44 .NET tests passed. The log explicitly reports `HAS_UNITY_LICENSE=false`, `HAS_UNITY_EMAIL=false`, and `HAS_UNITY_PASSWORD=false`. Unity EditMode/PlayMode tests were skipped; Android and iOS jobs were skipped. No mobile artifact was produced.
- Contrast Scan analyze workflow (run 48550299095): failed because Organization ID was not present. The configured artifact path was `mypath/target/myartifact.jar`, which is not validated as a project artifact. This scan is not a valid security result for ArenaStrike.
- Hadolint (run 48550310496), OSV-Scanner (run 48550308659), njsscan (run 48550306529), Security (run 48550303874), and SecurityCodeScan (run 48550301652): completed with `startup_failure`; the Actions jobs endpoint returned no jobs for these runs, so the precise cause is not established here.

## Acceptance status
- .NET build and 44/44 tests: PASS.
- Unity Core DLL generation: PASS.
- Unity Editor tests: NOT RUN (activation secrets absent).
- Android APK / iOS export: NOT RUN (jobs skipped).
- Contrast Scan: INVALID/FAILED CONFIGURATION; not a project scan result.
- Five security workflows: STARTUP FAILURE; cause undetermined.
- PR review: OPEN; 11 unresolved threads.
- Overall phase: NOT CLOSED.

## Next actions
1. Keep PR #4 as draft; do not merge or publish.
2. Do not place Unity credentials or license contents in Git. Configure supported Unity Personal activation secrets directly in GitHub repository settings when the owner is ready.
3. Rerun Unity workflow only after activation is configured; then verify Editor tests and actual Android/iOS outputs.
4. Repair or disable the Contrast workflow until valid Contrast account configuration and a real supported artifact path are available.
5. Diagnose the five startup-failure workflows from their workflow definitions and GitHub Actions service state; do not label them code failures without evidence.
6. Review each of the 11 DevSkim threads against its source context before editing or resolving it.
7. Re-run all required checks against the resulting new PR head before considering the phase closed.

## Safety and cost
No Codespace was created or started. No billing, payment, repository secrets, branch protection, or account settings were changed. No merge, release, deployment, or review-thread resolution was performed.

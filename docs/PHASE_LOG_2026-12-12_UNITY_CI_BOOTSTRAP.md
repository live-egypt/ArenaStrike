# Phase Log — Unity CI Bootstrap Correction — 2026-12-12

## Goal
Make the existing Buildalon Unity Personal verification path reproducible using the repository's configured Unity username/password secrets, and remove a redundant experimental activation workflow.

## Baseline evidence
- Repository: `live-egypt/ArenaStrike`
- Base branch SHA: `1bdac6542387a5df409d60fdf8870ada26c4728f`
- Work branch: `ci/unity-personal-license-activation`
- PR: #21 (Draft; no merge)
- Unity version: `6000.3.30f1`
- `UnityClient/ProjectSettings` contains only `ProjectVersion.txt`; `ProjectSettings.asset` is absent from the tracked tree.
- Experimental activation probe run [48950129413](https://github.com/live-egypt/ArenaStrike/actions/runs/48950129413) failed before activation. The setup action tried to inspect `UnityClient/ProjectSettings/ProjectSettings.asset` while configuring the Android module and failed with ENOENT. The activation action was skipped; this was not a license rejection.
- The Unity Mobile GameCI workflow requires `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`. The Buildalon activation workflow uses `UNITY_USERNAME` and `UNITY_PASSWORD`; these contracts are not interchangeable.
- Previous Buildalon verification activated the Personal license but Unity Editor initialization failed while compiling because `ArenaStrike.Core.dll` had not been generated before Unity imported the project. `tools/build-core-dll.sh` builds the shared assembly into the ignored `UnityClient/Assets/Plugins` directory.

## Changes in this branch
1. Removed the duplicate experimental activation job from `arenastrike-unity-mobile.yml`.
2. Removed the standalone `unity-personal-license-probe.yml` workflow. It duplicated the existing Buildalon path and depended on a separate action that failed before activation due to the missing Android project settings asset.
3. Extended `unity-license.yml` to run on same-repository pull requests touching Unity/Core bootstrap inputs; fork PRs are skipped before secrets can be used.
4. Added .NET 10 setup and `tools/build-core-dll.sh` before Unity Editor initialization, so the shared Core assembly exists before Unity compilation.
5. Updated the roadmap to record the generated Core DLL ordering and the missing Unity ProjectSettings blocker.

## Validation status
- Workflow/documentation edits committed to this review branch: PASS.
- Buildalon Unity Setup + Personal activation + Core DLL + Editor initialization: PENDING exact-head Actions run.
- Unity Editor activation probe using the removed experimental workflow: NOT RUN after removal; its earlier run failed before activation.
- Android APK and iOS export: NOT RUN by this editor-verification workflow.
- `ProjectSettings.asset` generation/commit: BLOCKED; no file was fabricated. The next Unity Editor run must prove whether Unity creates the required settings file or whether a Unity-authored settings commit is needed.
- No secret values were read, changed, or printed.
- No main-branch changes, merge, release, or deployment performed.

## Risks and constraints
- The Buildalon editor-verification workflow does not prove Android toolchain installation or APK build.
- The separate GameCI mobile workflow still requires `UNITY_LICENSE` and `UNITY_EMAIL`; the username/password credentials alone do not satisfy that workflow.
- A real Android build remains blocked until Unity project settings and the licensed platform build path are verified on exact head.

## Acceptance
1. Buildalon workflow installs the exact Unity Editor version, activates Personal, builds Core DLL, and completes Unity Editor initialization.
2. CI logs contain no credentials or license XML.
3. Android and iOS remain NOT RUN until their separate platform build gates complete.
4. Human Unity/mobile specialist review is recorded before merge.

## Next
Inspect the new exact-head Buildalon run. If the Editor initializes and creates a valid `ProjectSettings.asset`, verify the generated diff and commit the Unity-authored settings; then decide whether the mobile pipeline should use Buildalon or GameCI without inventing `UNITY_LICENSE`/email values. Keep PR #21 Draft and do not merge.

## Follow-up evidence — exact PR head before this correction
- PR head at time of run: `7adf9baa8a7ba923f5cea670ab4c52a4b30f280a`.
- Unity workflow run [48956028917](https://github.com/live-egypt/ArenaStrike/actions/runs/48956028917): runner setup PASS; .NET Core DLL build PASS (0 warnings, 0 errors); Unity 6000.3.30f1 setup PASS; **Activate Unity Personal License step PASS** using the configured `UNITY_USERNAME` and `UNITY_PASSWORD` secrets.
- This is direct evidence that the Buildalon activation action can activate Personal on the hosted runner. It did **not** produce or export a reusable `.ulf` file, and it did not add or modify repository secrets.
- Unity Editor initialization then failed on two compiler errors in `UnityWebSocketClient.cs`: `Queue<>` unresolved at lines 32 and 33 because `System.Collections.Generic` was not imported. This is a source compilation failure after the license activation step, not a license activation failure.
- The editor log also contains an access-token refresh warning after the activation step; the activation action itself completed successfully. Do not treat that warning as proof of a persisted license file.
- Official Unity manual activation does not support Unity Personal. Therefore do not add a legacy ALF-generation workflow or upload a fabricated ALF/ULF for Personal. Keep the runner-time Personal activation path unless Unity's supported licensing flow changes.
- Follow-up code correction: added `using System.Collections.Generic;` to `UnityWebSocketClient.cs`.
- Follow-up workflow hardening: pinned the Buildalon setup, activation, editor action, checkout and .NET setup actions to the exact SHAs observed in the run logs.
- These follow-up changes are committed to this PR branch; their validation is pending a new exact-head CI run.


## Follow-up — mobile workflow license-path correction (2026-12-12)

### Repository recheck
- PR #21 is still Open + Draft, base `main`, work branch `ci/unity-personal-license-activation`, not merged.
- Exact head before this change: `916a4ae04bc11bf018f0df8703968e928ce67c64`.
- No Actions runs were associated with that exact head for either `pull_request` or `push` when checked.
- PR review history contains one automated COMMENTED review from GitHub Advanced Security; its two inline threads are marked resolved/outdated. No human Unity/mobile specialist approval is recorded.
- The tracked Unity test assemblies are present under `UnityClient/Assets/Tests/EditMode` and `UnityClient/Assets/Tests/PlayMode`.
- The existing mobile workflow still required three GameCI secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) and used separate jobs, so the proven Buildalon runner-time activation did not satisfy its license contract.

### Change made
- Replaced the mobile workflow's GameCI secret gate and separate GameCI jobs with one same-runner Buildalon pipeline.
- The workflow now builds `ArenaStrike.Core.dll`, installs Unity 6000.3.30f1 without platform modules, activates Personal using the existing `UNITY_USERNAME` / `UNITY_PASSWORD` secrets, then runs EditMode and PlayMode tests sequentially on that same runner.
- Added a result-validation step requiring both XML reports to exist, contain at least one test, and report zero failures. Test reports and Unity logs are uploaded even on failure.
- Fork-originated pull requests are skipped before any secret-backed activation step.
- This is a CI workflow change only. It does not add `UNITY_LICENSE`, does not fabricate a ULF, and does not yet build Android/iOS.

### Validation status
- Workflow source updated on PR branch: PASS (GitHub Contents API accepted the commit).
- YAML parse / GitHub Actions execution on the new exact head: PENDING.
- Unity EditMode / PlayMode: NOT RUN on this new workflow revision yet.
- Android APK / IL2CPP and iOS Xcode export: BLOCKED / NOT RUN. Platform modules are deliberately not installed in this first test lane; Android module setup previously failed while reading the absent tracked `ProjectSettings/ProjectSettings.asset`. Do not claim mobile builds.
- Specialist review: NOT RUN.
- No secrets were read, changed, or printed. No main-branch change, merge, release, or deployment occurred.

### Risks / next gate
- Unity's command-line test runner must produce the expected NUnit XML attributes; the new validator intentionally fails closed if either suite is missing, empty, or has failures.
- A green Editor test run is not proof of Android IL2CPP, iOS export, device compatibility, or release readiness.
- Next: inspect the Actions run for the exact new head, fix any actual Editor/import/test failures, then separately resolve Unity-authored ProjectSettings and platform-module setup before reintroducing Android build automation.

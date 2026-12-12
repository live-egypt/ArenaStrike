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

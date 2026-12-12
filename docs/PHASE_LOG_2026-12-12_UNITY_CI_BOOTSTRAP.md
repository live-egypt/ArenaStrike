# Phase Log — Unity CI Bootstrap Correction — 2026-12-12

## Goal
Make the Unity license/editor verification path reproducible with the repository's actual Unity Personal credential contract, and remove a duplicate activation job.

## Baseline evidence
- Repository: `live-egypt/ArenaStrike`
- Base branch SHA: `1bdac6542387a5df409d60fdf8870ada26c4728f`
- Work branch: `ci/unity-personal-license-activation`
- PR: #21 (Draft; no merge)
- Unity version: `6000.3.30f1`
- `UnityClient/ProjectSettings` contains only `ProjectVersion.txt`; `ProjectSettings.asset` is absent from the tracked tree.
- Unity activation probe run [48950129413](https://github.com/live-egypt/ArenaStrike/actions/runs/48950129413) failed before activation. Exact job log: `unity-setup` tried to inspect `UnityClient/ProjectSettings/ProjectSettings.asset` while configuring the Android module and failed with ENOENT. The activation action was skipped; this is not a license rejection.
- The main Unity Mobile workflow still expects `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`. The separate activation action uses `UNITY_USERNAME` and `UNITY_PASSWORD`; these are different workflow contracts and cannot be treated as interchangeable.
- Previous Buildalon verification activated the Personal license but Unity Editor initialization failed while compiling because `ArenaStrike.Core.dll` was not generated before Unity imported the project. The existing `tools/build-core-dll.sh` builds this assembly into the ignored `UnityClient/Assets/Plugins` directory.

## Changes in this branch
1. Removed the duplicate activation-probe job from `arenastrike-unity-mobile.yml`; the dedicated activation workflow remains the single probe.
2. Removed the Android module request from the activation-only probe. The probe now installs the exact Unity Editor version and tests credential activation without reading the absent Android project settings.
3. Extended `unity-license.yml` to run on same-repository pull requests touching the Unity/Core bootstrap inputs; fork PRs are skipped before secrets can be used.
4. Added .NET 10 setup and `tools/build-core-dll.sh` before Unity Editor initialization, so the shared Core assembly exists before Unity compilation.
5. Updated the roadmap to record the generated Core DLL ordering and the missing Unity ProjectSettings blocker.

## Validation status
- GitHub workflow edits committed to this review branch: PASS.
- Unity activation after removing Android module setup: PENDING exact-head Actions run.
- Buildalon Unity Editor initialization after Core DLL generation: PENDING exact-head Actions run.
- Android APK and iOS export: NOT RUN by this activation/editor-verification workflow.
- ProjectSettings.asset generation/commit: BLOCKED; no file was fabricated. The next Unity Editor run must prove whether Unity creates the required settings file or whether a Unity-authored settings commit is needed.
- No secret values were read, changed, or printed.
- No main-branch changes, merge, release, or deployment performed.

## Risks and constraints
- The activation probe deliberately does not prove Android toolchain installation or APK build.
- The GameCI mobile workflow still requires its own `UNITY_LICENSE` and `UNITY_EMAIL` contract. Do not silently substitute username/password or create synthetic values.
- A real Android build remains blocked until Unity project settings and the licensed build path are verified on exact head.

## Acceptance
1. Dedicated Personal activation probe reaches the activation action and completes successfully.
2. Buildalon workflow builds Core DLL, activates Personal, and completes Unity Editor initialization.
3. CI logs contain no credentials or license XML.
4. Android and iOS remain NOT RUN until their separate platform build gates complete.
5. Human Unity/mobile specialist review is recorded before merge.

## Next
Inspect exact-head runs for PR #21. If the Editor initializes and creates a valid ProjectSettings.asset, verify the generated diff and commit the Unity-authored settings; then wire the approved credential method into the mobile build path. Keep PR #21 Draft and do not merge.

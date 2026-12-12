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


## Follow-up — Unity module dependency root-cause (2026-12-12)

### Additional CI evidence (separate main-branch run; not PR #21 validation)
- Main-branch Unity activation run [48957957520](https://github.com/live-egypt/ArenaStrike/actions/runs/48957957520), head `4696443740b395a569613226456a4a460edf2bce`: Unity setup PASS, Personal activation PASS, Editor initialization FAIL.
- Its Editor log shows compilation failures caused by missing Unity built-in modules:
  - `GUI` unresolved in `ClientBootstrap.cs`, `MinimapOverlay.cs`, and `TouchControlsOverlay.cs` (IMGUI module).
  - `Collider` unresolved in `PlayerView.cs` (Physics module).
  - `ParticleSystem` / related enums unresolved in `VfxManager.cs` (Particle System module).
- This run checked out `main`; it is diagnostic evidence only and is not counted as a validation run for this PR branch.
- Main-branch mobile workflow run [48957957545](https://github.com/live-egypt/ArenaStrike/actions/runs/48957957545), same main SHA, failed its old GameCI preflight because `UNITY_LICENSE` and `UNITY_EMAIL` were absent; `UNITY_PASSWORD` was present. Core DLL build passed (0 warnings/errors). EditMode/PlayMode and mobile builds were skipped. This confirms the old main workflow still has the incompatible three-secret contract.

### Root-cause correction committed to PR #21
- Added explicit Unity built-in package dependencies for IMGUI, Physics, and Particle System, all at Unity built-in module version `1.0.0`.
- Added Unity Test Framework `1.4.6` for the existing EditMode/PlayMode test assemblies.
- Retained the existing Audio module dependency.
- Pinned the license verification runner from `ubuntu-latest` to `ubuntu-24.04` to remove runner-image drift.
- No gameplay source was changed. No dependency outside Unity's built-in modules and official Unity Test Framework was introduced.

### Validation and gates
- Manifest/workflow/documentation source updates: committed to the PR branch; package resolution and Unity compilation are PENDING a fresh exact-head run.
- Unity Personal activation: previously PASS in run `48956028917`; main diagnostic run `48957957520` also PASS.
- Editor compile / EditMode / PlayMode on PR head: NOT RUN / PENDING.
- Android IL2CPP and iOS: NOT RUN. Do not infer platform build success from built-in package declaration.
- Browser-triggered manual dispatch was unavailable during this session; no workflow was dispatched by the browser.
- Main branch was not modified by this correction; PR #21 remains Draft and unmerged.


## Follow-up — CI trigger routing correction (2026-12-12)

- Exact PR-head lookups returned no `pull_request` or `push` workflow runs for the feature branch.
- The diagnostic runs previously inspected were confirmed to be `event: push`, `head_branch: main`; they must not be attributed to PR #21.
- To ensure the review branch can execute its own validation without modifying `main`, both Unity workflows now include `ci/unity-personal-license-activation` in their explicit push branch filters.
- The next commit on this branch is expected to trigger the Editor initialization and Editor test workflows. This is a trigger configuration change, not a test result.
- Exact-head CI, package resolution, compilation, EditMode and PlayMode remain PENDING until the new run logs are inspected.


## Run queue snapshot — 2026-12-12

- After enabling the review-branch push filters, GitHub accepted two PR-branch runs:
  - `48958887866` — Unity setup/license/editor initialization; status QUEUED at the last poll.
  - `48958887824` — Unity EditMode/PlayMode; status PENDING at the last poll.
- Both target review branch `ci/unity-personal-license-activation` at code head `e2140b156df068c6577094503c64f37cfb115d86`. Subsequent `d5c1d9f` and `8a9669d` commits append documentation only; the Unity workflow path filters exclude docs, so the code under test is unchanged.
- No Unity test result is classified PASS until the runs complete and their logs/XML artifacts are inspected.


## Exact-head follow-up — Core plugin assembly reference — 2026-12-12

### Reproduced evidence
- Unity verification run [48958887866](https://github.com/live-egypt/ArenaStrike/actions/runs/48958887866), job `150583229335`, on commit `e2140b156df068c6577094503c64f37cfb115d86`:
  - .NET setup: PASS.
  - `tools/build-core-dll.sh`: PASS; log confirms `ArenaStrike.Core.dll` was written to `UnityClient/Assets/Plugins/ArenaStrike.Core.dll`, with 0 warnings and 0 errors.
  - Unity setup: PASS.
  - Unity Personal activation action: PASS.
  - Editor initialization: FAIL; EditMode and PlayMode test source files reported `CS0234` because namespace `ArenaStrike.Core` was not available.
- This disproves the earlier assumption that the DLL was simply not built. The build output existed; the remaining issue is Unity assembly/plugin resolution.

### Corrective change
- Updated `ArenaStrike.Client.asmdef` to explicitly reference the generated precompiled plugin `ArenaStrike.Core.dll` with `overrideReferences: true`.
- Added a fail-closed non-empty DLL check and SHA-256 evidence step after Unity setup in both Unity workflows.
- Added Unity `-refresh` to the editor initialization and test invocations so the generated plugin is imported before compilation.

### Validation
- Source changes committed to PR #21 branch only.
- Exact-head Unity editor validation after the assembly reference change: PENDING.
- EditMode/PlayMode tests: NOT VERIFIED until both suites produce non-empty XML with zero failures.
- Android IL2CPP / iOS export: NOT RUN.
- No credentials or license contents were read or printed; no secret was modified.
- PR remains Draft; no merge or main-branch change performed by this patch.


## Exact-head follow-up — direct test-assembly dependency — 2026-12-12

- The first explicit plugin reference on `ArenaStrike.Client.asmdef` was insufficient. The exact-head Editor test run [48959248167](https://github.com/live-egypt/ArenaStrike/actions/runs/48959248167) proved that the failing source files belong to two separate test assemblies and directly import `ArenaStrike.Core`.
- Unity assembly references are not transitively exposed to code in a separate test assembly. Both `ArenaStrike.Client.Tests.EditMode.asmdef` and `ArenaStrike.Client.Tests.PlayMode.asmdef` therefore now explicitly reference the generated `ArenaStrike.Core.dll` precompiled plugin as well.
- This is a targeted assembly graph correction; no source copy, second simulation, or dependency was introduced.
- Exact-head CI after this correction: PENDING.


## Exact-head test-runner diagnosis and correction — 2026-12-12

### Evidence
- Unity Personal activation and Editor initialization PASS on exact PR branch run [48959510476](https://github.com/live-egypt/ArenaStrike/actions/runs/48959510476), head `7eef28d259e8959502d3b31a7683ceeb418e892f`.
- Unity Editor test run [48959510463](https://github.com/live-egypt/ArenaStrike/actions/runs/48959510463), same head: Core DLL generation and verification PASS; Unity Editor installation PASS; Personal activation PASS; both Editor commands exited 0, but the fail-closed result gate correctly failed because both NUnit XML files were absent.
- Downloaded artifact [16610209259](https://github.com/live-egypt/ArenaStrike/actions/runs/48959510463/artifacts/16610209259) was inspected. Both Unity Test Protocol JSON logs contain `[]`; editor logs show asset refresh and then `Batchmode quit successfully invoked`, with no Test Runner execution. This is not a test failure or a pass; tests did not execute.
- The command was launched through `buildalon/unity-action` with `-quit -refresh -runTests ...`. The observed log shows Unity exiting after refresh without entering the test runner.

### Correction
- Replaced the two wrapper invocations with direct execution of the editor installed by `buildalon/unity-setup` via `UNITY_EDITOR_PATH`.
- The command now passes `-runTests`, platform, results and log paths first, and places `-quit` last. This avoids the wrapper/argument-order ambiguity seen in the captured logs.
- The non-empty XML gate remains unchanged and fail-closed. Missing or empty test results continue to fail; no tests are skipped or assertions relaxed.

### Validation status
- Source correction committed to PR #21 branch only.
- Exact-head Unity Editor tests after direct invocation: PENDING a new Actions run.
- Activation/editor initialization: PASS on the previous exact head; must be rechecked after the new commit.
- Android IL2CPP, iOS export, device tests and specialist review: NOT RUN.
- PR #21 remains Draft; no merge or main-branch change performed.


## Unity 6000.3 command-line test lifecycle correction — 2026-12-12

### Exact-head evidence
- Run [48968014313](https://github.com/live-egypt/ArenaStrike/actions/runs/48968014313) on PR #21 validation ref: .NET/Core plugin build, Unity Editor installation and Personal activation all PASS; both Editor invocations returned success, but the NUnit XML files were absent and the fail-closed result check correctly FAILED.
- Downloaded evidence artifact [16614420984](https://github.com/live-egypt/ArenaStrike/actions/runs/48968014313/artifacts/16614420984) shows that both editor logs accepted `-runTests`, imported/compiled the test assemblies, then exited immediately after asset refresh. No Test Runner execution or result XML was produced.
- The Unity 6000.3 official command-line reference explicitly states that the regular Editor `-quit` argument is not supported while tests are running. The Test Framework's `-runTests` lifecycle closes the Editor after writing the result file; forcing `-quit` can terminate it before results exist. Reference: [Unity 6000.3 Test Framework command-line reference](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/test-framework-introduction/reference-command-line).

### Correction
- Removed `-quit` entirely from both EditMode and PlayMode invocations.
- Added a bounded 25-minute process timeout with a 30-second forced-kill grace period. A timeout remains a failure; it is not converted into a pass.
- Kept the mandatory non-empty NUnit XML gate. The workflow fails if either suite produces no report, reports zero tests, or reports failed tests.

### Validation
- Workflow source update committed to PR #21 branch only.
- Exact-head EditMode/PlayMode run after removing `-quit`: PENDING.
- The previous attempt is NOT a test pass; the suites were compiled but did not execute.
- Android IL2CPP, iOS export, real-device testing and specialist review: NOT RUN.
- PR #21 remains Draft; no merge or main-branch change.


## Follow-up — explicit Unity Editor executable binding — 2026-12-12

### Evidence and rationale
- The latest inspected test run was GitHub Actions run [48968014313](https://github.com/live-egypt/ArenaStrike/actions/runs/48968014313), job `150612147108`, on an earlier branch revision. Core DLL build, Unity installation, and Personal activation passed; the result gate failed because both NUnit XML reports were absent.
- The captured job log showed the test commands launching the Unity executable and then the report validator finding both XML files missing. This is not evidence that EditMode or PlayMode tests passed.
- Buildalon's documented Unity Setup action exposes `unity-editor-path` as a named step output and also exports `UNITY_EDITOR_PATH` to later steps. To reduce ambiguity and make the executable dependency explicit, the test workflow now consumes the named output directly.

### Change
- Added the stable step id `unity-setup` to the Unity installation step.
- Both EditMode and PlayMode steps now receive `steps.unity-setup.outputs.unity-editor-path` explicitly.
- No test assertion, result gate, timeout, license handling, platform scope, or dependency was changed.

### Validation
- Workflow source update committed on this PR branch: PASS — commit `0cdefd2959cff4038527d8415f4946c7f7e9858d`.
- YAML / GitHub Actions exact-head execution: PENDING; inspect the newly triggered branch run before classifying.
- Unity Personal activation: previously PASS on earlier runs; must be rechecked on the new head.
- EditMode / PlayMode: NOT VERIFIED until non-empty NUnit XML reports with non-zero test counts and zero failures are inspected.
- Android IL2CPP, iOS export, real-device testing, and qualified Unity/mobile specialist review: NOT RUN.
- No secrets were read or changed. No main-branch modification, merge, release, or deployment was performed.

### Next
Inspect the workflow run triggered by commit `0cdefd2959cff4038527d8415f4946c7f7e9858d`. If the reports remain absent, inspect the full Unity Editor logs and correct the runner lifecycle without weakening the fail-closed result gate.


## Follow-up — PlayMode offline smoke test root cause (2026-12-12)

### Exact CI evidence
- Unity Editor test run [48985947457](https://github.com/live-egypt/ArenaStrike/actions/runs/48985947457), tested commit `0cdefd2959cff4038527d8415f4946c7f7e9858d`.
- Unity Editor installation and Personal activation: **PASS**. The licensing client created a runner-local Personal ULF; no license file or credential was added to the repository.
- Shared `ArenaStrike.Core.dll` build and plugin verification: **PASS**.
- EditMode: **PASS — 11 tests, 0 failures, 0 skipped**.
- PlayMode: **FAIL — 1 test, 1 failure**. The failing case was `ClientBootstrap_RunsOfflineTrial_WithoutErrors`.
- The XML result identifies the unexpected log as a failed connection to `ws://localhost:8080/ws`. The test executes in the desktop Unity Editor, where `Application.isMobilePlatform` is false. Production startup only selects automatic offline trial for mobile clients with a localhost URL; therefore the test had not actually entered offline trial mode.
- This is a PlayMode test setup defect, not evidence of a server protocol regression or a Unity licensing failure. The test log also reported the absence of an AudioListener in its temporary camera setup.

### Narrow correction committed to this review branch
- The PlayMode test now explicitly expects the known localhost connection error rather than treating it as an unhandled test failure.
- It then invokes the existing offline-trial transition and asserts that the client entered offline mode.
- Added an AudioListener to the test camera to remove the unrelated listener warning.
- No production gameplay logic, protocol, server authority, assertions about gameplay outcomes, or test filters were changed. No test was disabled or weakened.

### Validation after correction
- Source update on `ci/unity-personal-license-activation`: **PASS** (GitHub Contents API accepted the test-file commit).
- New exact-head Unity EditMode/PlayMode run: **PENDING**.
- Android IL2CPP APK, iOS export, device tests, cross-runtime replay and mobile performance: **NOT RUN**.
- Specialist Unity/mobile review: **NOT RUN**.
- PR #21 remains Draft; no merge, release, or deployment performed.

### Next gate
Inspect the new Unity test run and its XML artifacts. If PlayMode passes, continue to the separate Unity ProjectSettings and Android/iOS platform build gates. Do not treat Editor tests as mobile build evidence.


## Follow-up — PlayMode failure artifact inspection and workflow shell cleanup — 2026-12-12

### Exact evidence inspected
- Run [48985947457](https://github.com/live-egypt/ArenaStrike/actions/runs/48985947457), tested commit `0cdefd2959cff4038527d8415f4946c7f7e9858d`, job `150669317992`, artifact `16621373406`.
- Artifact SHA-256: `c55f5d422d4758397d84a29a4fc188481ca77641785bcbd18167df0faed43325`.
- EditMode XML was inspected directly: 11 total, 11 passed, 0 failed, 0 skipped.
- PlayMode XML was inspected directly: 1 total, 0 passed, 1 failed, 0 skipped. Its failure was the unhandled expected localhost WebSocket connection error from the old test implementation. This confirms the test did not yet register a matching `LogAssert.Expect`; it is not a gameplay assertion failure.
- The job log shows the Buildalon activation action completed successfully after its Unity CLI attempt fell back to the Unity Licensing Client. Do not describe the CLI sub-step itself as successful; the action-level Personal activation completed.
- The artifact contained only the two NUnit XML reports and the two Editor logs. No license file or credential was downloaded into the artifact.

### Source and workflow correction
- The current PlayMode test source on the PR branch now registers an explicit regex expectation for the known localhost connection error before yielding to Unity's `Start()`, invokes the existing offline-trial transition, and asserts that the offline-trial flag becomes true. It also creates an AudioListener for the test camera.
- Removed dangling shell line-continuation characters from the final `-logFile` argument in both Unity Editor commands. This is a syntax hygiene correction; it does not alter test selection, assertions, timeouts, or result validation.
- Workflow commit: `6e60443a5f4d2fc40449ee0fe472938cc633f460`.

### Exact-head validation now running
- GitHub Actions run [48999876226](https://github.com/live-egypt/ArenaStrike/actions/runs/48999876226) is **IN_PROGRESS** on head `6e60443a5f4d2fc40449ee0fe472938cc633f460`.
- At the last poll, .NET setup, Core DLL build, plugin verification, and Unity Editor setup were complete/successful; Personal activation and both test suites had not yet started.
- No result is claimed for this new head until the run completes and both XML reports are inspected.

### Remaining gates
- Android IL2CPP APK and iOS Xcode export: NOT RUN. `UnityClient/ProjectSettings/ProjectSettings.asset` is absent from the branch; do not synthesize it. It must come from a real Unity-authored project settings export/commit before platform module configuration can be validated.
- Physical-device testing, cross-runtime replay, mobile performance, and qualified Unity/mobile specialist review: NOT RUN.
- PR #21 remains Draft and unmerged. No secret, main-branch, release, or deployment changes were made.


## Exact-head Unity Editor validation — PASS — 2026-12-12

### Run and tested source revision
- GitHub Actions run [48999876226](https://github.com/live-egypt/ArenaStrike/actions/runs/48999876226), workflow run number 203.
- Tested commit: `6e60443a5f4d2fc40449ee0fe472938cc633f460` on `ci/unity-personal-license-activation`.
- Job `150713788070`: completed **success**. All steps completed successfully, including Core DLL build/verification, Unity Editor setup, Personal activation, EditMode, PlayMode, non-empty XML validation, and artifact upload.
- Later branch head `50d9d08a158df21e6b0b8fa39922922892761531` contains documentation-only updates after the tested source commit; the Unity workflow is path-filtered and no source/workflow changes occurred after the tested revision.

### Artifact inspection
- Artifact `16627268200`, name `arenastrike-unity-test-evidence`.
- Artifact SHA-256: `d65bd0cc9359e9e837c01eda8dd29ffc2eaac04fa7e3faf33c360e1bd5d0a65b`.
- EditMode XML: **PASS — 11 total, 11 passed, 0 failed, 0 skipped**.
- PlayMode XML: **PASS — 1 total, 1 passed, 0 failed, 0 skipped**.
- Both XML reports were parsed from the downloaded artifact; no test was inferred from process exit code alone.
- Artifact contains the two NUnit reports and two Unity Editor logs. No license file, username, password, or credential was included.

### Scope of this result
- This closes the current Unity Editor test bootstrap defect for the tested revision only.
- It does not prove Android IL2CPP compilation, iOS Xcode export, app signing, store packaging, real-device startup, network impairment, performance, battery/thermal behavior, or cross-runtime IL2CPP determinism.
- `UnityClient/ProjectSettings/ProjectSettings.asset` remains absent. Android/iOS platform setup is still BLOCKED until genuine Unity-authored settings are available; no placeholder is to be fabricated.
- Qualified Unity/mobile specialist review remains NOT RUN.
- PR #21 remains Draft and unmerged. No merge, release, deployment, or secret change occurred.

### Next acceptance gate
1. Resolve the real Unity ProjectSettings source and verify Android platform module setup.
2. Run an Android ARM64 IL2CPP build and inspect/install the resulting APK on a physical Android device.
3. Run iOS Xcode export on macOS, then validate signing and a physical iOS device.
4. Request and record qualified Unity/mobile review before any merge decision.

# Phase Log — GameCI validation and workflow hygiene

Date: 2026-12-10

Repository: `live-egypt/ArenaStrike`
Working branch: `import/phase2-source`
Pull request: #4 (draft; not merged)

## Verified results

- GitHub Actions run [48608605598](https://github.com/live-egypt/ArenaStrike/actions/runs/48608605598) completed successfully for the .NET CI workflow at commit `9f01721ed998c55ca9b99d431af3abcfe8620888`.
- The CI job completed the .NET Release build, .NET tests, repository invariant checks, and live server/WebSocket smoke test. The smoke test verified health/info endpoints, WebSocket handshake, unjoined-client behavior, pending-join cleanup, welcome/snapshot/pong flow, invalid-name rejection, and rate limiting.
- Unity CI run [48608603138](https://github.com/live-egypt/ArenaStrike/actions/runs/48608603138) successfully checked out the project, installed .NET, restored the cache, and built `UnityClient/Assets/Plugins/ArenaStrike.Core.dll` with zero warnings and zero errors.
- That Unity run then stopped at the explicit secret preflight: GitHub reported all three secret-presence flags as false (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`). The Unity Test Runner was skipped and both mobile build jobs were skipped. This is a license-configuration blocker, not a Unity test failure.
- The Unity project contains separate EditMode and PlayMode test assemblies and test source files. Actual Unity test counts/results remain unverified until a valid license is configured.
- Advanced CodeQL run [48608602878](https://github.com/live-egypt/ArenaStrike/actions/runs/48608602878) completed with a configuration failure after uploading its SARIF: GitHub rejected advanced-configuration results because CodeQL default setup is already enabled for the repository. The advanced workflow was removed so it no longer conflicts with the repository's existing default CodeQL setup. Keep the default setup as the active CodeQL scanner unless repository security settings are intentionally changed.

## Corrective changes committed after the initial GameCI separation

- Android GameCI build now uses `ubuntu-24.04` rather than a Windows runner. iOS export remains on Ubuntu; this produces an Xcode project, not a signed iOS app. A Mac/Xcode environment is still required for final iOS compilation, signing, and distribution.
- Updated `docs/GITHUB_ACTIONS_UNITY_SETUP.md` to match current GameCI Personal activation instructions: activate Personal in Unity Hub, use the resulting `Unity_lic.ulf`, and configure `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`. The obsolete `.alf` to website conversion route is explicitly discouraged.
- Removed the two imported NowSecure template workflows because they referenced a nonexistent Gradle project, contained an unresolved `groupId` placeholder, and required an unconfigured proprietary `NS_TOKEN`.
- Confirmed that GitHub CodeQL default setup is already enabled. Removed the conflicting advanced CodeQL workflow after GitHub rejected its SARIF upload; the repository's existing default setup remains the scanner.
- Removed the automatic `pull_request_target` trigger from the optional CRDA template to avoid running an unconfigured third-party scanner with elevated event semantics.
- Made Debricked and SecurityCodeScan optional/manual workflows until their required credentials and configuration are available.
- Removed the Node.js scanner workflow because the repository's executable project code is C#/.NET and Unity C#; no Node.js application is present.

## Remaining CI investigation

- OSV-Scanner, Hadolint, and the consolidated Security workflow reported `startup_failure` on earlier commits. Their cause is not established from the available run metadata; they must not be treated as successful or as source-code findings. The optional CodeQL advanced workflow failure was specifically caused by the repository's already-enabled default CodeQL setup and has been removed.
- Other optional security integrations may require service accounts, tokens, or workflow-specific setup. Keep them separate from the required .NET and Unity gates.
- Re-run the workflows after the latest workflow-hygiene commits and record their final conclusions before changing PR #4 from draft.
- Unity EditMode/PlayMode tests, Android APK build, and iOS Xcode export remain blocked pending the three Unity Personal secrets.

## Safety and release gates

- No Unity credentials or license contents were accessed or committed.
- No changes were made to `main`.
- PR #4 remains draft and unmerged.
- No release or deployment was performed.
- Do not claim Unity CI passed until real test execution completes with non-zero test counts and both export jobs pass.

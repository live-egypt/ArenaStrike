# Phase Log — enforce WSS for non-development Unity clients — 2026-12-24

## Goal

Make production transport fail closed on cleartext WebSockets while preserving local development and the mobile Offline AI Trial.

## Root cause

The Unity transport previously called `ClientWebSocket.ConnectAsync(new Uri(ServerUrl), ...)` without checking the URI scheme. Both `ClientBootstrap` and `UnityWebSocketClient` also carried a default `ws://localhost:8080/ws` endpoint. The Android manifest's cleartext setting is not a sufficient cross-platform policy for iOS and desktop.

## Changes in this phase

- `ServerUrlPolicy.cs`: shared URI parser rejects malformed values, non-WebSocket schemes, credentials and fragments; WSS is allowed in all builds, plain WS only when explicitly allowed for Editor/Development Build.
- `UnityWebSocketClient.cs`: default URL is empty and the transport enforces the policy before allocating a socket.
- `ClientBootstrap.cs`: no baked-in server endpoint; it enables plain WS only for Editor/Development Build and preserves mobile Offline AI Trial when the endpoint is blank or loopback.
- `ServerUrlPolicyTests.cs`: add production-WSS and development-only-WS regression cases.
- `UnityClient/README.md` and `docs/SECURITY.md`: document the runtime rule and endpoint configuration.

## Scope and risks

- Unity client transport/configuration only; no changes to Core simulation, server authority, protocol serializer, networking framework, dependencies, secrets or infrastructure.
- Existing PlayerPrefs values containing `ws://` will continue to work in Editor/Development Build but will be rejected by non-development builds. A production endpoint must be configured as `wss://`.
- Mobile builds with no configured endpoint continue into the local Offline AI Trial. Desktop builds with no configured endpoint show the connection panel.
- The check is defense in depth: the authoritative server, TLS reverse proxy, authentication and ingress controls remain independent release gates.

## Verification

| Check | Classification | Evidence |
| --- | --- | --- |
| Source review | PASS | Exact current branch files inspected before change |
| .NET build/tests | NOT RUN | Unity client-only change; exact-head GitHub CI remains required |
| Unity EditMode/PlayMode | PENDING | Must pass on the exact resulting commit |
| Android/iOS export | NOT RUN | Still requires explicit platform-build run |
| Physical devices | NOT RUN | No device evidence |
| Independent security review | NOT RUN | Must review exact resulting SHA |

## Acceptance criteria

- EditMode tests prove production rejects `ws://`, production accepts `wss://`, and development can use `ws://`.
- Unity PlayMode smoke remains green.
- GitHub DevSkim findings are reviewed in context; no suppressions or weakened tests.
- Android/iOS exports and physical-device behavior are separately verified.
- Independent security and Unity/mobile reviewers approve the exact final SHA before merge.

## Next step

Inspect exact-head CI/Unity and code-scanning results. Keep PR #75 Draft and do not merge this change without the required independent CODEOWNER review.


## Platform-specific development transport refinement — 2026-12-24

### Review finding

The initial exception allowed `ws://` in every Unity Development Build. The checked-in Android manifest sets `android:usesCleartextTraffic="false"` for all configurations. Therefore Android Development Builds would pass client URL validation but still be blocked by the platform network policy. No cleartext manifest exception is justified.

### Corrective change

- Introduce `ServerUrlPolicy.AllowsInsecureDevelopmentTransport(isEditor, isDevelopmentBuild, isMobilePlatform)`.
- Allow plain WebSocket only in the Unity Editor or a non-mobile Development Build.
- Require WSS for Android and iOS builds regardless of Development Build flag.
- Add EditMode regression tests for the platform decision and mobile Development Build rejection.
- Update the Unity README and SECURITY policy.

### Exact-head evidence before this refinement

On code head `3a00ef8aa4b5df375815117f1eb9683a244a3d4a`:
- CI [51454230272](https://github.com/live-egypt/ArenaStrike/actions/runs/51454230272): **PASS** — Release build 0 warnings/errors, NUnit 44/44, repository verification, asset catalog, real Kestrel/WebSocket smoke and Policy Gate.
- Unity [51454230439](https://github.com/live-egypt/ArenaStrike/actions/runs/51454230439): **PASS** — EditMode 24/24, PlayMode 1/1, 0 failures and 0 skipped tests. Result artifact [17715285140](https://github.com/live-egypt/ArenaStrike/actions/runs/51454230439), SHA-256 `7db2b55a41dd66bc517306307bdf2de2945c9993b04a13e193d7c973cc261efd`.
- Android APK/iOS Xcode exports: **NOT RUN**; PR event skipped the platform jobs.
- Codacy run [51454230258](https://github.com/live-egypt/ArenaStrike/actions/runs/51454230258): workflow **PASS**, scan **NOT CLEAN / PARTIAL** — 20 issues and 2 analysis errors. Checkov 6, Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep partial analysis/error with 7 ignored files; PMD7 one analysis error; ShellCheck 0.9.0 marked outdated versus 0.11.0. Tools were installed dynamically during the scan.
- Security, OSV, Bandit, OSSAR, Defender, DevSkim workflow, Bearer, Hadolint, Syft and PSScriptAnalyzer jobs completed **PASS** at workflow/job level. GHAS code-scanning Checkov and DevSkim checks still report findings; those are not waived by the green workflows.

### Verification after this refinement

- Exact-head Unity EditMode/PlayMode: **PENDING** until this new source head completes its own run.
- No Android/iOS export, physical-device validation, ruleset change, merge or production action is authorized by this phase.

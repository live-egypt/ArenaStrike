# Phase Log — enforce WSS for non-development Unity clients — 2026-12-24

## Goal

Make production transport fail closed on cleartext WebSockets while preserving local development and the mobile Offline AI Trial.

## Root cause

The Unity transport previously called `ClientWebSocket.ConnectAsync(new Uri(ServerUrl), ...)` without checking the URI scheme. Both `ClientBootstrap` and `UnityWebSocketClient` also carried a default `ws://localhost:8080/ws` endpoint. The Android manifest's cleartext setting is not a sufficient cross-platform policy for iOS and desktop.

## Changes in this phase

- `ServerUrlPolicy.cs`: shared URI parser rejects malformed values, non-WebSocket schemes, credentials and fragments. `IsAllowedWebSocketUrl(url, isEditor, isDevelopmentBuild, isMobilePlatform)` allows WSS for all platforms and permits cleartext WS only in the Editor or a non-mobile Development Build.
- `UnityWebSocketClient.cs`: default URL is empty; the transport stores the three platform/build flags and revalidates the same policy before allocating a socket.
- `ClientBootstrap.cs`: no baked-in server endpoint; it passes `Application.isEditor`, `Debug.isDebugBuild` and `Application.isMobilePlatform` to the transport. Mobile Offline AI Trial is preserved for an unset or loopback endpoint.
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

### Final exact-head verification — `4d2575d31eabdedc3a127014710d1df6bc6dc869`

| Check | Result | Evidence |
| --- | --- | --- |
| .NET Release build | **PASS** — 0 warnings / 0 errors | CI [51455894474](https://github.com/live-egypt/ArenaStrike/actions/runs/51455894474) |
| NUnit | **PASS** — 44/44 | Same CI run |
| Repository verifier + asset catalog | **PASS** | Same CI run |
| Real Kestrel/WebSocket smoke | **PASS** | Same CI run; pre-join isolation, pending-join disconnect cleanup, duplicate hello idempotency, snapshot/pong, invalid name rejection and input rate limiting |
| Policy Gate | **PASS** | Same CI run |
| Unity EditMode | **PASS** — 26/26, failed=0, skipped=0 | Unity [51455894577](https://github.com/live-egypt/ArenaStrike/actions/runs/51455894577) |
| Unity PlayMode | **PASS** — 1/1, failed=0, skipped=0 | Same Unity run |
| Unity result artifact | **PASS / retained** | Artifact `17714591544`, SHA-256 `77f336bfc81edc5771561d308a5c0f35868b686ab37d3af82d52b47413e36dff` |
| Android ARM64 IL2CPP APK | **NOT RUN** | Job skipped on PR event |
| iOS IL2CPP Xcode export | **NOT RUN** | Job skipped on PR event |
| Physical Android/iOS devices | **NOT RUN** | No device evidence |

Security workflow/job conclusions for this exact head: Security/Gitleaks/zizmor, OSV, Bandit, OSSAR, Defender, DevSkim workflow, Bearer, Hadolint, Syft and PSScriptAnalyzer **PASS**. This does not imply all code-scanning tools are clean.

Codacy [51455894501](https://github.com/live-egypt/ArenaStrike/actions/runs/51455894501): workflow **PASS**, scan **NOT CLEAN / PARTIAL**. The exact job log reports 20 issues and 2 analysis errors: Checkov 6 (five empty `workflow_dispatch` input findings and one top-level permissions finding), Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep has one partially analyzed file and 7 ignored files; PMD7 has one analysis error; ShellCheck runtime 0.9.0 is marked outdated against the scanner's 0.11.0 requirement. PMD7, Lizard and Checkov were installed dynamically during the scan, so reproducibility is not established. No finding or tool was suppressed.

GHAS code-scanning checks remain non-clean even though the standalone scanner workflows pass:
- DevSkim code-scanning: **FAIL**, 3 errors and 11 notes. The notes include explicit localhost/loopback regression-test inputs; errors include GitHub Secrets references. These are not evidence that secret values leaked. Preserve the tests and secret injection; review/make contextual dispositions without suppressions.
- Checkov code-scanning: **FAIL / NEUTRAL parity checks**, with a new workflow-dispatch/permissions finding (1 error and 1 warning on the lowercase result; the uppercase comparison reports a Defender configuration mismatch and one warning).
- CodeQL code-scanning: **PASS** on this head.
- Bandit SARIF workflow: **PASS**; separate GHAS Bandit comparison is **NEUTRAL** because the main branch lacks matching Defender/OSSAR workflow configurations.

The PR review API shows 19 unresolved, non-outdated automated review threads. They primarily concern the Unity workflow's GitHub Secret references, localhost/loopback test literals and the manual platform-build inputs. No independent human CODEOWNER/security/Unity-mobile approval is recorded. Current CODEOWNERS still names only `@live-egypt`; the active Protect main ruleset requires independent approval, latest-push approval and resolved threads.

No Android/iOS export, physical-device, network impairment/load/soak, cross-runtime deterministic replay, mobile performance/thermal/battery or independent specialist-review evidence is claimed. PR #75 remains Draft. No merge, main update, deployment, ruleset change, secret change or infrastructure action was performed.


## Verification scope note

The verified EditMode/PlayMode counts above were read from the XML files inside the GitHub Actions artifact, not inferred from the overall workflow conclusion. The 26 EditMode cases include the new platform-aware WSS matrix; the PlayMode suite has one passing smoke test.

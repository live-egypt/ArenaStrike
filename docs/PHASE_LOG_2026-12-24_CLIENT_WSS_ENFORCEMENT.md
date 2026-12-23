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

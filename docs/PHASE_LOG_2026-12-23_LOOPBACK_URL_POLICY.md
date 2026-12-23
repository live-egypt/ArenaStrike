# Phase Log — strict loopback URL selection — 2026-12-23

## Verifiable summary

| Item | Value |
| --- | --- |
| Repository | live-egypt/ArenaStrike |
| Branch | integration/phase1-2-unity-ci-convergence-20261222 |
| Base branch / SHA | main / 4625e41ffaae3d8071335fe8cc454e3e9f2ff800 |
| PR | #75 (Draft integration candidate) |
| Parent SHA | fcc4e77ef7ede39d4587cc315a255335758b8496 |
| Exact-head CI | Pending after this commit |
| Local Unity tests | NOT RUN — Unity Editor is not available in this execution environment |
| Specialist review | NOT RUN |

## Goal

Replace substring-based mobile localhost detection with strict WebSocket URI and loopback validation, and add focused EditMode regression coverage.

## Root cause

The prior condition used `serverUrl.Contains("localhost")`. It could select the offline AI trial for a lookalike host such as `localhost.attacker.example`, while not recognizing IPv4/IPv6 loopback literals consistently.

## Changes

- `UnityClient/Assets/Scripts/Game/ServerUrlPolicy.cs`: accepts only absolute `ws://` or `wss://` URLs without user-info and only when `Uri.IsLoopback` is true.
- `UnityClient/Assets/Scripts/Game/ClientBootstrap.cs`: routes the existing mobile fallback through the strict helper; the explicit `startOfflineTrialOnAwake` switch is unchanged.
- `UnityClient/Assets/Tests/EditMode/ServerUrlPolicyTests.cs`: covers localhost, IPv4, IPv6, lookalike hosts, non-WebSocket schemes, non-loopback IPs, malformed/blank input and embedded credentials.

## Scope and impact

- UnityClient only.
- No changes to Core, Server, protocol, simulation authority, dependencies, or networking transport.
- No production infrastructure, credentials, publishing, signing, or deployment changes.

## Verification

| Check | Classification | SHA | Notes |
| --- | --- | --- | --- |
| Local Unity EditMode | NOT RUN | — | Unity Editor unavailable in this environment |
| Exact-head GitHub CI | Pending | New commit | Must confirm Unity EditMode/PlayMode after update |
| Security / Code Scanning | Pending | New commit | Existing unrelated PR #75 findings remain open |
| Android APK / iOS Xcode export | NOT RUN | — | Separate manual workflow dispatch |
| Physical-device validation | NOT RUN | — | Android/iOS hardware evidence still required |

## Open risks

- Unity 6000.3.30f1 runtime behavior of `System.Uri.IsLoopback` must be confirmed by the pinned Editor test run and device behavior.
- PR #75 remains Draft with other unresolved DevSkim/Checkov threads and Codacy SARIF failure.
- No independent Unity/mobile or security specialist review has been recorded.

## Acceptance criteria

- EditMode tests pass on this exact commit.
- Existing Unity PlayMode tests and CI remain green.
- Independent Unity/mobile and security review records the exact SHA and findings.
- Existing unrelated security findings are triaged without blanket suppression.

## Next step

Inspect exact-head Actions results and continue the PR backlog triage. Do not merge until all required checks, Code Owner review and human approval are satisfied.

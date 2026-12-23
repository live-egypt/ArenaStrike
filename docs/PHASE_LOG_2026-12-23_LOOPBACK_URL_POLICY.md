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


## Exact-head verification checkpoint — source commit e39c639896292b859d1527a988b1cb7fc083ff4d

| Check | Classification | Run / artifact | Result |
| --- | --- | --- | --- |
| .NET build + NUnit + verifier + real protocol smoke | PASS | CI run 51363693408 | Release build succeeded; NUnit 44/44; verifier and 35-record asset catalog passed; real Kestrel/WebSocket smoke passed, including duplicate hello, pending-join cleanup, ping/pong, malformed-name rejection and input rate limiting |
| Policy Gate | PASS | CI run 51363693408 | Dependency/architecture documentation gate passed |
| Unity EditMode | PASS | Unity run 51363693986 | 22/22 passed, 0 failed, 0 skipped; `ServerUrlPolicyTests` 5/5 |
| Unity PlayMode | PASS | Unity run 51363693986 | 1/1 passed, 0 failed, 0 skipped |
| Security (Gitleaks + zizmor) | PASS | Security run 51363693169 | Both jobs passed |
| CodeQL | PASS | dynamic run 51363674816 | Actions, C# and Python analyses passed |
| OSV-Scanner | PASS | run 51363694113 | Scanner job succeeded |
| Microsoft Defender for DevOps | PASS | run 51363693110 | Scan and upload succeeded |
| DevSkim | PASS | run 51363693519 | Job succeeded |
| Bearer | PASS | run 51363693133 | Job succeeded |
| Hadolint | PASS | run 51363693179 | Job succeeded |
| OSSAR | PASS | run 51363693571 | Scan and SARIF upload succeeded |
| Anchore Syft SBOM | PASS | run 51363693147 | Job succeeded |
| PSScriptAnalyzer | PASS | run 51363693216 | Job succeeded |
| Codacy Security Scan | FAIL | run 51363693302 | pmd-legacy and pmd tools failed; metrics failed; ESLint reported missing configuration for src/ArenaStrike.Server; final SARIF conversion threw `java.nio.charset.MalformedInputException: Input length = 1`; SARIF upload skipped. No valid Codacy result exists. |
| Android APK | NOT RUN | run 51363693986 | Optional manual-dispatch job skipped |
| iOS Xcode export | NOT RUN | run 51363693986 | Optional manual-dispatch job skipped |
| Physical device tests | NOT RUN | — | No Android/iOS device evidence supplied |
| Independent specialist review | NOT RUN | — | No qualified human reviewer recorded |

Unity evidence artifact: `arenastrike-unity-test-evidence.zip`, artifact ID `17675743030`, SHA-256 `eb47d7280695da886d7c766a71acebba88e9dd20b645d86855c2ba52d542559e`.

The CI, Unity and security outcomes above apply to the exact source SHA `e39c639896292b859d1527a988b1cb7fc083ff4d`. The subsequent documentation-only checkpoint commit does not change the tested C# or Unity assets; the final PR head must still be checked for required status contexts before merge.

## Codacy investigation status

- Repeated the scan on this exact source SHA and reproduced the same SARIF formatter exception.
- Byte-level UTF-8 validation of the 108 tracked non-C# text candidates found no malformed UTF-8; the inspected C# source set also produced no invalid sequence.
- The offending input path has not been identified. Do not mass-convert encodings, suppress Codacy, or treat the failed run as a clean security scan.

## Review and merge blockers

- The former `ClientBootstrap.cs` localhost alert is now outdated after the strict URI helper and 5/5 EditMode regression tests; it remains an unresolved historical thread pending reviewer action.
- Four other current automated review threads remain: three DevSkim secret-reference alerts in the Unity workflow and Checkov CKV_GHA_7 for manual workflow inputs.
- Reviews recorded at this point are automated `github-advanced-security` COMMENTED reviews only. No independent CODEOWNER approval exists.
- PR #75 remains Draft. Do not merge until Codacy is corrected, every current finding is reviewed, required Code Owner/independent approval is recorded, and the ruleset-required checks are satisfied.

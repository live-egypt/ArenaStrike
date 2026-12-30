# Phase log — Native ARM64 .NET test runner — 2026-12-30

## Verifiable summary

| Item | Value |
| --- | --- |
| Branch | `ci/dotnet-arm64-test-runner-20261230` |
| Base branch / SHA | `main` / `00882f170b455c06b00601eb38d0c20183272b90` |
| PR | [#102](https://github.com/live-egypt/ArenaStrike/pull/102) — Draft |
| Commit SHA | See PR #102 head; exact head is recorded in the PR and Actions run |
| CI run URL / ID | NOT RUN — PR #102 opened; waiting for Actions checks |
| CI result | NOT RUN |
| Local checks | YAML / Policy Gate not executed locally in this session |
| Specialist review | NOT RUN |

## What changed

- Added a separate `.NET NUnit tests (native Linux ARM64)` job to the existing `.github/workflows/arenastrike-ci.yml` workflow.
- The new job uses `ubuntu-24.04-arm`, the repository's pinned checkout and setup-dotnet actions, and runs `dotnet test ArenaStrike.sln -c Release`.
- Kept the existing x64 build/test/verify/real-server-smoke job and Policy Gate intact.
- No package versions, application code, Unity configuration, secrets, deployment settings, or infrastructure were changed.

## Why

The Android Proot environment currently fails before NUnit test execution because VSTest cannot resolve the ARM64 dotnet muxer. A native Linux ARM64 runner provides an independent environment for the same test suite and will establish whether the tests execute successfully outside Proot.

## Scope and impact

- [ ] Core
- [ ] Server
- [ ] UnityClient
- [x] CI / workflow
- [x] Documentation only

## Verification evidence

| Check | Classification | SHA | Run URL / command | Notes / limitations |
| --- | --- | --- | --- | --- |
| GitHub branch creation | PASS | Base `00882f170b455c06b00601eb38d0c20183272b90` | Branch `ci/dotnet-arm64-test-runner-20261230` | Created from main |
| Workflow file update | PASS | `6d3bacc8b0dd3dedb1547b759ba828d10470c103` | GitHub Contents API | Fetched back and checked ARM64 job and policy regex |
| Repository verifier | NOT RUN | — | — | Will run in existing x64 CI job |
| Policy Gate | NOT RUN | — | — | Will run on PR |
| .NET build / tests (ARM64) | NOT RUN | — | — | Requires GitHub Actions run |
| Server / protocol smoke | NOT RUN | — | — | Existing x64 job remains responsible |
| Unity / Android / iOS | NOT RUN | — | — | Out of scope for this CI-only change |

## Open risks and blockers

- The ARM64 runner label must be available to this repository at execution time; GitHub Actions will provide the definitive result.
- The existing open Dependabot PR #10 proposes Microsoft.NET.Test.Sdk 18.13.0, but it is separate and remains unmerged. This change deliberately does not alter dependency versions or overlap that PR.
- No claim is made that the ARM64 job passes until a run completes and its logs are inspected.

## Next step

Open a draft PR against `main`, inspect the exact-head CI result and review any failure before changing dependencies or merging.

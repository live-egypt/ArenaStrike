# Phase log — 2026-12-09 — source audit and hardening

## Goal

Review the newly uploaded `ArenaStrike-Enhanced-Final.zip`, compare it with the actual GitHub import branch, fix verified high-priority defects, improve the CI/mobile build gates, and record release blockers without merging or publishing.

## Repository state at this phase

- Repository: `live-egypt/ArenaStrike`
- Working branch: `import/phase2-source`
- PR: #4, `Import ArenaStrike Phase 2 source and hardening` — open, draft, not merged.
- Separate DXF PR: #3 — open, not merged.
- Canonical integration branch remains `main`. This phase intentionally uses the existing temporary import branch covered by ADR-013.
- No specialist review, production deployment, image publication, GitHub Release, or merge was performed.

## Source package evidence

Uploaded file: `ArenaStrike-Enhanced-Final.zip`

- SHA-256: `2da8f66d007aae4923d022e5d25ab880d2fddc789bd715ba44460b9a4d7fb8fd`
- ZIP integrity: PASS.
- Archive traversal/symlink checks: PASS.
- 132 entries; 347,718 bytes expanded.
- Static repository verifiers: PASS (`tools/verify-repo.py` and `bash tools/verify-repo.sh`).
- Local toolchain in the audit environment: .NET SDK, Unity Editor and Docker were unavailable; no local runtime build was claimed.

**Important source distinction:** this ZIP is not byte-identical to the source already present on PR #4. The ZIP has an expected C# compile defect in `src/ArenaStrike.Server/ConnectionManager.cs`: `ipKey` is referenced before its declaration. The same ZIP increments its per-IP connection counter but does not decrement it on disconnect, so a client address can eventually exhaust its quota even after its connections close. The uploaded ZIP itself has not been imported or corrected by this PR's changes. Do not treat PR #4 CI results as proof that this ZIP builds.

## Verified defect and implementation

### JSON protocol whitespace

The real smoke client serializes valid JSON with the default Python `json.dumps` spacing. The old hand-written parser searched for compact property text, so a valid hello could be ignored and the client disconnected while waiting for `welcome`.

Changes on `import/phase2-source`:
- `src/ArenaStrike.Core/Wire.cs`: accept JSON whitespace around object property names/colons and value boundaries; reject integer overflow before multiplication; preserve the existing single protocol and serializer.
- `tests/ArenaStrike.Tests/WireTests.cs`: add whitespace regression tests for Hello/Input and long integer overflow rejection.

Related source commits:
- `02072f0f7276b983d39ba7f0075105758403f341` — parser and overflow implementation.
- `a0febfe746431140286b55171d99e1b96dd878bb` — regression tests.
- `f4795b5f15166534b1f268fa3972dea03a935ef6` — correct C# string fixture escaping.
- `7041e3a924a484c7b42684e2b926999ba1dbf453` — JSON terminator whitespace handling.
- `427e47f49bc8d62994ce670aa9d806e49814606a` — correct C# whitespace character literals.
- `0950e09ffc5ab35693876d49b06a9a5af196a5de` — correct multiline JSON fixture.

### Recorded CI evidence

**PASS — CI run 48413477370** on commit `0950e09ffc5ab35693876d49b06a9a5af196a5de`:
- .NET Release build: PASS, 0 warnings / 0 errors.
- NUnit: PASS, 41/41.
- Repository invariant verifier: PASS.
- Real server/WebSocket smoke: PASS. Evidence included hello with whitespace, duplicate hello creating one player, snapshot and pong receipt, pending-join disconnect without ghost player, bad-name rejection and rate-limit enforcement.

This verifies PR #4 at that commit only. It does not validate the separate uploaded ZIP or Unity/device builds.

## Unity and CI pipeline changes — awaiting fresh verification

- Added runtime assembly definition `UnityClient/Assets/Scripts/ArenaStrike.Client.asmdef`.
- Added Editor assembly definition `UnityClient/Assets/Editor/ArenaStrike.Client.Editor.asmdef`.
- Added EditMode and PlayMode test assembly definitions, each with a tracked `.meta` file.
- Unity workflow now pins the GameCI CLI to `v0.1.77`, targets Unity `6000.3.30f1`, and uses GameCI image version `4.0.0`.
- Android IL2CPP job is assigned to `windows-2022`, because the matching Android GameCI image published for this Editor version is a Windows image. The image is large (about 11.83 GB); runner disk/time behavior remains to be measured.
- The iOS job exports an Xcode project only. It does not sign or publish an iOS application.
- A prior Unity runner attempt failed before tests because resolving GameCI CLI `latest` hit GitHub API 403. Another earlier attempt requested a nonexistent version-3 editor image. The latest YAML pins CLI/image versions to address those exact infrastructure failures.
- In the previous observed log, `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` were empty. A maintainer must configure them as repository Actions secrets. They must never be committed or sent through chat.

**Status:** Unity import, EditMode discovery/pass, PlayMode discovery/pass, Android IL2CPP build, iOS export and device tests remain NOT VERIFIED. A later PR workflow run was queued after the Unity/assembly changes; no result is claimed here.

## Publication safety changes

- `.github/workflows/arenastrike-ghcr-publish.yml`: now manual-only, requires the exact `PUBLISH` confirmation input, scopes `packages: write` to the publish job, pushes only a source-SHA tag, and records the registry digest. No `latest` tag and no normal push/tag trigger.
- `.github/workflows/arenastrike-unity-mobile.yml`: removed automatic GitHub Release creation on version tags; it now builds/tests and uploads artifacts only.
- Neither workflow was manually dispatched for publication. No container image or public release was created.

## CAD verifier

- Pinned `Inception-Engine-Systems/dxf-acis` v0.1.0 to commit `89e2aef4393a98691719ade57726f18026d3134c`.
- Pinned checkout/artifact actions and changed `ubuntu-latest` to `ubuntu-24.04` in the DXF workflow on both the PR #4 import branch and PR #3 branch.
- Added ADR-014: verifier is manual, CI-only, not a game/runtime dependency, and independent from .NET/Unity CI.
- Upstream declares LGPL-2.1-or-later. No parser source is copied into the game. CAD review still requires a representative, licensed fixture and CAD/geometry specialist review.

## Research conclusions

- Keep the existing Unity + integer Core + authoritative .NET server + one custom serializer architecture for now. No new gameplay/runtime packages or networking framework were added.
- OVERRUN and NetArena are design/test references, not drop-in dependencies. Colyseus load-test documentation is useful for methodology (scripted concurrent clients, process distribution, load-generator saturation); an ArenaStrike-native headless C# client should use the real protocol.
- GameCI's official docs support explicit CLI/editor/image selection. Its test runner requires actual test assemblies; Unity's Editor and PlayMode test assemblies must be validated separately.
- Microsoft's ASP.NET Core proxy guidance requires only explicitly trusted proxies to supply forwarded client/scheme headers.

References:
- https://github.com/Mahdi-mortazavi/overrun
- https://github.com/Ashlay83/NetArena-Netcode
- https://docs.colyseus.io/tools/loadtest
- https://game.ci/docs/github/test-runner/
- https://game.ci/docs/github/builder/
- https://game.ci/docs/docker/docker-images/
- https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0

## Open gates and blocked work

1. Unity licence secrets and an activated runner: BLOCKED pending maintainer configuration.
2. Unity 6.3 import/compile and non-zero EditMode/PlayMode runs after the new asmdefs: NOT VERIFIED.
3. Android IL2CPP output, install/launch and physical-device stability: NOT VERIFIED.
4. iOS Xcode export, native signing and physical-device testing: NOT VERIFIED.
5. WebSocket fragmentation, strict UTF-8 rejection, binary frame rejection, oversize fragmented frames, slow readers, disconnect/reconnect races and network handover: NOT VERIFIED.
6. Trusted proxy allowlist, browser Origin allowlist, separate native-client policy, WSS ingress, identity/auth, abuse protection, global connection/rate limits and operational metrics: BLOCKED / NOT IMPLEMENTED as applicable; see SECURITY.md and RUNBOOK.md.
7. Third-party scanner failures and startup failures: OPEN; each requires logs and contextual triage. A red scanner result is not automatically a confirmed vulnerability.
8. The uploaded ZIP's `ipKey` compile error and per-IP counter leak: OPEN on the uploaded candidate, separate from PR #4 branch.
9. Human networking, Unity/mobile, security, CAD and QA specialist reviews: NOT REQUESTED / NOT RECORDED yet.

## Acceptance criteria for closing this phase

- Latest branch CI passes on the final head SHA.
- Unity Editor imports without compilation errors; EditMode and PlayMode suites are discovered (non-zero counts) and pass.
- Android IL2CPP and iOS Xcode export produce verifiable artifacts; device acceptance remains a separate gate.
- Security review threads are individually triaged with evidence and appropriate specialists.
- All P0 security/operational blockers have an owner role, evidence requirement and safe fallback.
- Maintainer explicitly approves any move from draft status and any merge, publication or deployment.

## Next step

Inspect the newest PR #4 run set after the Unity workflow/asmdef changes, correct only evidenced failures, then request specialist reviews. Keep PR #4 in draft and do not merge or publish.

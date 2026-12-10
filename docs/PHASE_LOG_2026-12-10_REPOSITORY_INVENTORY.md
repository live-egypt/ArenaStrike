# Repository Inventory & Verification — 2026-12-10

## Snapshot
- Repository: `live-egypt/ArenaStrike`
- Default branch: `main`
- Active import branch: `import/phase2-source`
- Additional branch: `automation/dxf-acis-manifold-verifier`
- PR #4: OPEN, DRAFT, not merged.
- PR #4 head SHA: `1558e2b2a213d0f074bbf255585ddbd1fb124c4c`
- PR #4 synthetic merge SHA used by Actions: `48a7bc96e39bd32adfdf4b454f8c5349482a24ec`
- Branch comparison: 91 commits ahead of `main`, 0 behind; PR changes 132 files.
- Repository visibility: public. Repository permission available to this session: admin/maintain/push.
- No changes were made to `main`; no merge, release, package publication, or production deployment was performed.

## Inventory

### Runtime
- `src/ArenaStrike.Core`: shared deterministic simulation, state, validation, protocol and bot logic.
- `src/ArenaStrike.Server`: ASP.NET Core server, connection lifecycle, authoritative GameHost tick, metrics and WebSocket ingress.
- `UnityClient`: Unity 6.3.30f1 client, editor build scripts, touch input, presentation, localization and WebSocket transport.
- Unity Package Manager manifest currently has no package dependencies and no scoped registries.
- Server targets .NET 10; Core targets the shared Unity-compatible profile documented in ADR-002.
- Server is a single in-memory instance; no accounts, authentication, persistence or multi-instance coordination are implemented.

### Quality / tooling
- `ArenaStrike.sln`, .NET unit tests, repository invariant verifier and real WebSocket smoke test.
- Unity EditMode and PlayMode test assemblies exist.
- GitHub Actions cover .NET CI, Unity mobile, security, SBOM, container publication, plus optional/manual API, mobile and CAD scanners.
- Dockerfile and Compose are present; Compose is local-development configuration.
- Termux import/build scripts and Core DLL build scripts are present.

### Documentation
- Canonical architecture record: `docs/DECISIONS.md`.
- Roadmap: `docs/IMPROVEMENT_ROADMAP.md`.
- Security: `docs/SECURITY.md`.
- Operations: `docs/RUNBOOK.md`.
- Integration policy: `docs/INTEGRATIONS.md`.
- Permanent agent instructions: `AGENTS.md`.
- ChatGPT Project instructions copy text: `docs/CHATGPT_PROJECT_INSTRUCTIONS_AR.md`.
- Multiple dated phase logs now exist; use the newest evidence rather than treating historical snapshots as current.

## Verified CI evidence for this snapshot

The following Actions runs checked out the PR merge ref `48a7bc96e39bd32adfdf4b454f8c5349482a24ec`, corresponding to PR head `1558e2b2a213d0f074bbf255585ddbd1fb124c4c`.

| Check | Result | Evidence / notes |
|---|---|---|
| .NET Release build | **PASS** | CI run [48528460721](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460721), 0 errors |
| .NET tests | **PASS** | Same run, 44 tests |
| Repository invariants | **PASS** | Same run, `VERIFY PASSED` |
| Real server + WebSocket smoke | **PASS** | Same run, valid `welcome` received and smoke completed |
| Unity Core DLL build | **PASS** | Unity run [48528460677](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460677) |
| Unity .NET tests | **PASS** | Same Unity run, 44 tests |
| Unity EditMode/PlayMode | **BLOCKED** | Runner started but Unity licensing strategy was `<none>`; `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` were empty in job environment. This is a repository secret configuration blocker, not the earlier GameCI CLI HTTP 403. |
| Android APK | **NOT RUN / SKIPPED** | Depends on successful Unity test job |
| iOS Xcode export | **NOT RUN / SKIPPED** | Depends on successful Unity test job; no signed iOS application evidence |
| DevSkim | **PASS** | Run [48528460896](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460896) |
| Bearer | **PASS** | Run [48528460894](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460894) |
| OSSAR | **PASS** | Run [48528460622](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460622) |
| Microsoft Security DevOps | **PASS** | Run [48528460727](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460727) |
| Other scanner runs | **FAIL / STARTUP_FAILURE** | See runs listed below; do not interpret scanner startup failures as a clean security result. |

Additional observed failures on this PR head:
- Security workflow run [48528465720](https://github.com/live-egypt/ArenaStrike/actions/runs/48528465720): `startup_failure`.
- OSV-Scanner run [48528471986](https://github.com/live-egypt/ArenaStrike/actions/runs/48528471986): `startup_failure`.
- njsscan run [48528467950](https://github.com/live-egypt/ArenaStrike/actions/runs/48528467950): `startup_failure`.
- Hadolint run [48528463261](https://github.com/live-egypt/ArenaStrike/actions/runs/48528463261): `startup_failure`.
- Contrast Scan run [48528460623](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460623): failed because required Contrast Organization ID was absent; configured artifact path also refers to a Java JAR (`mypath/target/myartifact.jar`), which is not the ArenaStrike .NET build artifact.
- Unity workflow run [48528460677](https://github.com/live-egypt/ArenaStrike/actions/runs/48528460677): failed at Unity test activation due missing license credentials; Android/iOS jobs were skipped.

A workflow marked PASS proves that particular scanner executed successfully; it does not prove the entire repository is vulnerability-free. Startup failures are not passes.

## Important corrections to historical reports
- The earlier smoke-test failure is no longer current for this snapshot: the latest PR CI run passes and receives a valid `welcome`.
- The earlier GameCI HTTP 403 diagnosis is superseded for this snapshot: CLI v0.1.77 was restored from cache and the Unity image pulled successfully. The observed blocker is missing Unity activation configuration.
- Current .NET test count is 44, not the historical 39.

## Open review / security state
- PR #4 has 11 unresolved, non-outdated automated review threads at the latest review-thread query.
- Findings point to HTTP namespace URLs and local development/test endpoints. Each still needs contextual disposition; none was auto-resolved.
- `Program.cs` uses forwarded headers but does not define deployment-specific trusted proxy addresses/networks.
- `/ws` has no explicit browser Origin allowlist and no separately documented runtime policy enforcement for native clients that omit Origin.
- Application-level connection cap is 64; input rate cap is 60/sec per established connection. Distributed connection-rate and bandwidth controls still require edge and application verification.
- No authentication or durable identity exists. Display name is not identity.
- No physical Android/iOS device, IL2CPP device run, load/soak, packet-loss, thermal/battery, or production ingress evidence was found in this snapshot.

## Workflow inventory / consolidation warning
- Core project workflows: .NET CI, Unity mobile test/build, security baseline, GHCR manual publication, and manual DXF/ACIS verifier.
- Additional security/quality workflows include SBOM/Syft, APIsec, Appknox, Bearer, 42Crunch, EthicalCheck, Hadolint, MobSF, plus other pre-existing scanners visible in Actions.
- Multiple scans overlap in SAST/API/mobile coverage and several have startup/configuration failures. Do not delete or weaken scanners yet. First map exact coverage, action SHA, permissions, required secrets, trigger, and latest evidence; then consolidate only with equivalent or better coverage.
- Third-party workflow failures must not be hidden by changing them to `continue-on-error` or by removing their checks without a reviewed replacement.

## Next bounded implementation steps
1. Configure Unity Actions secrets in GitHub repository settings using the official Unity/GameCI-supported activation method. Never send secrets in chat. Re-run the Unity workflow; require non-zero EditMode and PlayMode test counts before treating Unity tests as PASS.
2. Once Unity tests pass, obtain Android APK and iOS Xcode export artifacts. Physical device and iOS signing tests remain separate gates.
3. Repair or disable only after explicit owner decision the Contrast Scan workflow: its missing organization configuration and Java artifact path do not match this .NET repository.
4. Investigate Security / OSV / njsscan / Hadolint `startup_failure` runs from their workflow setup logs and correct root causes.
5. Implement trusted proxy and WebSocket Origin policy only after exact deployment proxy CIDRs, browser origins, and native-client policy are supplied. Do not guess these values.
6. Resolve each of the 11 PR review threads with a contextual explanation and code evidence; request human security/networking review.
7. Keep PR #4 draft and unmerged until all required gates and explicit maintainer approval are satisfied.

## Release status
**BLOCKED — Prototype / Pre-release.** CI .NET + real WebSocket smoke is green for the inspected PR merge ref, but Unity activation/build, unresolved review threads, ingress policy, authentication/abuse controls, device validation, and load/soak evidence remain incomplete.

## Documentation commit evidence

- This inventory report: `85a4bc893a77bc137ee9d97ff770d4ccdf9a778d`.
- Roadmap evidence refresh: `1bf8ddfa3891fd326e8a4bab7a8f7e3d7709ee60`.
- README inventory link: `d13b539e0ad1b392f4088d6172538f39bac8abbb`.
- The above are documentation-only commits after the tested PR merge ref. Their exact-head CI status must be checked separately; do not infer that the new commits were tested by the earlier run.

## Follow-up implementation after inventory

- Updated `.github/workflows/arenastrike-unity-mobile.yml` in commit `6f168f4d2f12aefdafa1f0ddde64d6d72654ca7e`.
- Added a fail-fast preflight that checks only whether a supported Unity activation method is configured (either `UNITY_LICENSE`, or both `UNITY_EMAIL` and `UNITY_PASSWORD`). It never prints secret values.
- This avoids downloading/running the Unity container when activation is absent and emits a direct configuration error. It does not create a Unity license or make the Unity test/build gate pass.
- The Unity workflow still requires repository Actions secrets to be configured by the maintainer. Android/iOS jobs remain dependent on successful Editor tests.
- PR #4 recheck: still OPEN/DRAFT, not merged; 11 unresolved review threads; 96 commits ahead of `main`, 0 behind.
- No workflow run for the new workflow commit was returned at the time of this update. The preflight change is therefore **NOT YET VERIFIED BY CI**.

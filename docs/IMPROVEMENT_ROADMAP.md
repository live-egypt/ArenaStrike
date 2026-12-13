# ArenaStrike improvement roadmap and operating policy

## Product and technical objective
Deliver a lightweight, responsive, secure top-down multiplayer arena shooter for Android/iOS and desktop. Preserve the shared integer simulation and authoritative server unless profiling and measured product requirements prove that a replacement is superior.

## Architecture ownership

| Layer | Owns | Must not own |
|---|---|---|
| ArenaStrike.Core | Rules, movement, combat, collisions, deterministic state, validation, protocol data | Unity APIs, sockets, wall clock, rendering, external service SDKs |
| ArenaStrike.Server | Authoritative tick, sessions, connection lifecycle, rate limits, health/metrics, ingress integration | Client rendering or trusting client combat outcomes |
| UnityClient | Input, prediction presentation, interpolation, UI, camera, animation, audio, VFX, platform integration | Final hit/kill/damage decisions |
| CI / operations | Reproducible builds, tests, security scans, artifacts, deployment evidence | Bypassing release gates |

## Dependency admission policy
A new package/library is accepted only when all answers are recorded in `docs/DECISIONS.md`:
1. Which measured requirement does it solve?
2. Why cannot the existing platform/runtime solve it?
3. Supported Unity/.NET/IL2CPP/Android/iOS versions?
4. License, attribution, source provenance, maintenance and vulnerability history?
5. Binary size, transitive dependency count, startup/GC/CPU/network impact?
6. Does it introduce a second tick, physics authority, serializer, or networking stack?
7. What is the removal/rollback path?
8. Which tests prove compatibility and performance?

Prefer platform-native APIs and zero/low-dependency solutions for this small prototype. No dependency is added solely because a popular game uses it.

## Test portfolio
- Unit: rules, validation, math, state transitions.
- Property: invariants across randomized legal/illegal inputs.
- Determinism: fixed seeds and replay/state hashes across runtimes.
- Protocol: parser fuzzing, malformed/oversized/fragmented frames.
- Integration: real Kestrel + real WebSocket client/server protocol.
- Network impairment: RTT/jitter/loss/reorder/bandwidth/disconnect.
- Scenario: spawn, collision, weapons, reload, death/respawn, simultaneous events, bots.
- Soak/load: concurrent clients, slow readers, reconnect storms, memory and tick stability.
- Unity: EditMode, PlayMode, IL2CPP Android build, iOS export, real-device smoke.
- Performance: CPU/GPU/frame-time percentiles, GC, memory, thermal, battery, APK size, network bytes.
- Security: SAST, secrets, dependency review, workflow lint, fuzzing, ingress abuse tests.

## Operational policies

### Change policy
- Small, isolated commits and pull requests.
- Never rewrite protected branch history.
- Keep action references pinned to full SHA.
- Least-privilege workflow permissions.
- No secrets in logs, artifacts or source.
- Document all architectural decisions in the single `docs/DECISIONS.md`.

### Release policy
- Prototype/pre-release until all release gates pass.
- No public competitive launch without production WSS, proxy trust, rate limiting, identity/auth design, observability and incident response.
- Publish immutable image digests and signed/provenanced release artifacts.
- Staged rollout, rollback to last known-good digest, and post-deploy health checks.
- Human approval for production deployment and release.

### Maintenance policy
- Weekly: dependency/security/workflow review and CI health.
- Per change: .NET tests, invariant checks, smoke tests; Unity tests for client/core changes.
- Scheduled: replay suite, fuzz corpus, load/soak and mobile performance baselines.
- Monthly: review dependency/license status, supported platform versions, incident runbook and unresolved blockers.
- Every failure creates a reproducible issue/report; do not hide or silently waive it.

## Specialist review roles
Request review from the relevant qualified reviewer before closing high-impact gates:
- Gameplay/network engineer: prediction, interpolation, lag compensation, tick fairness.
- Simulation/physics engineer: deterministic movement, collision and hitboxes.
- Unity mobile engineer: URP, IL2CPP, thermal and device performance.
- Security engineer: WebSocket ingress, auth, abuse prevention, supply chain.
- SRE/backend engineer: capacity, observability, deployment and recovery.
- QA engineer: scenario matrix, exploratory and device testing.
- Technical artist/audio specialist: visual consistency, readability, asset budgets and licensing.

Do not invent approvals or mark a specialist review complete without an actual review record.

---

## Delivery sequence and autonomous maintenance policy (2026-12-09)

This sequence is the working backlog. A phase is complete only when its acceptance evidence is recorded in a dated `docs/PHASE_LOG_*.md` file and the relevant CI runs are green. Work must remain incremental; do not start later phases by bypassing a failed gate.

### Phase 0 — Import and repository integrity
- Keep PR #4 as the source-import review boundary; keep `main` unchanged until explicit approval.
- Resolve the discrepancy between ADR-001 (main-only) and the temporary import/automation branches. The only allowed exceptions are the already-open PR #3 and PR #4 during this migration; after the migration, all work returns to PRs targeting `main`.
- Verify repository invariants, action pinning, workflow permissions, package sources, and documentation ownership.
- Acceptance: source import is reviewed, required CI green, unresolved review threads triaged, and maintainer approval recorded.

### Phase 1 — Network correctness and WebSocket lifecycle (P0)
- Reproduce and fix the current `welcome`/duplicate-`hello` smoke failure. Preserve the invariant that one socket can create at most one player.
- Add regression coverage for one hello, duplicate hello before join assignment, duplicate hello after assignment, disconnect while join is pending, and reconnect.
- Expand real-WebSocket tests for fragmentation, invalid UTF-8, oversized messages, binary frames, malformed protocol payloads, slow readers, outbound queue saturation, and concurrent disconnect.
- Acceptance: repeatable smoke test passes; no ghost players, duplicate players, leaked tasks, or unbounded queues; tests exercise the actual Kestrel endpoint.

### Phase 2 — CI and Unity toolchain reproducibility (P0)
- Pin the Unity editor version to the exact version declared in `UnityClient/ProjectSettings/ProjectVersion.txt`.
- Verify that the selected GameCI editor image tag exists for that exact Unity version and requested module; do not rely on automatic version discovery or `latest` CLI/image selection.
- Keep .NET Core DLL build and Unity EditMode/PlayMode results separate in reporting.
- Acceptance: Unity EditMode/PlayMode run starts and completes; Android IL2CPP APK and iOS Xcode export complete in a licensed runner; artifacts are inspected, not merely uploaded.

### Phase 3 — Workflow and artifact supply-chain security (P0/P1)
- Remove moving `:latest` image tags from all release/publish paths. Use immutable commit/version tags and record the resulting image digest.
- No automatic container publication on ordinary pushes to `main`; publication requires an explicitly approved release workflow.
- Pin every third-party workflow action to a verified 40-character commit SHA with a version comment; pin runners to supported explicit images such as `ubuntu-24.04`.
- Validate workflow permissions, fork behavior, secret exposure, artifact retention, and provenance.
- Acceptance: workflow lint/security checks pass and a dry-run/release review proves no unintended publishing path exists.

### Phase 4 — Ingress and abuse resistance (P1)
- Configure explicit `KnownProxies`/`KnownNetworks`; ignore forwarded headers from untrusted sources.
- Add a browser WebSocket Origin allowlist and a separately documented/tested native-client policy for clients without Origin.
- Enforce handshake timeout, per-IP connection and connection-rate limits, concurrent sockets, message sizes/rates, idle timeouts, and bandwidth budgets at both edge and application layers.
- Acceptance: ingress integration tests cover trusted/untrusted proxy headers, allowed/denied origins, native clients, connection floods, and slow/oversized messages.

### Phase 5 — Determinism, fairness, and gameplay QA (P1/P2)
- Create deterministic replay fixtures with explicit seed/config/input streams and stable state hashes.
- Run the same replay corpus on .NET and Unity/IL2CPP.
- Add scenario/property tests for collision edges, spawn contention, simultaneous events, reload interruption, projectile ordering, and bot behavior.
- Measure latency/jitter/loss before deciding on interpolation or lag-compensation changes.
- Acceptance: replay hashes match across runtimes; fairness changes are backed by reproducible test evidence and specialist review.

### Phase 6 — Mobile performance and release readiness (P1/P2)
- Establish representative Android low/mid/high device baselines.
- Measure frame-time percentiles, CPU/GPU, GC, memory, thermal behavior, battery, startup, and network usage.
- Validate touch/multitouch, safe areas, Arabic RTL rendering, background/resume, production cleartext policy, and WSS connectivity on real devices.
- Acceptance: Android/iOS artifacts and device smoke results are recorded; release gates and incident/rollback procedures are complete; human release approval exists.

### Autonomous maintenance operating rules
- During an active work session, inspect current GitHub state first, choose the highest-priority unblocked item, implement one bounded change, run relevant checks, document evidence, and push only to the authorized review branch.
- GitHub Actions may perform scheduled, deterministic checks (dependency/security/workflow scans and CI) but must not autonomously merge, publish, deploy, rotate secrets, or change infrastructure.
- A chat assistant cannot guarantee continuous execution between sessions. Do not describe scheduled workflows as an always-running engineering agent; they are bounded automation jobs with explicit triggers and recorded results.
- When a dependency is unavailable (Unity license, device, specialist reviewer, CAD sample, or required secret), record **BLOCKED** with the exact missing evidence. Do not fabricate results or silently skip the gate.
- At each session boundary, leave the repository with a current phase log, a clear next action, and no uncommitted local-only changes.

## Initial blockers snapshot — 2026-12-09 (historical, before the wire protocol fix)
- PR #4 head `46d9e8a36f3ab9de3e06e47d04cf063856aa14d7`: .NET build PASS; 39/39 .NET tests PASS; repo verifier PASS; real WebSocket smoke FAIL while waiting for welcome after duplicate hello (run `48333483569`).
- Unity run `48333483640`: Core DLL build PASS and .NET tests PASS; Unity tests BLOCKED/FAIL before test execution because GameCI requested a nonexistent `unityci/editor:ubuntu-6000.3.30f1-linux-il2cpp-3` image; Android/iOS jobs SKIPPED.
- PR #4 has 11 unresolved automated security review threads. Each requires contextual triage.
- PR #3 workflow currently violates repository workflow policy by using `ubuntu-latest` and mutable action tags; fix and verify before merge.
- GHCR workflow currently publishes a moving `:latest` tag and runs on ordinary `main` pushes; this must be corrected before enabling publication.
- `Program.cs` has no explicit trusted-proxy allowlist or WebSocket Origin policy. Production ingress remains a release blocker.
- No merge, package publication, production deployment, or public competitive release is authorized by this roadmap.

## Verification update — 2026-12-09

### Verified evidence

- **PR #4 head at the successful run:** `0950e09ffc5ab35693876d49b06a9a5af196a5de`.
- **CI PASS:** [run 48413477370](https://github.com/live-egypt/ArenaStrike/actions/runs/48413477370) completed successfully. .NET build passed, **41/41 NUnit tests passed**, repository invariant verification passed, and the real WebSocket smoke test passed.
- The WebSocket smoke evidence includes: handshake, no snapshot before hello, pending-join disconnect without a ghost player, whitespace-formatted hello, duplicate hello creating exactly one player, snapshot receipt, ping/pong, invalid-name rejection, and per-connection rate limiting.
- The original wire-parser defect was root-caused: the parser assumed compact JSON property syntax while the smoke client emitted valid JSON with whitespace. The parser now accepts JSON whitespace and bounds integer parsing before multiplication; regression tests cover both.

### Changes made after the verified CI commit — pending a fresh run

- Unity workflow (`.github/workflows/arenastrike-unity-mobile.yml`) pins GameCI CLI `v0.1.77`, Unity editor `6000.3.30f1`, and container image version `4`; test and iOS jobs use Linux images, Android IL2CPP uses the Windows runner/image.
- The automatic APK-to-GitHub-Release job was removed. Mobile workflow now produces test/build artifacts only.
- GHCR publishing is now `workflow_dispatch` only, requires the exact confirmation input `PUBLISH`, does not run on normal pushes/tags, does not publish `latest`, and records the pushed registry digest. No image was published.
- Added Unity runtime, Editor, EditMode test, and PlayMode test assembly definitions with tracked metadata.
- Pinned the DXF verifier to upstream commit `89e2aef4393a98691719ade57726f18026d3134c` and pinned the checkout/artifact actions. The CAD workflow remains manual and independent of game CI.
- Recorded ADR-014 for the optional CI-only DXF/ACIS verifier and updated the Unity CI runbook and security permission policy.

The workflow run set for the newer head `6c97b634f5d29d15e8af642fa05ce44caf9ad78a` was queued when this log was prepared. These workflow/asmdef changes are therefore **NOT VERIFIED** by Unity import, EditMode/PlayMode, Android, or iOS evidence yet. Do not infer success from the earlier .NET-only CI run.

### Current blockers and required evidence

1. **Unity activation:** a prior GameCI log showed `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` as empty. A maintainer must set the three repository Actions secrets securely; never send them through chat or commit them.
2. **Unity assembly import:** new asmdefs must be imported by Unity 6000.3.30f1. Verify non-zero EditMode and PlayMode discovery counts, then pass both suites.
3. **Android IL2CPP:** verify the Windows container workflow completes, outputs a non-empty APK, installs and launches on representative Android 12+ devices, and survives thermal/soak checks.
4. **iOS:** verify Xcode project export, then use a macOS/Xcode signing lane and real iOS devices. Linux export is not a signed App Store build.
5. **WebSocket hardening:** fragmentation, strict UTF-8 rejection, binary-frame rejection, oversized fragmented payload, slow readers, disconnect races, reconnect and network handover still require explicit tests.
6. **Ingress and identity:** browser Origin allowlist, separate native-client policy, explicit trusted proxy addresses, TLS/WSS, identity/authentication, abuse controls and multi-instance limits remain release blockers.
7. **Security workflows:** several repository/vendor scans still report failures or startup failures. Their individual logs and permissions must be triaged; no finding is dismissed without evidence.
8. **Release operations:** no production image, release, deployment, secret rotation or merge is authorized by this phase.

### Similar-project research — reuse patterns, not stacks

- [OVERRUN](https://github.com/Mahdi-mortazavi/overrun) demonstrates a pure shared simulation used by client and authoritative server, and procedural content/AI ideas. Its JavaScript/Cloudflare implementation is a reference, not a dependency.
- [NetArena-Netcode](https://github.com/Ashlay83/NetArena-Netcode) documents prediction, reconciliation, lag compensation, delta snapshots, replay determinism, bot load tests, network impairment and operational metrics. Treat its proposed multi-service stack as a comparison only; do not port Redis, MongoDB, TypeScript or WebSocket libraries into ArenaStrike without measured need and an ADR.
- [Colyseus load testing](https://docs.colyseus.io/tools/loadtest) is useful for the methodology: scripted virtual clients, multi-process load generation, and monitoring the load generator itself so it does not become the bottleneck. Implement an ArenaStrike-native C# headless client against the real protocol rather than adopting the Colyseus stack.
- [GameCI Test Runner](https://game.ci/docs/github/test-runner/) and [Builder](https://game.ci/docs/github/builder/) document pinned CLI/editor versions and configurable container image versions. The runner must have a valid Unity license and real test assemblies before its green result is meaningful.
- [Microsoft forwarded-header guidance](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0) reinforces that only explicitly trusted proxies should supply forwarded client/scheme data.

### Next sequence

1. Confirm latest CI and workflow YAML validity.
2. Fix any Unity import/assembly errors until EditMode and PlayMode both pass.
3. Capture Android/iOS CI and device evidence; keep mobile performance optimization measurement-driven.
4. Add server protocol fuzz/edge-case and deterministic replay suites.
5. Implement auth, ingress policy, trusted proxy configuration and observability under specialist review.
6. Run multi-client load, latency/jitter/loss and soak profiles; record p50/p95/p99 CPU/memory/bandwidth/tick data before tuning.
7. Request human networking, Unity/mobile, security and QA review before changing PR #4 from draft or considering merge.

## 2026-12-10 archive verification and protocol hardening update

- Attached `ArenaStrike-Enhanced-Final.zip` did **not** match the user-declared SHA-256. Actual attached hash: `2da8f66d007aae4923d022e5d25ab880d2fddc789bd715ba44460b9a4d7fb8fd`; the claimed hash was `a99da65520421374b4cf13db728fef4d878d52cc3bb03c74eb103632bddb5e6f`. The attached archive still contained the `ipKey` use-before-declaration defect, compact-only JSON helper matching, and the old Unity workflow with automatic release creation. No archive extraction or source overwrite was performed.
- On PR #4, completed snapshot JSON handling for whitespace around array properties and decoding of standard JSON escapes, including `\"` and `\uXXXX`. Added three regression tests.
- **PASS:** [CI run 48420401327](https://github.com/live-egypt/ArenaStrike/actions/runs/48420401327) on `e5fae06d4d25374e9c39bf17313bccbe2b754dfc`: build, 44/44 NUnit, repository invariant checks, and live WebSocket smoke.
- **Unity:** run [48420401273](https://github.com/live-egypt/ArenaStrike/actions/runs/48420401273) had Core DLL and .NET tests passing; Editor Test Runner was still in progress at the last check. Android/iOS remain unverified.
- Per-IP connection limiting remains a separate blocked design item because the current server endpoint does not pass the client IP into `ConnectionManager`; proxy trust and forwarded-address policy must be resolved first.
- PR #4 remains draft; no merge or publication. See `docs/PHASE_LOG_2026-12-10_ARCHIVE_VERIFICATION.md` for the exact archive and CI evidence.



## Verification update — 2026-12-10 — Enhanced v2 archive

- **Archive identity/integrity PASS:** `ArenaStrike-Enhanced-v2.zip`, actual SHA-256 `cce7ddfc8769ca79af52f7a752aa43f264eec68c6d5c8406a1b88f8be4efb8c7`, 133,236 bytes, 132 ZIP entries, 349,457 expanded bytes. ZIP integrity and path/symlink checks passed. `python tools/verify-repo.py` returned `VERIFY PASSED` in an isolated temporary extraction.
- **Selective source sync NOT APPLIED:** the archive's wire parser is weaker than the already-tested PR implementation; the archive's Unity workflow would reintroduce tag-triggered GitHub Release creation and `contents: write`; and its per-IP limiter lacks an adequately safe address/trust boundary and bounded counter lifecycle. The review and exact acceptance rationale are in `docs/PHASE_LOG_2026-12-10_ARCHIVE_V2_REVIEW.md`.
- **Current PR #4 Core CI PASS:** run [48420737188](https://github.com/live-egypt/ArenaStrike/actions/runs/48420737188), build + 44/44 NUnit + invariant verifier + real WebSocket smoke.
- **Unity BLOCKED:** run [48420737184](https://github.com/live-egypt/ArenaStrike/actions/runs/48420737184) built Core and passed .NET tests, then failed before Unity test discovery because GameCI had no license activation strategy. Android/iOS jobs were skipped.
- **Security coverage PARTIAL:** MobSF, Microsoft Defender, Codacy, DevSkim, OSSAR, Bearer, Bandit and PSScriptAnalyzer passed. SecurityCodeScan, OSV-Scanner, Hadolint, njsscan and Security failed at startup without job records. Contrast failed because the workflow still references a placeholder JAR and lacks required organization configuration. These failures are not clean scans.
- PR #4 remains OPEN/DRAFT; 11 DevSkim threads remain unresolved; no qualified specialist approval is recorded. PR #3 remains separate. No merge, release, package publication, deployment, or change to `main` occurred.


## Revalidation update — 2026-12-10 — PR #4 head `a09ed5909d43c9761078733bdb54c75d40c0e773`

- PR #4 remains OPEN/DRAFT against `main`; PR #3 remains a separate OPEN DXF workflow PR. No merge or change to `main`.
- Current review inventory: 11/11 DevSkim review threads remain unresolved. The only submitted review found is an automated COMMENTED review; no qualified networking/security/Unity/QA specialist approval is recorded.
- Core CI run [48431813409](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813409) is PASS for this recorded head.
- Unity Mobile run [48431813457](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813457) is FAIL/BLOCKED by Unity licensing/test-runner availability; Android/iOS outputs are not verified.
- Security scans are partial: Bandit, PSScriptAnalyzer, Codacy, DevSkim, Bearer, MobSF, Microsoft Defender and OSSAR passed. Security, Hadolint, OSV-Scanner, njsscan and SecurityCodeScan failed at startup; Contrast failed its placeholder/configuration setup. These are not clean security coverage.
- Source reinspection found `Program.cs` currently enables forwarded headers without an explicit `KnownProxies`/`KnownNetworks` allowlist and exposes `/ws` without a visible browser Origin allowlist. Treat both as P1 ingress blockers; never trust arbitrary forwarded headers. Native clients require a separately documented policy.
- Existing connection code has a bounded outbound queue and a pending-join guard, but the smoke test does not prove fragmentation, invalid UTF-8, binary frames, oversized payloads, slow-reader behavior or reconnect/disconnect race coverage.
- Evidence and acceptance criteria are recorded in `docs/PHASE_LOG_2026-12-10_REVALIDATION.md`.
- Next slice: design a minimal trusted-proxy and WebSocket Origin policy with integration tests on PR #4, then request security/backend specialist review. Do not infer production proxy addresses or allowed origins. Unity/mobile remains BLOCKED until a supported licensing environment exists.
- No application code, workflow, dependency, review resolution, merge, publication or deployment was performed in this revalidation slice.

## Live revalidation — 2026-12-10 — PR #4 head 547bef74

- Current repository snapshot: PR #4 remains OPEN/DRAFT against `main`; head `547bef74ed33368ab90cac98b8b69b1a300da23c`; `main` remains `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`. PR #3 remains separately OPEN. No merge or main-branch write occurred.
- Core CI **PASS** on this exact head: [run 48440330413](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330413).
- Unity Mobile run [48440330500](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330500) was **IN_PROGRESS** at inspection time. Do not report Unity tests or mobile artifacts as passing until the run completes and its test discovery/build artifacts are inspected.
- Bandit, Codacy, Bearer, PSScriptAnalyzer, MobSF, and DevSkim completed **PASS** on this head. Microsoft Defender and OSSAR were still **IN_PROGRESS** at inspection time. Security, Hadolint, OSV-Scanner, njsscan, and SecurityCodeScan completed with **startup_failure**; scan coverage is therefore incomplete, not clean.
- PR #4 still has 11 unresolved automated review threads. The only submitted review is an automated GitHub Advanced Security **COMMENTED** review; no qualified specialist approval is recorded. No thread was resolved.
- Reinspection of `src/ArenaStrike.Server/Program.cs` confirms `UseForwardedHeaders` is configured without explicit `KnownProxies`/`KnownNetworks`, and `/ws` has no visible browser Origin allowlist. This remains a P1 ingress blocker. Do not invent proxy addresses or production origins. Native clients without Origin need a separately documented policy.
- The current test project explicitly covers Core and intentionally avoids a server TestHost dependency; the real server is covered by `tools/smoke-test.py`. Therefore ingress behavior must be verified against the real Kestrel/WebSocket endpoint, not by claiming existing Core tests cover it.
- **Next implementation gate:** inspect and extend the real-server smoke harness to exercise trusted/untrusted forwarded headers and browser/native Origin cases; then implement configuration with deny-safe production behavior and explicit local-development behavior. Request security/backend specialist review. Do not add a package or alter Core.
- Unity activation remains **BLOCKED** until a supported licensed runner is available. The user currently works from Android only; do not prescribe Unity Hub/Editor steps that require a desktop environment.
- No application code, workflow, dependency, secret, infrastructure, review resolution, merge, publication, or deployment was changed in this documentation update.


## Integration program — 2026-12-10

- Added `docs/INTEGRATIONS.md` as the single inventory for Unity packages/plugins, GitHub automation/security tools, ChatGPT-connected developer apps, content/design/research tools, and possible operations integrations.
- **Baseline verified:** `UnityClient/Packages/manifest.json` currently has no package dependencies or scoped registries. `UnityClient/Assets/Plugins/README.md` documents only the generated Core DLL workflow; no third-party Unity plugin is approved by the current baseline.
- **Architecture rule:** ChatGPT-connected apps are developer-side tools, not embedded game capabilities. They may assist with research, design, code review, issue/CI evidence, and documentation only through authorized scopes. They do not receive player secrets and cannot affect simulation outcomes.
- **NOT ADMITTED:** Supabase/database persistence, new hosting providers, in-game AI services, external runtime SDKs, additional networking/serialization stacks, and new Unity packages. Each needs a concrete requirement, ADR, security/privacy/license review, platform compatibility evidence, tests, and human approval.
- **Next:** Inventory each existing workflow's trigger, permissions, pinned action SHA, coverage, overlap, and exact-head run result; repair startup failures before considering consolidation. Audit Unity asset provenance/licensing. Keep Unity mobile build BLOCKED until licensed runner credentials and actual artifacts are available.
- **No merge, release, deployment, infrastructure change, secret change, or runtime dependency addition is authorized by this phase.**


## Live CI revalidation — 2026-12-10 — PR #4 head 555072475b8b6e94c1eaeb093ea9d4863bd4dcb4

- PR #4 remains OPEN/DRAFT against `main`; no merge or main-branch write occurred.
- Core CI **PASS** on exact head: [run 48450412001](https://github.com/live-egypt/ArenaStrike/actions/runs/48450412001). The Unity workflow built `ArenaStrike.Core.dll` and .NET tests passed **44/44**, but Unity EditMode/PlayMode did not start: the runner reported that no Unity license activation strategy could be determined because `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` were empty. [Unity run 48450412099](https://github.com/live-egypt/ArenaStrike/actions/runs/48450412099). Android and iOS jobs were skipped.
- Contrast scan **FAIL**: [run 48450412066](https://github.com/live-egypt/ArenaStrike/actions/runs/48450412066) uses the sample path `mypath/target/myartifact.jar` and fails because `CONTRAST_ORGANIZATION_ID` is absent. This is an unconfigured optional vendor template, not a valid project scan. Do not add credentials or broaden the allowed-secrets policy without an ADR and explicit approval. Contrast documentation confirms .NET source-code scans are supported, but artifact preparation and account configuration still need deliberate setup.
- OSV-Scanner, njsscan, Security, Hadolint, and SecurityCodeScan each returned **startup_failure** with no jobs exposed by the Actions API. Cause remains **UNKNOWN/BLOCKED**; do not label these scans clean or infer a YAML root cause. Runs: 48450420754, 48450419334, 48450417810, 48450416147, 48450414535.
- PSScriptAnalyzer, Codacy, Bandit, CI, Bearer, OSSAR, MobSF, DevSkim, and Microsoft Defender returned **PASS** on this head. Scan analyze workflow returned **FAIL** (run 48450412066 is Contrast; separate workflow ID/run details need further correlation before attribution).
- PR #4 has **11 unresolved DevSkim review threads**. Findings cover HTTP URLs and localhost references in Android manifest, server bootstrap, client bootstrap, WebSocket client and smoke tests. These require contextual triage; development/test localhost references are not automatically production vulnerabilities. No thread was resolved.
- The current `Program.cs` still configures forwarded headers without an explicit trusted-proxy allowlist and the `/ws` endpoint has no visible browser Origin allowlist. These remain P1 ingress blockers.
- Workflow audit is **IN PROGRESS, not closed**. Sampled vendor workflows include legacy `ubuntu-latest` runners, mutable action tags and/or template placeholders, contrary to `docs/SECURITY.md`. Complete the workflow inventory and identify the exact startup-failure cause before changing coverage. Do not disable scans to obtain green CI.
- No application code, workflow, dependency, secret, infrastructure, review-thread state, merge, publication or deployment was changed in this revalidation slice.
- Next: correlate startup-failure check suites to repository/workflow policy; inspect every workflow for action SHA pinning, runner pinning, least-privilege permissions, secret scope, trigger safety, and duplicate coverage; then fix one evidenced root cause at a time. Unity activation remains blocked pending secure maintainer configuration of the licensed runner.


## Workflow audit and first corrective slice — 2026-12-10

- Enumerated all **30** workflow YAML files under `.github/workflows`. The audit is not closed: legacy/vendor workflows still use mutable action tags and/or moving runner labels, and several optional integrations reference secrets outside the currently documented allowlist. These must be classified as approved integrations, manual-only optional scans, or removed unused templates; do not add secrets merely to satisfy copied vendor examples.
- Confirmed exact startup-failure runs still have no job records available through the Actions API. Their cause remains **UNKNOWN**; no speculative workflow edits are justified.
- Corrected `.github/workflows/anchore-syft.yml`: now uses `ubuntu-24.04`, SHA-pinned checkout and Anchore SBOM action, builds a CI-tagged local image, generates an SPDX image SBOM, and uploads it as a workflow artifact using a pinned upload-artifact action. Removed broad `contents: write` and disabled dependency-submission/release-asset side effects. This preserves SBOM generation while aligning with least privilege. The action's official metadata confirms these inputs and the dependency snapshot behavior [Anchore action metadata](https://github.com/anchore/sbom-action/blob/dfcb83b97731532d72be422cbc51ee64adb6fd56/action.yml).
- Commits: `4d7d6cb274a0a56a03d2fdd7c67e456a6c354952` (workflow correction), `8c16ae584fc6475b20b6948744cf385c2b4a9326` (output directory preparation).
- CI on `8c16ae584fc6475b20b6948744cf385c2b4a9326` was queued/in progress at inspection; **no result is claimed**. Anchore job run [48451541358](https://github.com/live-egypt/ArenaStrike/actions/runs/48451541358).
- Next: wait for exact-head results, inspect SBOM artifact content and build logs; then classify and correct the remaining workflow policy violations in small batches. Do not close this phase until all 30 workflows have an explicit disposition and required checks are green.


## CI follow-up — confirmed container build path defect (2026-12-10)

- Confirmed Anchore's failure was not a tool crash: the job tried to open a nonexistent repository-root `Dockerfile`. The supported image definition is `src/ArenaStrike.Server/Dockerfile`.
- Corrected Anchore and Hadolint to target the actual server Dockerfile. Hadolint runner/action references were also aligned with pinned-action and fixed-runner policy.
- Commits: `2dda97f7b8b9e53b8b4794367ac4982122c870ec`, `8007bdacd9a43645a96c1f80eb16aa5cbb37cee5`.
- Re-run results on latest head are pending. Five other startup failures still expose no jobs or root-cause details through the Actions API; they remain blocked and must not be disabled or declared fixed.


## Verified CI follow-up — 2026-12-10

- .NET CI and build/test/smoke passed on head `ffaeb421df42dbd50896f7a6882825f5212d1c65`: [CI run](https://github.com/live-egypt/ArenaStrike/actions/runs/48451809186).
- Anchore successfully built the actual server Dockerfile, generated SPDX 2.3, and uploaded artifact `arenastrike-image-sbom`. Artifact ID `16356392276`, SHA-256 `305671ed99eb572fde8dc714cea158529071fc8d5232207bb8a0e1f967877d3c`; ZIP/JSON parsed successfully and contains 13 package entries. SBOM is inventory evidence, not a vulnerability-free certification.
- Unity Core DLL and .NET tests passed, but Unity EditMode/PlayMode failed because no GameCI license activation method is configured; Android/iOS jobs were skipped. This remains blocked until a maintainer configures the Unity license securely.
- Contrast Scan failed due missing Organization ID and placeholder JAR path. NowSecure template is also unconfigured (placeholder group ID and required NS_TOKEN). Treat both as optional vendor integrations pending explicit account approval and actual Unity-produced APK/IPA artifacts; do not add secrets or claim coverage.
- Seven workflows still end in startup_failure with no jobs/logs exposed: OSV-Scanner, Hadolint, Security, SecurityCodeScan, njsscan, Debricked, CRDA. Root cause remains unknown, not a license to disable them.
- 11 DevSkim PR review threads and P1 ingress findings remain open. Audit remains **NOT CLOSED**.


## Ingress security follow-up — 2026-12-10

- Re-inspected PR #4 head `9874b27489da78dea817728a8b95ad14434f5d18`. `Program.cs` enables forwarded headers but contains no deployment-specific trusted proxy allowlist; `/ws` accepts upgrades without a visible browser Origin allowlist.
- This does **not** prove that arbitrary forwarded headers are currently trusted: ASP.NET Core has built-in trusted-proxy defaults. The gap is that the deployment's actual proxy trust boundary is not explicitly configured or tested.
- No proxy IP/CIDR, browser origin, or native no-Origin policy can be safely invented from repository data. These values are deployment inputs and remain **BLOCKED** pending the actual hosting topology and client endpoint list.
- Updated `docs/SECURITY.md` and `docs/RUNBOOK.md` to make the ingress gate explicit, separate browser Origin protection from authentication, and require real-Kestrel tests.
- Latest exact-head CI evidence at inspection: Core CI PASS [run 48452642747](https://github.com/live-egypt/ArenaStrike/actions/runs/48452642747); Anchore SBOM PASS [run 48452642959](https://github.com/live-egypt/ArenaStrike/actions/runs/48452642959). Unity workflow FAIL [run 48452642929] due to licensing configuration; Unity tests/mobile builds remain unverified. Security, Hadolint, OSV-Scanner, njsscan and SecurityCodeScan show startup_failure [runs 48452649778, 48452645918, 48452648441, 48452647206, 48452644685]; root cause unavailable from exposed run records. The scan-analyze workflow also failed [run 48452642859]; its exact step-level cause requires log inspection.
- PR #4 remains OPEN/DRAFT, 11 automated DevSkim review threads remain unresolved. No specialist review is recorded.
- Next: obtain the approved proxy IP/CIDR list, browser Origin list, and native-client no-Origin decision; then implement configuration and real-server tests in one bounded security change. Do not merge, publish, deploy, or resolve review threads without evidence and approval.


## Live repository re-inventory — 2026-12-10

Use [the dated repository inventory and CI evidence](PHASE_LOG_2026-12-10_REPOSITORY_INVENTORY.md) as the current baseline; older phase-log results are historical.

### Current evidence
- PR #4 head: `1558e2b2a213d0f074bbf255585ddbd1fb124c4c`; PR merge ref tested by Actions: `48a7bc96e39bd32adfdf4b454f8c5349482a24ec`.
- .NET Release build: **PASS**; 44 .NET tests: **PASS**; repository invariant verification: **PASS**; real WebSocket smoke including welcome: **PASS** (run 48528460721).
- Unity Core DLL and .NET tests: **PASS**; Unity Editor tests: **BLOCKED** because Unity activation secrets were absent; Android and iOS jobs were skipped (run 48528460677).
- DevSkim, Bearer, OSSAR and Microsoft Security DevOps completed successfully. Several other scanners have startup failures or missing third-party configuration; details are in the dated inventory.
- PR #4 remains OPEN/DRAFT with 11 unresolved automated review threads. No merge or release is authorized.

### Phase gate status refresh
| Phase / gate | Current state | Exit evidence still required |
|---|---|---|
| Repository import + baseline .NET | **PARTIAL** | Unity test/build and PR review closure |
| Deterministic Core | **PARTIAL** | Cross-runtime deterministic replay/state hashes, IL2CPP verification |
| WebSocket correctness baseline | **PARTIAL** | Fuzz/fragmentation/disconnect/slow-reader/reconnect matrix; latest smoke alone is insufficient |
| Ingress security | **BLOCKED** | Real trusted proxy CIDRs, browser origin allowlist, native policy, Kestrel regression tests |
| Identity and abuse controls | **BLOCKED** | Authentication/identity decision, abuse model and rate/connection controls |
| Mobile validation | **BLOCKED** | Unity activation, EditMode/PlayMode, Android/iOS artifacts, physical devices and profiling |
| Performance and scale | **NOT RUN** | Latency/jitter/loss/load/soak, CPU/GPU/frame/GC/memory/thermal/battery evidence |
| Release readiness | **BLOCKED** | All above, incident readiness, specialist reviews and explicit human approval |

### Next implementation order (do not skip gates)
1. Configure Unity license activation secrets through GitHub Settings using the documented Unity/GameCI method; never paste credentials into chat or repository files. Re-run Unity and verify non-zero Editor test counts.
2. Obtain Android APK and iOS Xcode export artifacts, then schedule physical device validation.
3. Audit scanner failures and overlap. Fix misconfigured scanners with correct artifact types/credentials; do not use `continue-on-error` to manufacture green CI.
4. Obtain actual deployment proxy/origin values, then implement ingress policy and real-Kestrel tests. Do not invent allowlist values.
5. Triage all unresolved PR review threads with evidence and qualified review.
6. Add protocol fuzz, deterministic replay, network impairment and soak tests.
7. Only after all gates pass, request explicit approval to mark PR ready and merge.



## Connected developer-tool enablement — 2026-12-10 refresh

**Status: DOCUMENTED / PARTIAL.** This is a cross-cutting development workflow, not a shipped-game feature and not a reason to skip Phases 0–6.

- The current ChatGPT session exposed 52 provider/tool namespace families. The project-relevant families and task routing are catalogued in docs/INTEGRATIONS.md.
- GitHub repository access was verified for live-egypt/ArenaStrike. External account connections, workspace IDs, OAuth scopes, and write permissions for other providers remain unverified until the specific provider is inspected at the time of use.
- Use connected tools for bounded developer-side work: repository inspection, evidence-backed research, design handoff, asset-quality review, QA tracking, and documentation/media production.
- Coding agents must receive a narrow task and an authorized branch; their output is untrusted until diff review and applicable tests pass.
- Data/work-management tools remain tracking aids only. They are not player databases, identity systems, telemetry stores, or gameplay authorities.
- Hosting, database, and deployment providers remain evaluation-only. No production deployment, runtime service, persistence, or new SDK is admitted by this workstream.

### Acceptance criteria

1. The integration registry identifies the provider family, intended project task, data boundary, permission gate, and prohibited actions.
2. Each provider connection and scope is verified individually before a first external write; no global/all-provider permission grant is assumed.
3. Repository changes remain reviewable through GitHub PRs and exact-head CI evidence.
4. Imported assets have recorded provenance/license and pass Unity import, compatibility, size, and performance checks.
5. No ChatGPT tool, agent, API, database, or hosted service is embedded in ArenaStrike.Core, ArenaStrike.Server, or UnityClient without a separate approved ADR.
6. No phase or release gate is marked complete solely because a connected tool reports success.

### Next actions

- Use GitHub as the primary audit/control plane for each repository task.
- On the first relevant design/asset task, verify the exact provider account and scopes before exporting anything into UnityClient.
- On the first QA-tracking task, use one authorized workspace (Airtable or Coda) rather than duplicating records across providers.
- Keep all infrastructure/runtime choices blocked until an evidence-backed ADR and explicit human approval exist.


## Workflow disposition update — 2026-12-10 — current PR #4 head

- PR #4 head inspected: `eb0b0a126ea26ac6c54cde1653cf5a085a8c82ca`; the current exact-head CI run [48609064620](https://github.com/live-egypt/ArenaStrike/actions/runs/48609064620) passed .NET Release build, NUnit tests, repository invariant verification, and the real Kestrel/WebSocket smoke test.
- Anchore SBOM run [48609065027](https://github.com/live-egypt/ArenaStrike/actions/runs/48609065027) passed container build, SPDX generation, and artifact upload.
- Unity run [48609064630](https://github.com/live-egypt/ArenaStrike/actions/runs/48609064630) built Core DLL but failed its secret-presence preflight because `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` were absent; EditMode/PlayMode and Android/iOS jobs were skipped.
- Security, Hadolint, and OSV-Scanner runs [48609068911](https://github.com/live-egypt/ArenaStrike/actions/runs/48609068911), [48609071748](https://github.com/live-egypt/ArenaStrike/actions/runs/48609071748), and [48609074499](https://github.com/live-egypt/ArenaStrike/actions/runs/48609074499) returned `startup_failure` with zero job records. Root cause remains **UNKNOWN / BLOCKED**; do not infer YAML or permission causes.
- Contrast run [48609064337](https://github.com/live-egypt/ArenaStrike/actions/runs/48609064337) failed at the scanner action. Inspection confirmed the workflow still contained a placeholder JAR path, an unapproved Contrast secret dependency, mutable action references, and `ubuntu-latest`. The unconfigured vendor template was removed from active workflows; this is not a successful scan or a waiver of required security coverage. See `docs/INTEGRATIONS.md`.
- 11/11 automated DevSkim review threads remain unresolved; no qualified specialist review is recorded.
- The ingress policy remains a release blocker: real trusted proxy addresses, browser origins and native-client no-Origin policy are not present in repository configuration and must not be invented.



## Live revalidation — 2026-12-10 — PR #4 head c3104b176cc19e21a23032b697fa0be64fde8da2

- PR #4 remains OPEN / DRAFT against `main`; PR #3 remains OPEN and independent. `main` remains `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`. No merge, release, or deployment occurred.
- **PASS** .NET CI [run 48625671702](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671702): Release build, NUnit, repository invariant verifier, and real Kestrel/WebSocket smoke all passed.
- **PASS** Anchore SBOM [run 48625671739](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671739): image build, SPDX SBOM generation, and artifact upload passed. This is inventory evidence, not a vulnerability-free result.
- **PASS** Bearer [48625671728](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671728), MobSF [48625671693](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671693), Bandit [48625671797](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671797), DevSkim [48625671801](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671801), Codacy [48625671707](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671707), PSScriptAnalyzer [48625671680](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671680), Microsoft Defender [48625671671](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671671), and OSSAR [48625671611](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671611).
- **BLOCKED** Unity Mobile [run 48625671842](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671842): Core DLL build passed, but the job log explicitly reports `HAS_UNITY_LICENSE=false`, `HAS_UNITY_EMAIL=false`, and `HAS_UNITY_PASSWORD=false`. Unity EditMode/PlayMode did not run; Android and iOS jobs were skipped. No Unity artifact or device validation is claimed.
- **BLOCKED / UNKNOWN ROOT CAUSE** Security [48625674384](https://github.com/live-egypt/ArenaStrike/actions/runs/48625674384), Hadolint [48625679872](https://github.com/live-egypt/ArenaStrike/actions/runs/48625679872), and OSV-Scanner [48625676988](https://github.com/live-egypt/ArenaStrike/actions/runs/48625676988) completed as `startup_failure`; the Actions jobs endpoint returned zero jobs for each. Logs/root cause are unavailable from the exposed API. Do not infer a YAML, permission, or repository-code cause.
- PR #4 review state: 11/11 DevSkim inline threads remain unresolved and current at this head. Only an automated COMMENTED review is recorded; no specialist approval is present.
- Server ingress remains a P1 release blocker. Current `Program.cs` enables X-Forwarded-For / X-Forwarded-Proto without deployment-specific explicit trusted proxy entries and maps `/ws` without a browser Origin allowlist. Actual proxy CIDRs, browser origins, and native-client no-Origin policy remain deployment inputs; do not fabricate them.
- `ConnectionManager.cs` currently decodes complete text messages with `Encoding.UTF8.GetString` (replacement fallback) and silently ignores non-text frames. This behavior needs a dedicated malformed-UTF-8 / binary-frame protocol decision and real WebSocket regression tests before changing it; no code change is included in this snapshot.
- The deleted `.github/workflows/contrast-scan.yml` is absent from the branch (fetch returned 404); PR changed-file metadata still records its deletion. Contrast is not an active scan and provides no coverage.
- **Next:** investigate why the three scanner workflows fail before creating jobs using GitHub check-suite/workflow metadata; then implement a bounded ingress/protocol test slice only with explicit deployment policy and a reviewed test plan. Keep PR #4 draft and all release gates closed.


## Exact-head recheck — 2026-12-10 — `53ed9ce649f30a26301c4bc85f77c90121d12154`

This addendum supersedes the earlier snapshot in this file where it reports head `c3104b1...`. It does not rewrite that historical evidence.

- PR #4 is still OPEN / DRAFT, base `main`, not merged. PR #3 is still OPEN and separate. The current PR #4 head is `53ed9ce649f30a26301c4bc85f77c90121d12154`.
- **PASS** .NET CI [48637344076](https://github.com/live-egypt/ArenaStrike/actions/runs/48637344076): the job completed successfully. The recorded workflow covers Release build, NUnit, repository invariants, and Kestrel/WebSocket smoke.
- **PASS** Anchore SBOM [48637343858](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343858): container/SBOM job completed successfully; this is inventory evidence, not a zero-vulnerability guarantee.
- **PASS (scan execution only; findings remain)** DevSkim [48637343638](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343638): check output reports 11 new alerts. The PR review API still exposes 11 unresolved, current inline DevSkim threads. Do not treat a successful scanner process as a clean security result.
- **PASS (scan execution)** Bandit [48637343939](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343939), Bearer [48637343843](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343843), MobSF [48637343919](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343919), Codacy [48637343758](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343758), OSSAR [48637343681](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343681), PSScriptAnalyzer [48637343719](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343719), and Anchore [48637343858](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343858). Individual successful scans do not replace unresolved findings or specialist review.
- **BLOCKED** Unity Mobile [48637343950](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343950): Core DLL build passed, but the Unity Personal secret-preflight step failed. Unity EditMode/PlayMode was skipped; Android and iOS jobs were skipped. Required Actions secret names are `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD`; no values were read or exposed.
- **BLOCKED / ROOT CAUSE UNKNOWN** Security [48637349918](https://github.com/live-egypt/ArenaStrike/actions/runs/48637349918), OSV-Scanner [48637352397](https://github.com/live-egypt/ArenaStrike/actions/runs/48637352397), and Hadolint [48637347287](https://github.com/live-egypt/ArenaStrike/actions/runs/48637347287) all ended as `startup_failure`. Their jobs endpoints returned zero job records, and the run metadata exposes no actionable startup error. Do not infer a YAML, permission, runner, or source-code cause; escalate through repository Actions diagnostics/support if the failures persist.
- **IN PROGRESS at snapshot** Microsoft Defender for DevOps run [48637343706](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343706); no final result is claimed.
- **Review state:** 11/11 DevSkim threads remain unresolved and current at this head. The only submitted review remains automated `COMMENTED`; no qualified specialist approval is recorded.
- **Protocol/source finding unchanged:** `ConnectionManager.cs` still decodes text with replacement-fallback `Encoding.UTF8.GetString` and silently ignores non-text frames. There is no dedicated server WebSocket integration test project under `tests`; existing .NET tests are in `tests/ArenaStrike.Tests`. Do not change protocol behavior until a regression test harness and close/error policy are specified.
- **Ingress remains blocked:** no real trusted proxy CIDRs, browser Origin allowlist, or native-client no-Origin policy are configured. Do not invent these deployment values.

### Verification classification for this recheck
- Branch/PR/review snapshot: PASS.
- .NET build, tests, invariants, and Kestrel/WebSocket smoke: PASS (run 48637344076).
- SBOM generation: PASS (run 48637343858), with the limitation above.
- Unity EditMode/PlayMode and Android/iOS: BLOCKED by missing Unity activation secrets.
- Security / OSV / Hadolint startup: BLOCKED, root cause unknown, zero jobs.
- DevSkim: scan executed; 11 findings unresolved.
- WebSocket adversarial matrix, ingress adversarial tests, deterministic cross-runtime replay, mobile device tests, load/soak: NOT RUN / NOT EVIDENCED.
- Specialist review: NOT RUN.
- Merge, release, deployment: NOT AUTHORIZED.

### Scope of this recheck
No runtime code, workflow, dependency, secret, infrastructure, PR review state, merge, publication, or deployment was changed. This is evidence/documentation only.


## Content production track — foundation and gated execution — 2026-12-10

This is a content-production workstream. It does not bypass the current repository import, CI, Unity-license, security, or review gates. It may prepare briefs/catalog metadata while Phase 0 remains open; actual Unity production imports remain gated by a verified editor/test environment.

- **Foundation:** see `docs/ASSET_PRODUCTION_PIPELINE.md`, `docs/ASSET_AGENT_ROLES.md`, and `UnityClient/Assets/AssetCatalog/arenastrike.asset-catalog.json`.
- **Concept seed batch:** 35 original concept briefs across 10 categories. The matrix describes 2,654,208 theoretical combinations before compatibility filtering; it does not claim all variants are valid or modeled.
- **Validation:** `python3 tools/validate-asset-catalog.py` is included in `arenastrike-ci.yml`. It checks IDs, categories, concept-only state, design axes, empty runtime effects and variation cardinality.
- **No gameplay authority change:** power/mobility/defense/resolve/awareness/utility are design-direction axes only. Any real gameplay effects require game-design approval, deterministic Core/server implementation and balance tests.
- **Production order:** character blockout and rig contract → outfit/footwear modularity → environment kit → props/equipment → animation → VFX → original audio → Unity import/performance QA.
- **Acceptance gate:** provenance/license, editable source, reproducible export, Unity import, camera-scale readability, mobile budgets, QA evidence and specialist review must all pass for each batch.
- **Current state:** concept metadata and validator are being introduced; finished 3D/audio files, Unity Editor validation, device tests and specialist approval are not yet evidenced.



## Agent orchestration and evidence queue — 2026-12-11

- The operational work queue is maintained in `docs/AGENT_WORK_QUEUE.md`; the provider/tool capability inventory remains in `docs/PLUGIN_CAPABILITY_MATRIX.md`.
- Queue status is evidence-driven: assigning a role or starting a provider job does not count as acceptance. Each task records owner role, scoped paths, dependencies, outputs, cost approval, independent review and evidence.
- Current P0 blockers: full open-PR disposition, administrator verification of branch protection, and startup-failure diagnostics for Security / OSV-Scanner / Hadolint. Exact-head CI and successful scanner execution are separate gates.
- Current content-production blockers: verified arena contract, approved art direction and asset list, numeric generation cost ceiling, Unity license configuration, and independent rights/technical-art/mobile QA.
- No paid generation, purchase, fabrication, merge, deployment or release was performed or authorized in this phase.
- Next bounded work package: diagnose the exact-head workflow startup failures using GitHub's run UI/support diagnostics while preserving all checks; in parallel, continue the read-only PR/branch disposition audit.


## Repository and arena revalidation — 2026-12-11

- Latest repository search returned 15 open PRs (#3, #5–#15, #17–#19); branch cleanup is not safe until every active PR is dispositioned.
- The current Core source on the PR base snapshot confirms a 30 Hz, 40 m × 30 m arena and four AABB cover blocks. `WorldRulesTests` validates their count and bounds.
- The current `Simulation.TryAddPlayer` / respawn path still falls back to the last attempted spawn candidate if all eight attempts are blocked or crowded; player ID/count are advanced before admission is proven. Treat spawn/respawn placement as an open correctness defect, not as a fully verified world contract. PR #14 is under review for this scope.
- PR #13's live WebSocket CI is green on its current head, but seven of nine review threads remain unresolved. Its paused-reader test correctly documents responsiveness only, not outbound queue saturation.
- PR #17's exact-head .NET CI is green and its ingress implementation includes exact browser Origin matching and indexed trusted-proxy configuration parsing. Four of six review threads remain unresolved; production proxy CIDRs and browser origins are still unknown and must not be guessed.
- PR #14's .NET CI is green, but its Unity Mobile Build failed. This does not validate Unity/IL2CPP or mobile devices.
- Security, OSV-Scanner and Hadolint startup failures recur across several independent PR heads with no jobs/logs exposed. Root cause remains unknown; no checks have been disabled or weakened.
- Next engineering gate: review PR #14 spawn/respawn transactional semantics and invariants before any room blockout or asset production work that assumes safe spawn zones.


## Spawn failure-path test and exact-head validation — 2026-12-11

- PR #14 added two failure-path regressions for the existing transactional allocator: failed initial admission must not consume an ID or increment PlayerCount; failed timed respawn must remain dead without emitting a Respawn event or partially mutating player state.
- Test commit: `68fe812b5c9a397701d87b750345538c656fefd0`; phase-log commit/current PR #14 head at the last check: `df9732cac8a104d37e67297b99b14633ad2e2d19`.
- Exact-head .NET CI run `48808299257` was still queued at last observation; tests are NOT YET VERIFIED on the new head.
- Unity Mobile Build run `48808299515` failed at preflight because all three Unity activation secret names were absent. Core DLL build passed; Unity EditMode/PlayMode and Android/iOS were skipped.
- Security / OSV-Scanner / Hadolint runs `48808301921`, `48808306567`, `48808304431` ended in startup_failure with no jobs. Do not treat them as passes or infer a root cause.
- Spawn placement remains IN PROGRESS until exact-head .NET CI passes and an independent deterministic-simulation reviewer assesses the tests and transactional semantics.


## Execution checkpoint — 2026-12-11 18:03 UTC

### Verified PR #14 gate
- Exact head: `bf75cf63d5893bc8003815e3a191c2b17412f9a0`.
- .NET CI run `48808691714`: **PASS** — Release build 0 warnings/0 errors; 77 tests passed; repository invariants, asset catalog validation and real Kestrel/WebSocket smoke passed.
- Unity run `48808691573`: **BLOCKED** after Core DLL build PASS; activation preflight found all three required Unity Personal secret names absent. EditMode/PlayMode did not run; Android/iOS jobs skipped.
- Security `48808698873`, OSV `48808694064`, Hadolint `48808696228`: **BLOCKED** — startup_failure with zero job records; cause unknown.
- Other scanner execution runs on this SHA completed successfully, but findings/artifacts still require review; execution success alone is not a clean security disposition.

### Agent orchestration workflow
Use the role matrix and hand-off contract in `docs/AGENT_WORK_QUEUE.md`. No role assignment implies that an external agent or specialist accepted work. The mandatory sequence is repository snapshot → architecture/security gate → bounded implementation → tests → independent review → evidence documentation → human disposition. Parallel work is limited to independent read-only tasks or non-overlapping documentation changes. Producers cannot self-approve, and no workflow may merge, deploy, change secrets, or weaken CI.

### Gate status
- Deterministic spawn correctness: **IN PROGRESS** — exact-head .NET coverage now includes 77 tests, but independent simulation review and cross-runtime replay remain open.
- Unity/IL2CPP/mobile: **BLOCKED** — no activation secrets, Editor tests, mobile builds or physical-device evidence.
- Security scanner startup: **BLOCKED** — three workflows create no jobs; diagnostics/root cause still unknown.
- Network/ingress: **IN PROGRESS** — PR #17 has unresolved review threads; production Origin/proxy values remain deployment-specific and unset.
- Governance/release: **BLOCKED** — branch protection and qualified human approvals are not verified; no release authorization.

The green .NET workflow is necessary but not sufficient for merge or release. Preserve all unresolved review threads and keep affected PRs in draft until their own acceptance evidence is complete.


## Agent/plugin routing governance — 2026-12-11

- Canonical capability and tool-routing reference: `docs/PLUGIN_CAPABILITY_MATRIX.md`.
- Operational queue and accountable work packages: `docs/AGENT_WORK_QUEUE.md`.
- Evidence for the current tool-inventory/routing documentation batch: `docs/PHASE_LOG_2026-12-11_PLUGIN_ROUTING_AUDIT.md`.
- A listed or connected tool is not an assigned worker until a bounded task is dispatched and its provider/session/job ID is recorded. A successful tool call is not acceptance.
- Route each task to one lead producer and a separate independent reviewer. Parallelize only independent tasks with disjoint outputs.
- No additional plugin was installed in this phase: the exposed Plugin Management surface does not provide marketplace search/install/connect. Re-inventory exact tool schemas after the owner connects any additional app.
- Maintain USD 0 cost ceiling until explicit owner approval. No paid generation, hosted jobs, purchases, fabrication, publishing, merge, deployment, infrastructure or secret changes are authorized.
- Do not add ChatGPT/plugin SDKs or services to the shipped game. Existing ADRs and server-authoritative architecture remain controlling.


## Live exact-head checkpoint — 2026-12-11 20:42 UTC

- PR #14 current head `97352efc448724794bdfd9c8e316b05c9795bb26`: CI run `48829665627` PASS, Release build 0 warnings/0 errors, 78/78 tests, verifier/catalog and real Kestrel/WebSocket smoke PASS. Unity run `48829665535`: Core DLL build PASS, activation preflight BLOCKED (`UNITY_LICENSE=false`, `UNITY_EMAIL=false`, `UNITY_PASSWORD=true`); Editor tests skipped, Android/iOS skipped.
- PR #15 current head before this docs refresh `78f4e251c4189a162866c5533c001e9cc69cdc6c`: CI run `48832982954` PASS, 44/44 tests, verifier/catalog/live smoke PASS.
- PR #17 current head `e98a7e8155a7ebfd6fded1f7810c8b6518a3facb`: CI run `48833443069` PASS, 80/80 tests, verifier/catalog/live smoke PASS; Origin denial/allowance and WebSocket lifecycle probes passed.
- PR #17 has six review threads: two resolved/outdated, four unresolved/current. The four current DevSkim alerts point to deliberate negative URL test literals in `IngressPolicyTests.cs`; retain the tests, do not hide literals or suppress the scanner. Await explicit reviewer disposition.
- Security/OSV/Hadolint remain BLOCKED at workflow startup across PR heads. Runs create zero jobs and expose no job logs/artifacts; root cause is UNKNOWN.
- Agent roles and hand-off contract remain defined in `docs/AGENT_WORK_QUEUE.md`; roles are not proof of assigned external agents or specialist sign-off.

### Remaining gates
1. Independent deterministic-simulation review and .NET/Unity IL2CPP replay: NOT RUN.
2. Unity EditMode/PlayMode and Android/iOS/device tests: BLOCKED / NOT RUN.
3. Scanner startup root-cause investigation: BLOCKED.
4. PR #17 review disposition and production proxy/Origin configuration: IN PROGRESS / NOT CONFIGURED.
5. Full PR inventory, branch-protection audit and human approvals: NOT COMPLETE.
6. Release/deployment: BLOCKED; no authorization.


## Live workstream control — 2026-12-13

The operational task ledger is `docs/AGENT_WORK_QUEUE.md`; the latest repository/PR/CI evidence is recorded in `docs/PHASE_LOG_2026-12-13_WORKSTREAM_REORGANIZATION.md`.

- Do not treat the number of open PRs as parallel implementation capacity. The current portfolio has overlapping workflow changes (#22/#24/#25), overlapping Unity workflow changes (#21/#25), and independent gameplay/networking/asset/licensing changes.
- Permit only one write-enabled implementation work package at a time. Independent reviewers may inspect fixed SHAs read-only.
- Before selecting a workflow patch, compare the complete diffs and base/head commits of #22, #24 and #25. Choose one consolidation path; do not merge competing versions of the same workflow.
- Before selecting Unity workflow changes, compare #21 and #25 and validate the exact current head. The predecessor Editor test success is not Android/iOS build evidence.
- PR #15 is a documentation tracking branch that is 35 commits ahead and 24 commits behind current main at the time of this snapshot. Reconcile its base and full diff before merge; its green CI run does not resolve divergence.
- Scanner outcomes must be interpreted separately: zizmor failure is a security-gate failure; OSV setup failure is an execution/coverage blocker, not a vulnerability finding and not a clean scan; startup_failure with zero jobs remains BLOCKED.
- Every work package must use exact SHA evidence, strict path scope, named accountable and independent-review roles, explicit cost ceiling (currently USD 0), and a dated phase log.
- No agent may merge, close PRs, delete branches, publish, deploy, change infrastructure, alter secrets, or waive a release gate.

### Updated execution order

1. P0 — Consolidate workflow remediation (#22/#24/#25) after full diff review; exact-head CI + zizmor + OSV evidence required.
2. P0 — Resolve #17 ingress/security review and exact-head zizmor findings; obtain qualified network/security review.
3. P0 — Reconcile #21/#25 Unity workflow overlap; prove Editor tests on exact head, then Android IL2CPP and iOS export separately.
4. P0 — Revalidate #13/#14/#20 exact-head test and security results after any branch/base changes.
5. P1 — Review #28 AssetCoroner scope and asset provenance; no bulk asset generation before independent acceptance.
6. P1 — Obtain legal review for proposed ADR-016 in #27; no license/visibility change without explicit owner approval.
7. P2 — Triage legacy DXF and dependency PRs after P0 gates are stable.



## Live verification update — 2026-12-13

### Confirmed CI/security state
- PR #15 head `bcd9a49595914f511f6e3eb4bb5232bffef17fb8`: CI + Policy Gate PASS (run 49059674743); Security FAIL (zizmor, run 49059674758); OSV-Scanner FAIL before scanning (run 49059674980); Hadolint PASS (run 49059674705).
- OSV failure root cause is confirmed: the base reusable workflow invokes deprecated upload-artifact v3. PR #22's pinned OSV v2.7.1 path starts and uploads SARIF (run 48950137293), but scanner logs show no package sources and missing result files; dependency coverage remains BLOCKED / INCOMPLETE. Its unrelated workflow deletions and Security failure also prevent adopting the PR wholesale.
- Zizmor identifies real workflow hygiene/security defects: dangerous `workflow_run` trigger, unpinned actions, excessive permissions, and persistent checkout credentials. Remediate individually; no broad suppression or unsafe autofix.
- PR #25 is broad (27 files), mergeable=false, and has no exact-head Actions evidence. It is not a safe consolidation candidate without conflict reconciliation.

### Updated priority order
1. **P0 — CI supply-chain remediation:** one bounded PR; adopt the verified OSV reusable workflow fix only after reviewing its exact diff, then address zizmor findings while retaining all gates.
2. **P0 — Ingress/security:** PR #17 still has six unresolved DevSkim review threads and no specialist approval.
3. **P0 — Simulation correctness:** PR #14 needs independent simulation review; current exact-head Unity Mobile Build and security scans are not green.
4. **P0 — Unity/mobile:** PR #21 has no exact-head run; prove Editor tests first, then Android IL2CPP and iOS export. Physical-device/performance evidence remains separate.
5. **P1 — Asset pipeline:** QtMesh has no scan data; no asset generation is authorized under the USD 0 ceiling.
6. **P1 — Governance:** resolve the 21-PR portfolio and branch-protection/review requirements; do not merge or delete active work without explicit owner disposition.

A green .NET workflow is necessary, not sufficient. No release, deployment, secret mutation, branch deletion, PR merge or security waiver is authorized.


## OSV coverage correction — 2026-12-13

A deeper read of the successful PR #22 OSV job log changes the interpretation of run 48950137293:

- The v2.7.1 reusable workflow did start a runner, pull the scanner image and execute its scan steps.
- The scanner reported zero packages in the server/Core/test project files, skipped centrally managed PackageVersion entries because they had no inline Version attribute, and ended with `No package sources found` / exit code 128.
- The reporter then reported missing old/new result files; it printed `No issues found`, but the expected scan result JSON files were absent. The job wrapper nevertheless concluded success and uploaded a minimal SARIF artifact.
- The repository uses Central Package Management in `Directory.Packages.props`; the test project declares unversioned `PackageReference` entries and no committed NuGet lockfile was found in the scanner log.
- Therefore PR #22 proves the reusable workflow can start and upload SARIF, **not** that dependency analysis completed. Reclassify its OSV outcome as **BLOCKED / INCOMPLETE COVERAGE**, not a vulnerability-clean PASS.
- PR #9's v2.7.1-only update still had `startup_failure` with zero job records. That run remains a separate pre-job failure; no root cause is established for it.
- Do not mark OSV green until a lockfile-aware scan demonstrably enumerates the actual NuGet dependency graph and produces old/new result files. A safe follow-up should generate/commit NuGet lockfiles from the real .NET restore (without inventing versions), keep base-branch absence handling explicit, and make missing scan results fail closed. The four manual package-version queries in this phase are limited evidence, not a substitute for full dependency scanning.

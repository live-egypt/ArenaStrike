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
- Treat Unity Library caches as untrusted runtime artifacts: workflows currently use restore-only cache access (`actions/cache/restore`) and never save PR-generated Library data. Reintroduce cache saving only through a separately audited trusted-push-only path with a proven zizmor-clean guard.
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



## CI remediation — exact-head evidence — 2026-12-12

PR #25 exact-head run `48951466845` confirmed the .NET Release build, tests, repository invariants, asset catalog validation, and real Kestrel/WebSocket smoke all passed. Its Policy Gate failed because `.github/workflows/ossar.yml` had a mis-indented `with:` mapping. PR #25 run `48951466837` confirmed Gitleaks passed but zizmor failed on three cache-poisoning findings in the Unity Library cache (shared restore prefix) and one workflow-level `security-events: write` permission in OSV-Scanner. These are corrected on the PR branch: OSSAR checkout YAML indentation fixed; Unity cache keys include `github.ref` and no cross-ref restore prefix is used; OSV write permission is scoped to each reusable-workflow job, with explicit runner selection.

Unity evidence: run `48951466833` successfully built `ArenaStrike.Core.dll` (0 warnings, 0 errors), then stopped at the explicit secret preflight because `UNITY_LICENSE` and `UNITY_EMAIL` were absent; `UNITY_PASSWORD` was present. Unity tests and Android/iOS builds were therefore skipped. This remains BLOCKED; no secrets were read, created, or changed.

OSV-Scanner run `48951467206` on PR #25 still returned `startup_failure` with no job records. PR #22's earlier exact-head run `48950137293` succeeded after the same upstream v2.7.1 migration with explicit `runs-on` and per-job permissions. PR #25 now adopts that working caller contract. Exact-head rerun is required before marking OSV PASS.


- Appknox manual dispatch was corrected to require and validate a successful Unity Mobile Build run from this repository's `main` branch before downloading its APK. This prevents the workflow from referencing an absent `workflow_run` event payload and rejects arbitrary PR-originated artifacts. Exact-head validation remains pending.


## Merge-result workflow pin correction — 2026-12-12

- Pin the Unity license workflow's .NET SDK setup action to the same immutable v4.3.1 SHA used by the Unity Editor workflow.
- Keep the Core assembly build before Unity import.
- Validate the merge-result workflow tree with zizmor; a branch-only source inspection is insufficient when the base branch contributes workflow changes.


## Security branch validation trigger — 2026-12-12

- Include the active CI remediation branch in the Security workflow push filter so changes to workflow hardening receive an exact-branch zizmor and Gitleaks run.
- Keep the pull-request and scheduled security triggers.
- No scanner suppression or permission expansion was made.


## Security workflow remediation evidence — 2026-12-12

- Exact branch Security run 48968165414: Gitleaks PASS and zizmor PASS after pinning setup-dotnet in the merge-result Unity license workflow.
- Follow-up Security run 48968168358: PASS for both jobs.
- CodeQL run 48968088140: PASS for C#, Python and GitHub Actions.
- Zizmor still reports 79 suppressed findings; audit their rationale before treating the entire workflow set as fully clean.
- OSV dependency coverage remains PARTIAL because centrally managed NUnit references were not resolved by the prior scan; add/validate lockfile-based coverage before claiming a clean dependency audit.

## Scanner removal — Task 3 CI cleanup — 2026-12-14

PR #25 was updated in place (Option 1) to complete the scanner cleanup after merging latest `main` (2026-12-14 Unity-CI changes):

- Merge conflict in `unity-license.yml` resolved by keeping `main`'s buildalon-based Unity Cloud License Activation flow, with all three `buildalon/*` actions newly pinned to full commit SHAs (`unity-setup@97f4caae8042388e32a2d8978d52d02d7eecd87a` # v3.0.8, `activate-unity-license@3c5417a3e9d1bf1b1369e6b7c9288bb0f39fce5e` # v3.0.5, `unity-action@d78a5421be94dc48e672d3b5b753aa70a5d2a351` # v4.0.4), `actions/setup-dotnet` kept at `67a3573c9a986a3f9c594539f4ab511d57bb3ce9` # v4.3.1, and checkout `persist-credentials: false`. No unpinned `uses:` remains in `.github/workflows/`.
- Deleted broken / non-C#-Unity scanner workflows: `securitycodescan.yml` (recurring `startup_failure`), `bandit.yml` (Python scanner), `mobsf.yml` (`mobsfscan`; duplicate mobile/Python coverage). `crda.yml`, `debricked.yml`, and `frogbot-scan-and-fix.yml` were already removed on this branch. Duplicate Bandit/Hadolint/Bearer check-run pairs reduce to the Codacy-hosted equivalents once the in-repo Python scanners are gone.
- Retained C#/Unity-relevant scanners: Bearer, Hadolint, Codacy, DevSkim, OSSAR, Microsoft Defender, Scorecard, OSV-Scanner (reusables at `32d3cd482bdadfb38b186c0ad1b031902d55d932` # v2.7.1, fixing the deprecated `upload-artifact@v3` failure of `scan-pr`), EthicalCheck, APISec, Crunch42, PSScriptAnalyzer.
- Local verification on the merged branch: `python3 tools/verify-repo.py` PASSED (all invariants); PyYAML parse of all 20 remaining workflow files OK. CI rerun pending on the updated head.

### Addendum — checkov remediation — 2026-12-14

The checkov code-scanning check flagged `appknox.yml:6` (`workflow_dispatch` inputs MUST be empty — build output must not be affected by user parameters). The `unity_run_id` dispatch input was removed: `workflow_dispatch` now takes no inputs and the validation step discovers the latest successful Unity Mobile Build run on `main` via the Actions API, enforcing the same fail-closed invariants (same repository, `main` branch, Unity workflow path, success conclusion, 40-hex head SHA) before any artifact is downloaded. This removes the user-controlled build parameter entirely instead of suppressing the finding.


## Workflow supply-chain remediation candidate — 2026-12-15

A dedicated review branch `security/workflow-supply-chain-hardening-20261215` contains a bounded remediation candidate for the exact-head failures seen in PR #32:

- `.github/workflows/securitycodescan.yml`: pin checkout, Microsoft setup-msbuild and CodeQL SARIF upload actions to verified immutable commits; disable checkout credential persistence; declare least-privilege job permissions; use the explicit `windows-2025` runner.
- `.github/workflows/unity-license.yml`: pin checkout, setup-dotnet and all Buildalon actions to commits resolved from their upstream version tags; set `persist-credentials: false`; use `ubuntu-24.04`; align account input with canonical `UNITY_EMAIL` and `UNITY_PASSWORD` secret names.
- `.github/workflows/osv-scanner.yml`: move the reusable workflow from v1.7.1 to the verified v2.7.1 commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`, use per-job least-privilege permissions and explicit `ubuntu-24.04`, and remove the obsolete `--skip-git` argument.

The immutable references were checked against the upstream Git reference/tag API before use. This is a candidate only: YAML/policy validation and exact-head CI are pending. It does not resolve every zizmor finding across all workflows, and it does not prove OSV scans are clean. Unity editor/mobile jobs remain dependent on valid owner-configured secrets and actual execution.


### Exact-head result — PR #50 candidate — 2026-12-15

- OSV-Scanner **PASS** on tested head `b0dee468f384dc...` (run `49625463173`); the old reusable-workflow artifact-v3 startup failure is resolved on that head.
- .NET CI / Policy Gate **PASS** (run `49625462530`). Codacy, Hadolint, Bandit, DevSkim, PSScriptAnalyzer, OSSAR, Bearer, Syft, MobSF and Gitleaks also **PASS** on that head.
- zizmor **FAIL** (run `49625462169`): 138 findings, including 24 high and 25 medium. Remaining findings span other workflows and include cache-poisoning, insecure workflow_run trigger, excessive permissions, unpinned actions and persisted checkout credentials.
- Microsoft Defender run `49625462345` was still in progress at the evidence snapshot.
- These results apply only to the tested head `b0dee468f384dac7519a2615781df1a0c7e8d8ad`; the documentation follow-up commit needs its own exact-head checks. PR #50 remains draft and not merge-ready.


- **Follow-up:** PR #50 candidate also changes the three Unity mobile workflow cache operations to pinned `actions/cache/restore` only (no runtime cache saves), removes restore-prefix fallback, and disables persisted checkout credentials. This addresses the three reproduced Unity cache-poisoning findings, pending exact-head verification. Other repository-wide zizmor findings remain open.


### Workflow supply-chain follow-up — 2026-12-16

- **Completed in PR #50 branch:** Defender for DevOps job now has explicit least-privilege permissions, checkout credential persistence disabled, and a fixed `windows-2025` runner (commit `0ec5d87688aacf23ae012a34a6c05fb3e85224de`).
- **Verified on prior PR head `7f99ec97ffbf0489d164f96598fc89aa818860a1`:** .NET CI and OSV-Scanner PASS; zizmor FAIL with 132 findings; Unity Mobile Build BLOCKED at secret validation (`UNITY_LICENSE` and `UNITY_EMAIL` absent by presence checks; no values read). These results do not validate the subsequent Defender follow-up commit.
- **Next gates:** run exact-head CI after the Defender change; pin remaining action references by verified upstream commit; remove checkout credential persistence where unnecessary; design a safe replacement for Appknox's `workflow_run` artifact handoff without weakening source/artifact provenance; inspect DevSkim alert evidence; rerun zizmor and OSV. Unity Editor tests and mobile exports remain blocked until owner configures the required repository secret names.
- No finding was suppressed, and no main merge, branch deletion, secret change, or deployment was performed.


## Checkpoint — 2026-12-22 — repository-wide workflow verification

- `tools/verify-repo.py` previously scoped workflow policy checks to `arenastrike-*.yml`, while the security documentation and zizmor scanner cover the complete workflow directory.
- Changed the verifier to inspect every top-level `.yml` and `.yaml` workflow for forbidden `pull_request_target`, floating `ubuntu-latest`, and unpinned/non-annotated action references.
- Candidate commit `12f7516cd094e87a916e717d30b02c2aadf63921` is on PR #54's branch. Fresh CI/security verification is required before acceptance.


## Checkpoint — 2026-12-22 — repository-wide workflow verification

- PR #54 head `3a5eab3f19a97a64af2e3fe7a86242bdb70ab842` CI run `51062467089` PASS: .NET build, NUnit 44/44, repository-wide verifier, 35-record asset catalog validation, and live WebSocket smoke tests including duplicate hello, pending-join disconnect cleanup and rate limiting.
- Repository-wide verifier surfaced actual floating runners in Codacy, DevSkim and Scorecard; all were pinned to `ubuntu-24.04`. YAML comment parsing and version-comment handling were corrected without weakening immutable SHA requirements.
- zizmor/Gitleaks and OSV passed on that head; OSSAR, Anchore, DevSkim, Hadolint and Bearer passed. Defender and Codacy were still in progress at checkpoint time.
- The previous Unity pipeline failed because `UNITY_LICENSE` was absent. PR #54 now contains the Buildalon Personal activation pipeline and the macOS 15 ARM64 iOS runner configuration copied from PR #56. Exact-head validation after that replacement has not appeared yet; do not treat it as passed.
- EthicalCheck was removed from active workflows because its upstream action source was not independently accessible/verified. No secrets were added or read; PR #54 remains unmerged.


## Unity CI and generated asset integration — 2026-12-22

- New integration branch `integration/phase1-2-unity-ci-convergence-20261222` starts from PR #54 head `608235297eb04524fba45f94de20efb37a3f7282`, preserving the repository-wide workflow/security fixes.
- Ported the Unity asset-store implementation, offline-trial startup test hook, EditMode/PlayMode assembly references, runtime smoke test, and pinned Unity Test Framework package from the validated PR #73 candidate.
- Source baseline PR #73 head `a02099a9f6842623071e80a3a0ab33fc27378248` passed CI `51061740585`, Security `51061740465`, OSV `51061741166`, and Unity `51061740466`. Unity artifact `17548616498` SHA-256 `94ed97d67ba122dd4b495275f0b4b02817ebb7648d39273361a60cfce0ee5ec7` recorded EditMode 17/17 and PlayMode 1/1 passing.
- PR #54's newer Unity run `51062867539` activated Unity Personal successfully but failed compilation because the base branch still lacked NUnit/TestRunner and `ArenaStrike.Core.dll` references in test assembly definitions. The integration branch ports the missing references and adds `com.unity.test-framework` 1.4.6 with ADR-017.
- Exact-head CI/Unity/Security on this new integration branch: NOT RUN yet. The PR #73 source results are evidence for the source baseline, not a substitute for a fresh run on this branch.
- Android APK and iOS Xcode exports: NOT RUN; physical devices, signing, performance, battery/thermal and independent specialist review remain open. Codacy on PR #54 also failed with a scanner runtime exception; it is not considered a clean security result.


## PR #75 exact-head checkpoint — 2026-12-22

- Head `2da13a11e52060dff37d31a69faea3232676b28a`: CI and Policy Gate PASS (NUnit 44/44, repository verification, real WebSocket smoke); Security PASS; OSV PASS; OSSAR, Anchore, Defender, DevSkim, Bearer, Hadolint and PSScriptAnalyzer PASS.
- Codacy FAIL: no configured pmd-legacy/ESLint rules followed by a SARIF `MalformedInputException`; no valid result. Scanner configuration/runtime remains unresolved and must not be suppressed.
- Unity EditMode/PlayMode is still IN PROGRESS at this checkpoint. Android/iOS exports NOT RUN.
- CODEOWNERS currently names only `@live-egypt`; independent human review is a governance blocker.


### 2026-12-23 — Unity mobile loopback URL hardening (PR #75 candidate)

- Replaced substring-based localhost detection with strict absolute WebSocket URI parsing, rejection of user-info/non-WebSocket schemes, and `Uri.IsLoopback`.
- Added EditMode regression coverage for localhost, IPv4/IPv6 loopback, hostname lookalikes, malformed values, credentials and non-loopback hosts.
- Scope: UnityClient only; Core, Server, protocol, authority and runtime dependencies unchanged.
- Exact-head validation and specialist review are pending; do not merge on source inspection alone.


### 2026-12-23 — PR #75 exact-head verification evidence (e39c639896292b859d1527a988b1cb7fc083ff4d)

- .NET/Policy Gate PASS: build succeeded, NUnit 44/44, repository verifier, 35-record asset catalog and real Kestrel/WebSocket smoke all passed (CI run 51363693408).
- Unity PASS: EditMode 22/22 including `ServerUrlPolicyTests` 5/5; PlayMode 1/1 (run 51363693986). Android APK and iOS Xcode jobs were skipped because their manual inputs were not selected; physical-device testing NOT RUN.
- Security Gitleaks/zizmor PASS (51363693169), OSV PASS (51363694113), Defender PASS (51363693110), DevSkim PASS (51363693519), Bearer PASS (51363693133), Hadolint PASS (51363693179), OSSAR PASS (51363693571), Syft PASS (51363693147), PSScriptAnalyzer PASS (51363693216), CodeQL Actions/C#/Python PASS (51363674816).
- Codacy remains FAIL (51363693302): pmd-legacy/pmd/metrics failures, ESLint configuration missing for the Server folder, then SARIF `MalformedInputException`; upload skipped. UTF-8 spot-check of 108 non-C# tracked text files did not identify an invalid file.
- PR #75 remains Draft. Four current DevSkim/Checkov threads remain unresolved; the old ClientBootstrap localhost thread is outdated but not manually closed. No independent human CODEOWNER review is recorded.
- No merge or branch cleanup authorized by this evidence checkpoint.


### 2026-12-23 — PR #75 exact-head CI and Codacy triage (head c240f6bf6209927f631c2122cf62a715d7d0bd72)

- Fresh .NET CI run 51390176216: PASS. Release build succeeded with 0 warnings/errors; NUnit 44/44; repository verifier PASS; real Kestrel/WebSocket smoke PASS (health/info, handshake, unjoined socket, pending-join disconnect cleanup, duplicate hello, snapshot, ping/pong, bad-name rejection and rate limiting). The server log also emitted one "Connection ... ended with an unexpected error" line after the smoke checks; inspect its shutdown/disconnect path before treating the log as clean.
- Policy Gate job in run 51390176216: PASS.
- Unity run 51390175584: EditMode 22/22 and PlayMode 1/1 PASS. Android APK and iOS Xcode export jobs were skipped because their manual dispatch inputs were not selected: NOT RUN. Physical-device validation remains NOT RUN.
- Security run 51390175518, OSV-Scanner 51390176200, Defender 51390175582, DevSkim 51390175803, Bearer 51390175575, Hadolint 51390175646, OSSAR 51390175670, Syft 51390175585 and PSScriptAnalyzer 51390175627: workflow/job conclusions PASS. This is not equivalent to a clean all-tool security assessment because Codacy below is incomplete/non-clean.
- Codacy workflow run 51390175612: workflow conclusion PASS, scan disposition NOT CLEAN / PARTIAL. The CLI reported 20 findings and 2 scanner errors: Checkov 6, Lizard 11, Prospector 2, ShellCheck 1; Semgrep reported one internal/parsing error and one file was partially analyzed; PMD7 reported one error. Seven files were skipped by .semgrepignore. The log also shows initial missing executable errors for Lizard/Checkov/PMD followed by attempted runtime installs; do not classify these as fixed until the scan is made reproducible. Findings must be inspected individually; no suppressions are authorized.
- Review threads on PR #75 remain open for Unity secret references, loopback literals in test fixtures, and Checkov's workflow_dispatch inputs. Secret references are not evidence of leaked secret values; verify logs and repository history, do not remove required secret injection merely to quiet the scanner. The workflow-dispatch controls serve to gate costly platform exports; redesign or a documented policy exception needs review, not a blanket ignore.
- PR #75 remains Draft, 47 changed files / 135 commits in aggregate. No independent human CODEOWNER review is recorded. Android/iOS, device, latency/load/soak, memory/GC, thermal/battery and specialist reviews remain outstanding. No merge, release, deployment, branch deletion or main modification was performed.


### 2026-12-23 — Follow-up on documentation head 66adb3f

- Exact-head CI run 51403982790: PASS; Release build 0 warnings/errors, NUnit 44/44, repository verifier and real WebSocket smoke passed; Policy Gate PASS.
- Exact-head Unity run 51403982582: EditMode 22/22 and PlayMode 1/1 PASS (0 failed / 0 skipped). Android APK and iOS export jobs SKIPPED / NOT RUN.
- Security, OSV, Defender, DevSkim, Bearer, Hadolint, OSSAR, Syft and PSScriptAnalyzer workflow conclusions PASS (runs 51403982685, 51403983347, 51403982866, 51403982619, 51403982526, 51403982701, 51403982464, 51403982687, 51403982553).
- Codacy run 51403982735 completed successfully at workflow level, but scan remains NOT CLEAN / PARTIAL: 20 findings and 2 errors (Checkov 6, Lizard 11, Prospector 2, ShellCheck 1; Semgrep partial analysis/error; PMD7 error; 7 ignored files). Findings and errors remain untriaged; no suppressions.
- Agent status: five CodeAgent managed agents listed as available, but no active session exists and the connector has no session-creation action. Wallet remains $0.50; no agent was started or charged. Basic Memory Cloud agent execution is unavailable because the free trial expired. Skills for code review, QA, Unity and security were used as guidance, not as claimed independent agent reviews.
- PR #75 remains Draft (head 66adb3f at this checkpoint), 48 changed files / 137 commits; no human CODEOWNER approval. Android/iOS/device/performance tests and independent specialist review remain open.


### 2026-12-23 — PR #75 exact-head checkpoint (`0fc1bf27315384ee6d6fbffbbcde51f5feb2b3a7`)

- **PASS:** .NET Release build (0 warnings/errors), NUnit 44/44, repository verifier, asset catalog, real Kestrel/WebSocket smoke, and Policy Gate — CI run [51406411036](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411036).
- **PASS:** Unity EditMode 22/22 and PlayMode 1/1, zero failed/skipped — run [51406411113](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411113).
- **NOT RUN:** Android ARM64 IL2CPP APK and iOS Xcode export jobs were skipped; physical-device testing remains outstanding.
- **PASS at workflow level:** Security, OSV, Bearer, OSSAR, Syft, PSScriptAnalyzer, Hadolint, DevSkim and Defender exact-head runs: 51406411056, 51406412789, 51406411038, 51406411234, 51406411110, 51406410985, 51406411015, 51406411085 and 51406411057.
- **NOT CLEAN / PARTIAL:** Codacy run 51406411121 reports 20 findings and 2 scanner errors: Checkov 6, Lizard 11, Prospector 2, ShellCheck 1; Semgrep partial analysis/error; PMD7 error; seven files ignored. ShellCheck 0.9.0 is below the scanner's stated 0.11.0 requirement. No suppression applied.
- **BLOCKED:** independent human specialist review and agent session execution; CodeAgent lists five managed agents but no session exists, and the connector cannot create one. Wallet USD 0.50 untouched.
- PR #75 remains Draft. No merge, main update, deployment, release, branch deletion or secret/infrastructure change. Cross-runtime replay, platform exports, devices and performance/soak gates remain open.


### 2026-12-23 — PR #75 exact-head validation (390e396752e4098bc10e7f18d5bae0c381019d66)

- PASS: CI 51414497162: .NET Release 0 warnings/errors, NUnit 44/44, repository verifier, real WebSocket smoke and Policy Gate. Smoke asserts pre-join isolation, disconnect-before-join cleanup, duplicate hello idempotency, snapshot/pong, name rejection and rate limit.
- PASS: Unity 51414497231: EditMode 22/22, PlayMode 1/1; 0 failed/skipped. Unity CLI license activation fell back to Licensing Client before tests ran successfully.
- NOT RUN: Android ARM64 IL2CPP APK and iOS Xcode export were skipped because dispatch inputs were not selected. Physical devices not tested.
- PASS at workflow level: Security 51414497165, OSV 51414497820, Bearer 51414497106, OSSAR 51414497118, Defender 51414497119, Syft 51414497243, PSScriptAnalyzer 51414497333, Hadolint 51414497253 and DevSkim 51414497112.
- NOT CLEAN / PARTIAL: Codacy 51414497193: 20 findings, 2 errors. Checkov 6, Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep 0 findings but one partial file and 7 ignored files; PMD7 1 analysis error. ShellCheck 0.9.0 is below scanner stated 0.11.0. Several tools installed dynamically after initial missing-tool/spawn errors.
- BLOCKED: CodeRabbit says Draft PR not reviewed; CODEOWNERS does not provide independent reviewer coverage. CodeAgent has five managed agents but zero sessions and no session-create action in connector. Wallet USD 0.50 untouched.
- Open review disposition: secret references are GitHub Secrets, not proof of leaked values; localhost references in ClientBootstrap and tests need contextual review; Checkov flags manual platform selectors and top-level permissions. Do not suppress alerts or weaken tests. Consider separating platform workflows to remove workflow inputs only after design review.
- Keep PR #75 Draft. Remaining release gates: Android/iOS export, physical devices, deterministic cross-runtime replay, adversarial WebSocket protocol tests, network impairment/load/soak, mobile performance/thermal/battery, Codacy finding/error disposition and reproducibility, independent human Unity/mobile and security review.


## Exact-head audit checkpoint — 2026-12-24 local / 2026-12-23 UTC

- Repository snapshot: `main` remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`; integration candidate PR #75 is on branch `integration/phase1-2-unity-ci-convergence-20261222`, head `a5603adff5e69609fb209175249638ecb2a2e6e9`. PR #75 remains open and Draft, with 48 changed files, 146 commits, +1,784/-693 aggregate diff. The repository has 46 open PRs. No merge or main update was performed.
- Exact-head CI run [51417726913](https://github.com/live-egypt/ArenaStrike/actions/runs/51417726913): **PASS**. Release build 0 warnings / 0 errors; NUnit 44/44; repository verifier, asset catalog validation, real Kestrel/WebSocket smoke and Policy Gate passed. Smoke covered health/info, handshake, pre-join snapshot isolation, disconnect-before-join cleanup, duplicate hello idempotency, snapshot/pong, invalid-name rejection and input rate limiting.
- Exact-head Unity run [51417726807](https://github.com/live-egypt/ArenaStrike/actions/runs/51417726807): **PASS** — EditMode 22/22 and PlayMode 1/1, zero failures and zero skipped tests. Android ARM64 IL2CPP APK and iOS Xcode export jobs were **SKIPPED / NOT RUN**. No physical-device evidence.
- Exact-head Security run [51417726936](https://github.com/live-egypt/ArenaStrike/actions/runs/51417726936): Gitleaks and zizmor **PASS**. OSV run 51417727650, OSSAR 51417726850, Defender 51417727023, DevSkim 51417726857, Bearer 51417727091, Hadolint 51417727041 and Syft 51417726885 completed successfully at workflow/job level. A successful scanner workflow is not equivalent to zero findings.
- Codacy job log for run 51417727098 (job 158877987794) explicitly reports **20 issues and 2 analysis errors**: Checkov 6 (five workflow_dispatch-input findings and one top-level permissions finding), Lizard 11 across 8 files, Prospector 2, ShellCheck 1. Semgrep reported 0 findings but one partially scanned file and 7 files skipped by `.semgrepignore`; PMD7 reported one error; ShellCheck 0.9.0 is marked outdated and needs 0.11.0. PMD7, Lizard and Checkov were installed dynamically during the scan. Treat Codacy as **NOT CLEAN / PARTIAL**, despite the green job conclusion. Do not suppress findings or ignore analysis errors.
- Current PR #75 review-thread inventory: 13 unresolved, non-outdated automated threads: 3 DevSkim alerts on GitHub secret references, 9 DevSkim localhost/loopback literals in URL-policy tests, and 1 Checkov workflow_dispatch-input alert. The older ClientBootstrap localhost alert is outdated and resolved by automation. Secret expressions are not proof of secret-value exposure; localhost literals are intentional test inputs but still require contextual disposition. Do not remove secrets or weaken regression tests to silence scanners.
- PR #75 removes seven workflows: Bandit, CRDA, Debricked, EthicalCheck, Frogbot, MobSF and SecurityCodeScan. Before accepting the integration, record which tools were obsolete/unverifiable/redundant and demonstrate that required security coverage is retained. In particular, do not assume general SAST or dependency scans are equivalent to mobile-specific analysis. Review the modified Unity workflow's manual build selectors and non-main branch filters against ADR-001 and the release-gating policy.
- No independent human CODEOWNER, Unity/mobile, security or QA approval is recorded. Automated GitHub Advanced Security comments are not human specialist review. Agent execution is not claimed.
- **BLOCKED / NOT RUN:** Android/iOS exports, physical devices, .NET-vs-Unity/IL2CPP deterministic replay hashes, WebSocket fragmentation/invalid UTF-8/oversize/binary/slow-reader/reconnect stress, latency/jitter/loss/load/soak, mobile CPU/GPU/frame-time/GC/memory/thermal/battery, Codacy finding disposition and independent human review.
- Actions in this checkpoint: repository state, PR metadata, changed-file inventory, exact-head CI/Unity/security jobs and Codacy job log were inspected. This checkpoint is documentation-only; no gameplay code, workflows, secrets, infrastructure, main branch or PR state was changed. The next work item is a dependency-aware PR backlog map and a targeted Codacy finding/error investigation, followed by isolated fixes on the integration branch.
- Acceptance remains: resolve every current review finding with evidence; reproduce and fix scanner errors without suppressions; account for removed scanner coverage; run Android/iOS exports and inspect artifacts; complete device/network/performance tests; obtain independent human specialist approval. Keep PR #75 Draft until all applicable gates pass.


## PR backlog dependency audit — 2026-12-24

- Current snapshot: `main` = `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`; 46 open PRs. The working integration candidate remains PR #75, Draft, based on main.
- **Integration chain:** PR #75 is a direct descendant of PR #54 head `608235297eb04524fba45f94de20efb37a3f7282` (compare: 30 commits ahead, 0 behind). PR #73 diverges from PR #75 (55 ahead / 49 behind at merge base `b8e5c6c91f7a6545fd1336a96b172a1738ac2097`), but 39 of its 41 changed paths are present in PR #75. Patches for the Unity mobile workflow, generated scene setup, EditMode assembly definition and package manifest were byte-for-byte identical. The two PR #73-only files are the 2026-12-17 Unity editor phase log and the generated-asset-store plan. PR #56 also diverges; PR #75 carries the same current Unity workflow, EditMode asmdef and package manifest, but has a stricter loopback URL policy and stronger generated-asset ownership/migration/conflict tests than PR #56. Treat #54/#73/#56 as potential superseded candidates only after exact review; do not close them before PR #75 is approved/merged.
- **Server stacks:** PR #52 is 16 commits ahead of PR #46 with 0 behind; PR #53 is 14 commits ahead of PR #47 with 0 behind. Preserve order: review/land #46 before #52, and #47 before #53. Both parent PRs target main.
- **Mobile stack:** PR #29 is closed and unmerged. PR #30 is 12 commits ahead of PR #29 and targets the PR #29 branch. PR #45 targets the PR #30 branch at an earlier base; comparison shows PR #45 is 12 commits ahead and 1 behind PR #30 (merge base `bb8918103efa135cbb90e3c1dfa97d513c532531`). This chain is not mergeable in child-first order. Recover the PR #29 source onto a fresh main-targeted branch, then port #30 and #45 in dependency order, or consolidate their reviewed changes into one main-targeted integration PR.
- **Old main snapshots:** PRs #13, #12, #15, #10 and #11 were based on `7cffd78`; PRs #27 and #28 on `4696443`; PR #24 on `1bdac65`. These commits are ancestors of current main (main is respectively 24, 1 and 3 commits ahead with no behind commits in the compare results). Update these branches to current main and rerun exact-head checks before considering merge; do not assume old green CI is valid for the new head.
- **Remaining direct-main work:** #17, #39, #44, #57, #69, #72, #55, #71, #58, #63, #48, #67, #62, #33, #36, #49, #61, #41, #35, #68, #43, #59, #64, #70, #60, #76, #77 and #78. These require individual source/diff/review/CI triage; do not batch-close or merge solely by title.
- **Latest exact-head evidence on PR #75 head `05b5ec672f533006589304dc86501bdd5a8c5f34`:** CI run 51449213689 PASS (Release build 0 warnings/errors, NUnit 44/44, verifier, asset catalog, real WebSocket smoke and Policy Gate); Unity run 51449213666 PASS (EditMode 22/22, PlayMode 1/1, zero failed/skipped); Android/iOS export jobs SKIPPED. Security run 51449215254 PASS; OSV 51449214291, OSSAR 51449213618, Defender 51449213686, DevSkim workflow 51449213658, Bearer 51449213953, Hadolint 51449213921, Syft 51449213694 and PSScriptAnalyzer 51449213696 PASS at workflow/job level.
- **Still not clean:** Codacy run 51449213706 completed green at workflow level but its log repeats 20 issues and 2 errors: Checkov 6, Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep partial analysis plus 7 ignored files; PMD7 error; ShellCheck 0.9.0 below 0.11.0. GitHub Advanced Security code-scanning checks report Checkov 1 error + 1 warning and DevSkim 3 errors + 8 notes. The separate DevSkim workflow is green; do not conflate its job result with the GHAS code-scanning alert check. Findings need exact annotation review; no suppressions.
- PR #75 remains Draft. No human CODEOWNER approval, Unity/mobile specialist review, security specialist review or QA approval is recorded. No merge, PR closure, branch deletion, main update, deployment, secret rotation or infrastructure change was performed by this audit.


## Security pipeline correction — restore required Bandit check — 2026-12-24

- The active `Protect main` ruleset (ID 29515733) explicitly requires the `bandit` status context. PR #75 had deleted `.github/workflows/bandit.yml`, and GitHub Advanced Security marked the Bandit configuration as missing/neutral. A neutral result is not a completed scan.
- Restored a dedicated Bandit workflow on the PR #75 integration branch only. It pins Bandit `1.9.4`, enables the SARIF extra, scans the repository's Python tooling under `tools/`, validates SARIF 2.1.0 and uploads results using a pinned CodeQL action. Permissions are read-only except the job-scoped `security-events: write` required for SARIF upload.
- Manual dispatch has no inputs, preserving the Checkov empty-input policy. The workflow is also triggered for pull requests and pushes to main and on its scheduled scan.
- This restoration does not resolve the other Checkov workflow_dispatch findings, the GHAS DevSkim findings, Codacy's 20 issues/2 errors, or the Defender workflow configuration mismatch. It does not change the active ruleset or bypass any required check.
- **Verified PASS:** Bandit run [51451007681](https://github.com/live-egypt/ArenaStrike/actions/runs/51451007681) on head `accce478ce4fe152956b43b4528324d182c2c137`: Bandit 1.9.4 scanned `tools/`, exited successfully, validated SARIF 2.1.0 and uploaded results. The lowercase required `bandit` workflow status is now a real successful scan. The separate uppercase GHAS Bandit comparison remains neutral because Defender and OSSAR workflow configurations differ from main.


## Bandit restoration verification — 2026-12-24

- Exact-head CI run 51451007685: PASS; Release build 0 warnings/errors, NUnit 44/44, repository invariants, asset catalog, real WebSocket smoke and Policy Gate.
- Exact-head Unity run 51451007789: PASS; EditMode 22/22 and PlayMode 1/1, failed=0/skipped=0. Android and iOS export jobs SKIPPED.
- Bandit run 51451007681: PASS; Bandit 1.9.4 scan on `tools/`, SARIF 2.1.0 validated and uploaded; no Bandit findings caused failure.
- Other workflow-level scans: Security, OSV, OSSAR, Defender, DevSkim, Bearer, Hadolint, Syft and PSScriptAnalyzer PASS.
- Remaining blockers: Codacy 20 issues / 2 analysis errors; GHAS Checkov 1 error + 1 warning; GHAS DevSkim 3 errors + 8 notes; code-scanning configuration parity warnings for Defender/OSSAR. Android/iOS exports and device evidence are still absent.
- The active main ruleset requires one approving review, CODEOWNER review, last-push approval and resolved threads. Current CODEOWNERS names only `@live-egypt`; independent review is not yet available.


## Unity transport platform-policy refinement — 2026-12-24

- The first WSS enforcement commit `3a00ef8` passed CI and Unity Editor tests: Release build 0 warnings/errors, NUnit 44/44, live Kestrel/WebSocket smoke and Policy Gate PASS; EditMode 24/24 and PlayMode 1/1, zero failed/skipped tests (Unity run 51454230439, artifact 17715285140, SHA-256 `7db2b55a41dd66bc517306307bdf2de2945c9993b04a13e193d7c973cc261efd`).
- A subsequent compatibility review found Android cleartext traffic is disabled in the checked-in manifest for all configurations. The initial policy therefore allowed desktop-style `ws://` in mobile Development Builds even though the Android platform would block it.
- Refined the policy: plain `ws://` is accepted only in the Unity Editor or non-mobile Development Builds. Android/iOS require `wss://` in every build configuration. Added regression tests for the mobile Development Build case; exact-head CI/Unity validation for this new change is pending.
- Codacy on the preceding code head 3a00ef8: workflow PASS, scan NOT CLEAN/PARTIAL — 20 issues, 2 analysis errors (Checkov 6, Lizard 11 in 8 files, Prospector 2, ShellCheck 1; Semgrep partial plus 7 ignored files; PMD7 one error; ShellCheck 0.9.0 below required 0.11.0). Scanner tools were dynamically installed during the run. Do not treat green workflow status as a clean scan.
- GHAS checks still report Checkov and DevSkim annotations. The standalone DevSkim workflow is green; its separate code-scanning check fails with 3 errors and 10 notes. These test-literal and GitHub-secret-reference findings require contextual human disposition, not suppression or weakened tests.
- Android APK, iOS Xcode export, physical-device validation, mobile performance/thermal/battery, cross-runtime replay and independent security/Unity review remain NOT RUN/BLOCKED. PR #75 remains Draft; no merge or main update.


## Unity client transport security — exact-head closeout — 2026-12-24

- Exact source head: `4d2575d31eabdedc3a127014710d1df6bc6dc869` on PR #75 integration branch; main remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- The Unity URL policy rejects invalid schemes, credentials and URI fragments; WSS is required for release and all mobile builds. Plain WS is restricted to the Editor or non-mobile Development Builds. `UnityWebSocketClient` independently revalidates before socket creation.
- CI [51455894474](https://github.com/live-egypt/ArenaStrike/actions/runs/51455894474): PASS — Release build 0 warnings/errors, NUnit 44/44, verifier, asset catalog, real Kestrel/WebSocket smoke and Policy Gate.
- Unity [51455894577](https://github.com/live-egypt/ArenaStrike/actions/runs/51455894577): PASS — EditMode 26/26 and PlayMode 1/1; failed=0, skipped=0. Artifact 17714591544, SHA-256 `77f336bfc81edc5771561d308a5c0f35868b686ab37d3af82d52b47413e36dff`.
- Security/OSV/Bandit/OSSAR/Defender/DevSkim workflow/Bearer/Hadolint/Syft/PSScriptAnalyzer workflow conclusions: PASS. Separate GHAS code-scanning results remain non-clean: DevSkim 3 errors/11 notes; Checkov 1 error/1 warning plus a configuration-parity neutral result; CodeQL PASS; Bandit GHAS comparison NEUTRAL because Defender/OSSAR workflow configuration differs from main.
- Codacy [51455894501](https://github.com/live-egypt/ArenaStrike/actions/runs/51455894501): workflow PASS but scan NOT CLEAN/PARTIAL — 20 issues, 2 analysis errors; Checkov 6, Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep 1 partial file + 7 skipped; PMD7 1 analysis error; ShellCheck 0.9.0 below required 0.11.0. Runtime installation of scanner tools means reproducibility remains to be fixed.
- Android APK, iOS Xcode export, device tests, cross-runtime replay, network stress/load/soak and mobile performance/thermal/battery remain NOT RUN. No independent human review. PR #75 stays Draft and is not merge-ready.


## 2026-12-26 — Ingress workstream ported onto Unity/CI integration branch

- Created stacked integration branch `integration/ingress-on-unity-ci-20261226` from PR #75 head `3c275a48bc40109e700088a2e05034d487a78d14`; no existing PR or main branch was rewritten.
- Ported PR #17 server/Core ingress implementation, tests and real-WebSocket smoke changes. Retained PR #75's CI and Unity workflow files; did not copy PR #17's older OSV workflow over the v2.7.1 CI baseline.
- Added ADR-010 clarification for pure server-policy unit tests and updated the security threat model to distinguish per-connection token buckets from proxy-level per-IP/aggregate controls.
- **NOT RUN:** this new stacked branch has not yet received exact-head CI, Policy Gate, Security, OSV or Unity checks. No pass is inferred from either parent PR.
- Baseline only: PR #75 head `3c275a48...` had CI/Policy Gate PASS and Unity Editor PASS (EditMode 26/26, PlayMode 1/1); Android and iOS export jobs were skipped. PR #54's zizmor job reported no unsuppressed findings but 59 suppressed findings, which still require audit.
- Remaining integration gates: inspect all copied source/test diffs, validate exact branch CI and Unity, audit suppressed workflow findings, resolve review threads, obtain independent network/security and Unity review, and run Android/iOS exports and device/load tests.
- No merge, release, deployment, main update, secrets or infrastructure changes.

## 2026-12-26 — PR #80 ingress/Unity stack: exact evidence and remaining blockers

- Stacked PR #80 on PR #75 branch integration/phase1-2-unity-ci-convergence-20261222; PR #80 remains Draft. No main update or merge.
- Previous source head f4f7c52b6dfa3a41aff3777feb621e8e56ceaa07: CI 51899035146 PASS — Release build 0 warnings/errors, NUnit 87/87, Policy Gate, verifier, catalog and real Kestrel/WebSocket smoke. OSV 51899035559 PASS; Gitleaks PASS.
- Security 51899035299: normal zizmor persona reports no unsuppressed findings but 54 suppressed; strict auditor FAIL — 54 findings (11 informational, 26 low, 17 medium, 0 high). The 17 medium findings are secret references outside protected GitHub Environments. Three excessive-permission findings in Bearer, DevSkim and Scorecard were corrected without suppressions.
- Unity 51899035144 was still running at the last checkpoint; it must be rechecked on the latest code head. Android/iOS export jobs are not part of the PR workflow run and remain NOT RUN.
- Additional root-cause fixes on this branch: join-queue rejection now uses graceful drain-close; TryAssignPlayerId is serialized against drain-close; server-only rate/timeout settings are removed from Core and kept in Server. The current head after these changes and documentation updates requires fresh exact-head CI/Policy Gate/Security/OSV/Unity evidence.
- Known integration overlaps remain: PR #52 (GameHost.cs, test project, smoke probe) and PR #57 (Wire.cs, WireTests.cs). Neither dependency stack has been merged into this PR. Resolve source-level overlaps before merge.
- No independent network/security or Unity specialist approval. Slow-reader saturation, cross-runtime deterministic replay, network impairment, load/soak, Android/iOS export and physical-device tests remain NOT RUN.


## 2026-12-26 — Port deterministic PlayerInputSlots from PRs #46/#52 into PR #80

- Ported the bounded PlayerInputSlots mapper and its four NUnit tests, plus the three InputOrderingTests from the PR #46 dependency branch.
- GameHost no longer iterates a Dictionary for authoritative tick inputs. Active slots are assigned/released for humans and bots; collection is explicitly ascending PlayerId. The join lifecycle callback now includes bot eviction, Simulation.TryAddPlayer and slot assignment under the connection lifecycle lock.
- Extended the real WebSocket smoke with 20 connect/disconnect cycles, a PlayerId greater than MaxPlayers, and a movement assertion proving that the high ID reaches the authoritative simulation.
- The existing PR #80 CI/Unity evidence predates this port. Exact-head .NET, smoke, Policy Gate, Security, OSV and Unity validation for the new head is PENDING; no parent-PR test result is inherited.
- PRs #46/#52 remain open and unmerged. Their unique source changes are ported into PR #80; do not merge those PRs independently or close them until the integration is reviewed.
- PR #57 Wire/parser/prediction hardening remains a separate unresolved overlap and is not included in this port.
- No main update, merge, release, deployment, secret or infrastructure change.


## 2026-12-26 — PR #80 latest head 6ef7840f

- PR #80 remains Draft and is stacked on PR #75; no merge or main changes.
- Exact head 6ef7840f: Policy Gate PASS; OSV run 51900794469 PASS; Gitleaks PASS. Release build completed with 0 warnings/errors and NUnit 96/96 PASS, but CI run 51900794007 FAIL because tools/smoke-test.py called undefined ws_close_gracefully at line 296. This is a test harness defect, not a product build/test failure. Added the missing helper in commit 3fddf593; fresh exact-head CI is required.
- Security run 51900794033: strict zizmor auditor FAIL with 54 findings (11 informational, 26 low, 17 medium, 0 high); all 17 medium findings are secrets-outside-env. No suppressions or secret changes. Protected GitHub Environments and credential migration remain owner action.
- Unity run 51900794004 remains pending with no jobs reported; Unity Editor/Android/iOS status is NOT RUN until a completed job exists.
- Lifecycle changes: graceful full-join rejection, lifecycle-lock protection against assigning a PlayerId after drain-close, and server-only ingress limits moved from Core to Server. ADR-018 documents this boundary. Regression tests cover close ordering and player allocation.
- Latest smoke-helper fix SHA 3fddf593 must be validated by fresh CI. Slow-reader saturation, cross-runtime replay, packet impairment/load/soak, Android/iOS exports and physical-device tests remain NOT RUN.


## 2026-12-26 — Port PR #57 strict wire parsing and prediction replay hardening into PR #80

- Ported the bounded JSON grammar parser and strict snapshot validation from PR #57 into Core while retaining PR #17's public JSON string escaping API.
- Preserved netstandard2.0 compatibility. Numeric wire encoding now appends invariant ASCII digits directly to StringBuilder; no temporary string is allocated per numeric field. No external JSON dependency was added.
- Snapshot parsing validates a single complete JSON object, duplicate known properties, nested grammar/depth, array bounds and player/projectile/event fields; destination GameState changes only after complete validation.
- PredictionBuffer now uses a monotonic nextTick cursor and skips duplicate/out-of-order inputs before calling Simulation.Step.
- Added WireRobustnessTests (14 cases) and an invariant-culture encoding regression test; ValidationAndPredictionTests are retained in the branch.
- Test-first evidence: test-only head 9732218 produced 13 expected wire/parser/culture failures. After implementation, exact head 22cd7724840e11e861a9a193b5c6926435bfe052 passed CI 51901754819 (Release build 0 warnings/errors, NUnit 111/111, verifier, asset catalog, Policy Gate and real WebSocket smoke); OSV 51901755017 PASS; Gitleaks PASS; Unity 51901754812 PASS (EditMode 26/26, PlayMode 1/1). Security 51901754820 remains FAIL on strict zizmor auditor: 54 findings (11 info, 26 low, 17 medium, 0 high), with 17 secrets-outside-env findings.
- Android/iOS exports remain NOT RUN. The parser's temporary arrays/substrings have no measured allocation budget yet; cross-runtime deterministic replay hashes, IL2CPP build/device tests, packet impairment, load/soak and slow-reader saturation remain open.
- PR #57 remains open and unmerged; its unique source changes are ported to PR #80. Do not merge #57 independently while the port is reviewed.


## 2026-12-26 — PR #80 Unity and server validation update

- Exact tested head before workflow-name cleanup: `0780eb68ec6c4aa2aaec31cdf6e9be8b8b5e16cc`.
- CI run [51903667443](https://github.com/live-egypt/ArenaStrike/actions/runs/51903667443) PASS: Release build 0 warnings/errors, NUnit 158/158, repository verifier, 35-record asset catalog and real Kestrel/WebSocket smoke all PASS.
- Unity run [51903667416](https://github.com/live-egypt/ArenaStrike/actions/runs/51903667416) PASS: Personal license activated, EditMode 26/26 and PlayMode 1/1, zero failures/skips. Android APK and iOS export jobs were SKIPPED because they require explicit workflow_dispatch inputs; mobile artifacts are not validated.
- OSV [51903667838](https://github.com/live-egypt/ArenaStrike/actions/runs/51903667838) PASS (repository has no package lockfiles; scanner reports no package sources). Gitleaks PASS.
- Strict Security [51903667493](https://github.com/live-egypt/ArenaStrike/actions/runs/51903667493) FAIL: 54 findings (11 informational anonymous job definitions, 26 low, 17 medium secrets-outside-env, 0 high). Explicit names were added to the 11 jobs; fresh exact-head Security scan pending. The 17 secret-environment findings require owner configuration and migration, not just YAML declarations.
- PR #80 remains Draft, stacked on PR #75. PR #75 still has 19 unresolved review threads. Main SHA remains `44e4dad43b583edd414f93deef634ba1e07b9d07`. No merge or main change.
- Workflow-name cleanup commits add explicit names to previously anonymous jobs in Anchore, APIsec, Appknox, CI, GHCR publish, Security, Bearer, 42Crunch, Defender for DevOps and OSSAR workflows. Exact new head must complete CI, Security, Unity and OSV again.


## 2026-12-26 — PR #80 exact-head verification after workflow audit cleanup

- Exact head `5f40adf6df3525099260fffc5c66c44509ed3e94`.
- CI [51928692078](https://github.com/live-egypt/ArenaStrike/actions/runs/51928692078) PASS: Release build 0 warnings/errors; NUnit 158/158; repository verifier; 35-record asset catalog; real Kestrel/WebSocket smoke; Policy Gate.
- Unity [51928692142](https://github.com/live-egypt/ArenaStrike/actions/runs/51928692142) PASS: Buildalon Personal activation succeeded; EditMode 26/26 and PlayMode 1/1, failures=0, skipped=0; evidence artifact ID 17904533638. The Unity CLI activation attempt first returned code 3, then the Unity Licensing Client fallback activated Personal successfully. Android APK and iOS Xcode jobs were skipped because manual dispatch inputs were not supplied; mobile platform builds remain NOT RUN.
- OSV [51928692464](https://github.com/live-egypt/ArenaStrike/actions/runs/51928692464) PASS; Gitleaks PASS.
- Strict Security [51928692110](https://github.com/live-egypt/ArenaStrike/actions/runs/51928692110) FAIL: 17 medium `secrets-outside-env`, 0 high/low/info. All 11 anonymous-definition and 26 low findings from the previous auditor result were removed without suppressions by adding workflow/job names, concurrency limits and permission comments. Owner must migrate the six workflows' credentials to protected environments.
- Added workflow concurrency to 18 workflows that lacked it; retained the existing Unity Mobile concurrency group. Added inline rationale to the non-obvious permission scopes in APIsec, Appknox, GHCR, 42Crunch, Defender, OSV and Bandit.
- PR #80 remains Draft and stacked on PR #75. PR #75 still has 19 unresolved automated review threads. Both use the old main base SHA `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`; current main is `44e4dad43b583edd414f93deef634ba1e07b9d07` (3 commits ahead; comparison shows one added documentation file). No branch reconciliation, merge or main update was performed.
- Remaining gates: protected environment/secret migration; triage parent PR #75 automated findings and obtain independent specialist review; resolve PR #17/#46/#52/#57 source overlaps; manual Android/iOS builds; slow-reader/load/soak/network impairment; .NET↔IL2CPP replay and physical-device tests.


## 2026-12-26 — PR #80 exact-head Unity and CI verification

- Latest checked head before this documentation-only follow-up: `b9641a5bf12994b2898679a9f3567b6dfe045268`. Main remains `44e4dad43b583edd414f93deef634ba1e07b9d07`; PR #80 is Draft and based on PR #75 branch `3c275a48bc40109e700088a2e05034d487a78d14`.
- CI run [51929223958](https://github.com/live-egypt/ArenaStrike/actions/runs/51929223958) PASS: Release build 0 warnings/0 errors, NUnit 158/158, repository verifier PASS, asset catalog PASS, and real WebSocket smoke PASS.
- Unity run [51929224014](https://github.com/live-egypt/ArenaStrike/actions/runs/51929224014) PASS: Unity 6000.3.30f1 Personal activation succeeded; EditMode 26/26 passed, PlayMode 1/1 passed; result XML and editor logs uploaded as artifact [17904637138](https://github.com/live-egypt/ArenaStrike/actions/runs/51929224014/artifacts/17904637138).
- Android APK and iOS Xcode export were **skipped by workflow design**, not failed: both jobs require explicit `workflow_dispatch` inputs (`build_android=true`, `build_ios=true`). The current GitHub integration does not expose a workflow-dispatch action, so mobile build jobs were not triggered. The workflow header comment was corrected to state this accurately; the workflow comment-only change is commit `11bf0457af91d409b6a3e837ceb5d38780191bc8` and requires fresh exact-head CI.
- OSV run [51929224213](https://github.com/live-egypt/ArenaStrike/actions/runs/51929224213) PASS. Gitleaks PASS. Strict zizmor auditor [51929223971](https://github.com/live-egypt/ArenaStrike/actions/runs/51929223971) FAIL: 17 medium `secrets-outside-env` findings, 0 info/low/high; standard persona suppresses 17 findings. Owner must configure protected GitHub Environments and migrate secrets; no credentials changed.
- PR #80 has 0 inline review threads. Base PR #75 now has 14/19 review threads resolved: 11 localhost findings in EditMode URL-policy tests were replied to with source evidence and resolved as test-only false positives (including the final remaining test thread); 3 additional test threads were already resolved/outdated. Five remain open: 3 DevSkim secret-context references (the strict zizmor environment finding remains real) and 2 Checkov workflow_dispatch-input findings. Replies explain the evidence and leave the security/policy findings open. No merge, rebase, release, or main change.
- Still NOT RUN: Android/iOS exports, physical-device validation, cross-runtime deterministic replay, network impairment/soak/load, slow-reader saturation, and independent security/network/Unity specialist sign-off.


## 2026-12-26 — CI secret boundary and mobile dispatch remediation

- Rechecked PR #80 head `8c321eccbd6b622f23d4fcad51bc14bbf358e72e`: CI `51942306472` PASS — Release build 0 warnings/errors, NUnit 158/158, verifier, 35-record asset catalog and real WebSocket smoke; Policy Gate PASS. Unity `51942306421` PASS — Personal activation, EditMode 26/26 and PlayMode 1/1; artifact `17910406036`. Android/iOS jobs were skipped because the event was a pull request; no mobile exports are claimed. OSV `51942306731` PASS; Gitleaks PASS. Strict zizmor `51942306458` FAIL with 17 medium `secrets-outside-env` findings.
- Added job-level Environment declarations: `unity-ci`, `apisec-scan`, `appknox-scan`, `bearer-scan`, and `crunch42-scan`. Credentials have NOT been moved, and GitHub Environment approval/deployment rules have NOT been configured or verified. The owner-controlled security gate remains BLOCKED.
- Removed mobile `workflow_dispatch` inputs; a manual dispatch from `main` now runs both Android and iOS export jobs after the Editor tests. This avoids Checkov's non-empty dispatch input finding without suppressions. Trade-off: both platform jobs run together; Android and iOS remain NOT RUN until a manual dispatch is executed.
- Restricted Unity test job to main or same-repository PRs; restricted Android/iOS export jobs to manual dispatch from main. Fork PRs cannot receive Unity credentials through this job.
- Corrected ADR-011 and Runbook; added ADR-023 for zero-input mobile dispatch and environment declarations. Environment configuration remains owner action.
- Exact-head CI, Unity, Security and OSV runs are pending on the resulting commits; the previous 8c321 evidence does not transfer to the new head.
- PR #80 still targets PR #75's integration branch. PR #75 has 5 unresolved review threads (3 secret-context findings and 2 Checkov findings on its own older workflow); PR #80 has 0 inline threads. No merge or main update.


## 2026-12-26 — Strict wire optional-field validation and unsigned tick support

- Test-first red head: `d00411ed578353747b4e40c26843f510bf9d8f9c`; CI [51944110705](https://github.com/live-egypt/ArenaStrike/actions/runs/51944110705) failed exactly the three newly added regression tests, while the existing 158 tests passed (total 161, 3 failed). The failing cases were malformed/duplicate optional fields in input and snapshot payloads, plus valid ticks above `Int32.MaxValue`.
- Implementation head: `131af5fb0a6d4dd94a24fa24cd747f2a2aea21c0`. Added optional-field lookup that distinguishes absence from malformed/duplicate values; present input fields (`s`, `l`, `sp`, `r`, `w`) are range/type checked. Present snapshot player fields (`s`, `l`, `m`, `w`) are parsed strictly and duplicates rejected. Missing optional fields retain protocol-v1 defaults for backward compatibility.
- Added unsigned 32-bit tick parsing for input, ping, welcome and snapshot envelopes; accepts `0..4294967295`, rejects overflow/negative values. No wire version, field names, dependencies or serialization format changed.
- **PASS — CI / Policy Gate:** [51944383323](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383323). Release build 0 warnings/0 errors; NUnit 161/161; repository verifier PASS; asset catalog 35 concepts PASS; real Kestrel/WebSocket smoke PASS; Policy Gate PASS.
- **PASS — Unity:** [51944383254](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383254). Unity Personal activation successful; EditMode 26/26, PlayMode 1/1, failed=0, skipped=0. Evidence artifact [17910319679](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383254/artifacts/17910319679), SHA-256 `826c238477df6db0ca12c0593e65ad88ea199b4cb27b01af1b81e18efc0efe5c`.
- **PASS — Security:** [51944383294](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383294); strict zizmor auditor and Gitleaks report no findings. **PASS — OSV:** [51944383584](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383584).
- Android APK and iOS Xcode export jobs were skipped on this PR event by workflow design. They remain NOT RUN; a zero-input workflow_dispatch on `main` runs both after Unity Editor tests.
- PR #80 remains Draft, stacked on PR #75. Main remains `44e4dad43b583edd414f93deef634ba1e07b9d07`. GitHub Environment objects, reviewers/branch restrictions and secret migration remain owner actions and have not been verified. No merge, rebase, release, deployment, secret or infrastructure action.
- Remaining test gates: device/IL2CPP builds, cross-runtime replay hashes, packet-loss/jitter/latency/load/soak, measured slow-reader cancellation and independent Core/network/Unity security review.


## 2026-12-26 — PR #80 exact-head verification update

- Current observed PR #80 head: `fdd6477f1c127e54687cd426380ac6ce93c9b4be`, Draft, stacked on PR #75 head `3c275a48bc40109e700088a2e05034d487a78d14`. Main remains `44e4dad43b583edd414f93deef634ba1e07b9d07`; PR #75 itself is based on older main SHA `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- CI run [51944870488](https://github.com/live-egypt/ArenaStrike/actions/runs/51944870488) PASS: Release build 0 warnings/errors; NUnit 161/161; verifier PASS; asset catalog PASS (35 records); real WebSocket smoke PASS; Policy Gate PASS.
- Unity run [51944870458](https://github.com/live-egypt/ArenaStrike/actions/runs/51944870458) PASS: Unity Personal activation; EditMode 26/26, PlayMode 1/1; artifact [17911365190](https://github.com/live-egypt/ArenaStrike/actions/runs/51944870458/artifacts/17911365190). Android and iOS jobs were SKIPPED because they run only on explicit workflow_dispatch on main; no APK or Xcode export was generated.
- Security run [51944870470](https://github.com/live-egypt/ArenaStrike/actions/runs/51944870470) PASS: both default and strict `zizmor --persona=auditor` report no findings; Gitleaks reports no leaks. zizmor was in offline mode. Workflow YAML declares `unity-ci` for jobs using Unity credentials, but actual environment protection/reviewers and migration of credentials from repository secrets to environment secrets remain NOT VERIFIED; owner-side settings inspection is required.
- OSV run [51944870895](https://github.com/live-egypt/ArenaStrike/actions/runs/51944870895) PASS.
- PR #80 has 0 inline review threads. PR #75 retains 5 unresolved review threads (3 DevSkim secret-context findings and 2 Checkov dispatch-input findings); replies explain the distinction but do not close them. PR #75 is Draft and based on stale main SHA 4625e41..., so reconcile the stack against current main before promotion.
- Current CI log reports a Node.js 20 deprecation warning for an action forced to Node.js 24; update to a compatible action version in a separate validated change.
- Still NOT RUN: Android APK, iOS Xcode export, physical devices, deterministic cross-runtime replay, network impairment/soak/load, slow-reader saturation, and independent specialist approvals. No merge, rebase, release, or main change.


## 2026-12-26 — repository-wide PR inventory and merge gate

- Uploaded ArenaStrike-main-4625e41.zip and ArenaStrike-main-only were independently verified: ZIP has 163 files; Git bundle verifies and points to main SHA 4625e41ffaae3d8071335fe8cc454e3e9f2ff800; all 163 tracked paths and contents match exactly. Live main is 44e4dad43b583edd414f93deef634ba1e07b9d07; compare shows only docs/PRODUCTION_READINESS_MANIFEST.md added in the live tree.
- Live inventory: 47 open PRs (11 Draft, 36 non-Draft). 41 target main; 40 of those still use old base SHA 4625e41. Stacked bases: #80→#75, #56→#54, #53→#47, #52→#46, #45→#30, #30→closed/unmerged #29.
- Major overlap clusters: CI/Unity/security #73/#75/#80; ingress #17/#80; wire/prediction #57/#80; input mapping #46/#52/#80; spawn #47/#53; simulation #39/#47/#53; documentation #41/#55/#61/#68/#72 and others. See docs/PR_BACKLOG_TRIAGE_2026-12-24.md current snapshot addendum.
- PR #80 head before the MobSF restoration: fdd6477f1c127e54687cd426380ac6ce93c9b4be. Exact-head CI 51944870488 PASS: Release build 0 warnings/errors, NUnit 161/161, repository verifier, asset catalog and real WebSocket smoke PASS. Unity 51944870458 PASS: activation succeeded, EditMode 26/26, PlayMode 1/1. Gitleaks and strict zizmor in 51944870470 PASS with no findings; OSV 51944870895 PASS; Policy Gate PASS. Android/iOS jobs SKIPPED by design.
- PR #80 has no inline review threads or submitted reviews. Its base PR #75 still has 5 unresolved threads (3 DevSkim secret-context alerts and 2 Checkov dispatch-input alerts); replies explain the distinction but do not close them. The current #80 head is based on #75, not main; scanner workflows restricted to PRs targeting main are therefore not fully exercised by that run.
- Restored MobSF mobile scan in integration branch; removed --no-fail so findings fail the scan job. Commit 0c0da57334bd76bb0df5fdf8e26e88253d2b9692 restored the workflow; commit b9815e0a3c08f4549c40ed25b87f3a8346ac7e8c removed non-failing mode. Exact-head CI is now NOT RUN / PENDING after these commits.
- The integration candidate removes CRDA, Debricked, Frogbot, EthicalCheck and SecurityCodeScan; reasons and coverage caveats are documented in docs/INTEGRATIONS.md. MobSF was the unique mobile-source scanner and is restored. Independent security review is still required.
- No PR merged, closed or rebased; main, infrastructure and secrets unchanged. Merge remains BLOCKED until a clean main-targeted integration PR gets full required checks, MobSF evidence, human CODEOWNER/independent specialist reviews, resolved review threads, and verified protected GitHub Environment configuration.


## 2026-12-26 — exact PR #80 head 8687e981 validation and scanner scope

- PR #80 head `8687e981d145ec8342f4d1a800c62bdf47e61031`, Draft, stacked on PR #75 head `3c275a48bc40109e700088a2e05034d487a78d14`. Main remains `44e4dad43b583edd414f93deef634ba1e07b9d07`.
- CI [51948474118](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474118) PASS: Release build 0 warnings/0 errors; NUnit 161/161; repository verifier PASS (including full-SHA action comment invariant); asset catalog 35 records PASS; real WebSocket smoke PASS; Policy Gate PASS.
- Unity [51948474110](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474110) PASS: Unity Personal activation; EditMode 26/26; PlayMode 1/1; 0 failed/0 skipped; artifact [17912327168](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474110/artifacts/17912327168), SHA-256 `c91ccc72a371bfa238cf57ab599b58c1f0fc798b78dce954b1f9595203a93be1`.
- Security [51948474122](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474122) PASS: strict zizmor auditor no findings, Gitleaks PASS. OSV [51948474640](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474640) job PASS but logs say no package sources/lockfiles; NuGet dependency coverage BLOCKED pending committed packages.lock.json.
- MobSF [51948474145](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474145) PASS: `--exit-warning` and SARIF upload. Scope does not include C# or IL2CPP; keep Unity C# and binary/device security checks separate.
- Upgraded pinned workflow actions to Node 24-compatible releases: checkout v7.0.1 SHA `3d3c42e5aac5ba805825da76410c181273ba90b1`; setup-dotnet v6.1.0 SHA `0f4a354dd5547a28c70b7853dbd95d5b67886e73`. CI completed without the prior Node.js 20 deprecation annotation.
- Android APK and iOS Xcode export remain SKIPPED on PR events; only manual dispatch from main runs both. No physical device validation.
- PR #75 still has 5 unresolved review threads; PR #80 remains Draft and stacked. No merge/rebase, main change, secrets or infrastructure changes.

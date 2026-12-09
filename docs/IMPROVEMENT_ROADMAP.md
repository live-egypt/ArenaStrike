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

## Current blockers snapshot — 2026-12-09
- PR #4 head `46d9e8a36f3ab9de3e06e47d04cf063856aa14d7`: .NET build PASS; 39/39 .NET tests PASS; repo verifier PASS; real WebSocket smoke FAIL while waiting for welcome after duplicate hello (run `48333483569`).
- Unity run `48333483640`: Core DLL build PASS and .NET tests PASS; Unity tests BLOCKED/FAIL before test execution because GameCI requested a nonexistent `unityci/editor:ubuntu-6000.3.30f1-linux-il2cpp-3` image; Android/iOS jobs SKIPPED.
- PR #4 has 11 unresolved automated security review threads. Each requires contextual triage.
- PR #3 workflow currently violates repository workflow policy by using `ubuntu-latest` and mutable action tags; fix and verify before merge.
- GHCR workflow currently publishes a moving `:latest` tag and runs on ordinary `main` pushes; this must be corrected before enabling publication.
- `Program.cs` has no explicit trusted-proxy allowlist or WebSocket Origin policy. Production ingress remains a release blocker.
- No merge, package publication, production deployment, or public competitive release is authorized by this roadmap.

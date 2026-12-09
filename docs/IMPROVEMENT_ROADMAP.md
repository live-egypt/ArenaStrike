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

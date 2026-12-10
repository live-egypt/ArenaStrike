# ArenaStrike engineering audit — 2026-12-09

## Scope and evidence

Reviewed the repository's `main` and `import/phase2-source` branches, project README, solution/project files, architecture decisions, security model, runbook, wire protocol, CI/security/mobile/container workflows, server entry point, Unity bootstrap and WebSocket transport, and open review feedback on PR #4.

This is a source review, not a claim that a clean build, Unity import, device build, load test, or live multiplayer match has passed. CI results must be inspected after this commit.

## Executive decision

**Keep the existing architecture for the next iteration. Do not migrate engines or add a networking framework now.**

The current separation is coherent for a small top-down arena:
- Unity 6.3 is presentation/input/client runtime.
- `ArenaStrike.Core` is a shared, integer-only simulation targeting `netstandard2.0` / C# 9.
- .NET 10 / ASP.NET Core owns authoritative simulation and WebSocket sessions.
- The custom protocol is intentionally small and dependency-light.

Adding NGO, Netcode for Entities, Mirror, FishNet, Photon, a second serializer, or a second physics authority now would create competing simulation/tick/serialization ownership. Revisit only against a measured requirement (relay/NAT traversal, larger player counts, or proven transport bottleneck).

## Findings

### P0 — fix before accepting the source branch

1. **Unity client compile defect found and corrected.** `ClientBootstrap.cs` had a malformed string concatenation in the ammo/stance HUD (`stanceName +  +`). Corrected the expression in commit `32297f06c7a922e64aa44bc69457570b8ba6c3de`. CI must confirm the full Unity compilation; the static Python verifier does not parse C#.
2. **Main branch is not the source of truth yet.** `main` README describes a source upload in preparation. The actual Unity/.NET source is in `import/phase2-source`. Keep public release disabled until source import PR is reviewed and merged through passing gates.
3. **PR #4 has unresolved automated security comments.** Findings include plain HTTP/WS references and localhost development defaults. Some Android manifest findings may be namespace URL false positives; review each alert's exact dataflow rather than blindly changing XML namespace declarations. Production must use WSS at the TLS edge; local loopback is development/test-only.
4. **No public competitive release.** Authentication/account identity is explicitly absent in v1. Display names are not identity. Public matchmaking, paid items, rankings, and moderation must remain disabled until a real identity and abuse-control design exists.

### P1 — security and operational gates before public online service

- Configure an explicit reverse-proxy trust boundary for forwarded headers (known proxy IPs/networks); do not trust arbitrary client-supplied forwarded headers.
- Add a production WebSocket Origin allowlist for browser clients. Native clients may not send an Origin header; define and test the native-client policy explicitly.
- Enforce TLS/WSS at ingress, connection-rate and per-IP caps, concurrent socket caps, handshake timeout, idle timeout, and message/connection budgets at both edge and application layers.
- Add application-level authentication only when account identity is introduced. Validate token issuer, audience, expiry, revocation/session policy, and never use player display names as authorization.
- Review reconnect/disconnect cleanup, cancellation, backpressure, queue overflow, slow-client behavior, and shutdown under load.
- Add structured operational metrics: active connections, joins/leaves, rejected handshakes, malformed frames, rate-limit closures, queue saturation, tick duration/jitter, snapshot bytes, send latency, GC allocation, and server memory/CPU. Avoid player names, tokens, or full payloads in metric labels/logs.
- Make readiness distinct from liveness once the service gains dependencies. Current identical health behavior is acceptable only for the current in-memory single-process service.

### P1 — correctness, gameplay and network quality

- Preserve one authoritative simulation and one 30 Hz server tick until measurements justify a change.
- Build deterministic replay fixtures: input stream + seed/config + expected state hash at selected ticks. Run the same fixtures in .NET and Unity/IL2CPP.
- Add property/fuzz tests for `Wire` parsing, invalid UTF-8, truncated/fragmented frames, unknown fields/types, integer boundaries, oversized messages, malformed JSON, duplicate/late/future inputs, and disconnect races.
- Add network impairment tests at 0/50/100/150/250 ms RTT, jitter, 1/3/5% packet loss, reordering where applicable, bandwidth caps, and abrupt disconnect/reconnect.
- Measure hit registration before implementing rewind/lag compensation. If needed, implement bounded server-side history and explicit maximum rewind; test wall/cover edge cases and fairness.
- Validate prediction/reconciliation against recorded server snapshots. Never let client prediction decide damage, hit, kill, ammo, or authoritative movement.
- Define gameplay balance fixtures for weapon DPS, time-to-kill, effective range, spread/recoil, reload, stamina, movement speed, hitbox dimensions, and role/bot win rates.

### P1 — Unity/mobile performance and presentation

- Establish representative low/mid/high Android device baselines before changing rendering or assets.
- Profile on-device CPU, GPU, memory, GC allocations, thermal throttling, battery, frame pacing, and loading. Do not accept Editor-only performance as mobile evidence.
- Set budgets by device tier: frame-time percentiles (P50/P95/P99), peak resident memory, startup time, scene-load time, APK/AAB size, network bytes/sec, and thermal stability over a sustained session.
- Use URP mobile renderer settings, GPU instancing, static/dynamic batching only where profiler proves benefit, reduced overdraw, LODs, occlusion where useful, texture compression by target GPU, audio voice limits, object pooling for frequent transient VFX/projectiles, and bounded allocations in hot paths.
- Avoid Addressables or extra asset frameworks until content size/loading needs justify them. For a small prototype, built-in asset references and a compact asset budget may be cheaper and more reliable.
- Replace production-facing `OnGUI` controls with a responsive, accessible UI only after gameplay and input behavior are stable. Keep a debug HUD behind a development build flag.
- Test touch multi-touch, safe areas, aspect ratios, Arabic RTL shaping, font fallback, low DPI/high DPI, background/resume, permissions, and Android cleartext policy.

### P2 — content, simulation and AI

- Keep simulation rules in Core; keep Unity transforms, animation, VFX, audio and camera out of authoritative logic.
- Bot decisions should be deterministic from explicit state/seed where bots affect competitive outcomes. If non-deterministic planning is used, the server still owns decisions and outcomes.
- Build scenario suites: 1v1, full arena, spawn contention, simultaneous kills, projectile crossing, obstacle edge/corner collisions, map boundary, respawn, reload interruption, low-health, bot stuck/recovery, and all weapons/stances.
- Use automated bot-vs-bot batches to detect regressions in win rate, match duration, weapon pick rate, time-to-kill and stuck rate. Do not tune against one hand-picked match.
- Art/audio assets must have recorded provenance, license, source URL, modification status and attribution. Do not copy proprietary game assets, maps, sounds, code, or branded UI. Recreate mechanics and broad design patterns independently.

## External reference review

These references are useful as design evidence, not dependencies to copy wholesale:

- Unity's current netcode comparison: Netcode for Entities is server-authoritative with client prediction and DOTS; Netcode for GameObjects is a higher-level GameObject approach. ArenaStrike's current small custom server does not yet demonstrate a need to migrate.
  https://docs.unity.com/multiplayer/netcode/netcode
- Unity latency patterns explain server authority, prediction/anticipation and server rewind trade-offs. Use them to define tests before implementing compensation.
  https://mp-docs.dl.it.unity3d.com/netcode/2.1.1/learn/dealing-with-latency/
- Unity server-authoritative physics guidance describes simulating physics on the authority and synchronizing non-authoritative rigidbodies. ArenaStrike currently uses integer Core simulation; do not add a second authoritative Unity physics world.
  https://mp-docs.dl.it.unity3d.com/netcode/current/advanced-topics/physics/
- Microsoft Kestrel security guidance notes WebSocket connections bypass ordinary HTTP rate limiting, need message-size limits, authentication before acceptance, and explicit Origin policy. Application-level per-message controls remain necessary after upgrade.
  https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/security-considerations?view=aspnetcore-10.0
- GitHub Actions secure-use guidance recommends immutable full-length SHA pinning for third-party actions. Existing ArenaStrike workflows largely follow this; keep it enforced.
  https://docs.github.com/en/actions/reference/security/secure-use
- Edgegap's Godot arena sample is a useful comparison for dedicated-server ownership, bots, match modes and deployment; its engine/network stack is not a drop-in dependency.
  https://github.com/edgegap/game-sample-godot-arena-shooter
- DADABOOM demonstrates authoritative simulation, snapshot interpolation, lag compensation and bots in a browser-first arena shooter. Study its concepts and tests, not its code/assets without license review.
  https://github.com/longmaolab/godot-pvp
- Unity mobile guidance highlights on-device profiling, URP, Addressables and platform-specific budgets. Add Addressables only when actual content scale requires it.
  https://connect-mediagw.unity.com/collection/ship-your-first-mobile-game
- Unity Memory Profiler guidance supports explicit platform memory budgets and measured allocation analysis.
  https://unity.com/how-to/analyze-memory-usage-memory-profiling-tools

## Workflow inventory and gaps

Existing workflows discovered:
- `arenastrike-ci.yml`: .NET build/test, repository invariant checks, real server + wire smoke test.
- `arenastrike-security.yml`: Gitleaks and zizmor.
- `arenastrike-unity-mobile.yml`: Core DLL build, .NET tests, Unity EditMode/PlayMode tests, Android APK and iOS export (license secrets required).
- `arenastrike-ghcr-publish.yml`: container publishing.
- `dxf-acis-manifold.yml`: manual CAD geometry verification.

Keep existing workflows; do not duplicate them. Required next additions/changes after source branch CI is green:
1. Add dependency review for PRs and scheduled dependency update policy.
2. Add CodeQL or equivalent C# SAST after validating repository language/build support and alert noise.
3. Add a separate deterministic replay/property/fuzz test job.
4. Add a separate load/soak workflow (scheduled/manual, never every PR by default).
5. Add Unity performance benchmark workflow with a stable runner/device strategy; hosted runner results are not a substitute for physical devices.
6. Publish immutable container digests and SBOM/provenance; do not use mutable tags as deployment identifiers.
7. Keep CAD validation optional and independent of game CI unless a real CAD asset becomes a release dependency.

## Phased implementation and acceptance gates

### Phase 0 — establish a trustworthy baseline
- Merge/review source import only after clean .NET build/test, static checks, smoke test, Unity compile and available EditMode/PlayMode tests.
- Resolve every open security alert or document a false-positive rationale with evidence.
- Verify all Unity package versions, project version, SDK pins, licenses and asset provenance.
- Deliverable: baseline report with exact commit, workflow run IDs, artifacts and unresolved blockers.

### Phase 1 — correctness and determinism
- Add cross-runtime replay/state-hash tests, protocol fuzzing, edge-case simulation tests and server lifecycle tests.
- Acceptance: identical expected hashes on .NET and Unity runtime; no unbounded queues or unhandled parser exceptions.

### Phase 2 — security and operations
- Configure proxy trust/origin/TLS policies, handshake and message budgets, rate controls, observability, incident runbook and secret rotation.
- Acceptance: negative tests for invalid origin, no TLS at production edge, invalid identity/token when auth exists, floods, oversize frames, slow clients and restart.

### Phase 3 — network fairness and scale
- Add impairment simulation, interpolation/prediction telemetry, replayable desync reports and bounded rewind only if measured necessary.
- Acceptance: documented latency envelope, fair hit registration, stable tick budget and bounded memory under soak.

### Phase 4 — mobile quality
- Profile representative real devices; tune rendering, content, UI, thermal behavior and startup.
- Acceptance: published per-tier budgets met during sustained play; no device-specific crashes or runaway memory.

### Phase 5 — gameplay, bots and content
- Scenario matrix, bot tournament batches, balance analytics, map collision validation, art/audio provenance.
- Acceptance: no regression in core scenario suite; measured balance and UX targets approved by gameplay owner.

### Phase 6 — release readiness
- Immutable builds, SBOM, signing, staged rollout, rollback, telemetry, support/abuse processes and human approval.
- Acceptance: all P0/P1 closed, no critical/high exploitable findings, all release tests green, production ingress/auth/observability proven.

## Locked / unresolved work policy

Any failed, flaky, untestable, or security-sensitive change is marked **BLOCKED** with:
- exact file/line/commit and reproduction;
- severity and impact;
- owner role (not an invented individual);
- evidence required to unblock;
- safe fallback/feature flag;
- tests to add;
- explicit reviewer approval required.

Do not silently skip a failed gate, lower a test threshold to green, suppress a security alert without rationale, or publish an unverified build.

## Review and approval boundaries

Automation may inspect, test, lint, benchmark, open reports and prepare pull requests. It must not merge a release, rotate credentials, alter production infrastructure, publish a public competitive release, or enable payments/accounts without an authorized human approval and verified rollback path.

# Initial Engineering Audit

> Historical checkpoint for the earlier `ArenaStrike-Production-Complete.zip` archive (2026-12-08). For the latest `ArenaStrike-Production-Final.zip` review, use `ARABIC-ENGINEERING-AUDIT-2026-12-09.md` and its implementation plan. The findings below are not an audit of the newer archive.

**Audit date:** 2026-12-08
**Source:** `ArenaStrike-Production-Complete.zip` (72 archive entries)
**Project identity:** ArenaStrike Arena — standalone arena-shooter project
**Audit status:** Static review and source-level hardening performed; runtime verification remains pending.

## Executive assessment

The archive is a coherent, compact multiplayer arena-shooter baseline. It contains a deterministic shared simulation, an ASP.NET Core WebSocket host, a Unity client, unit tests, a live smoke-test harness, Docker packaging, and GitHub Actions workflows.

It is **not yet verified as production-ready**. The .NET SDK and Unity Editor were unavailable in the audit execution environment, so no claim is made that the solution compiles, the NUnit suite passes, the Unity project imports, or Android/iOS builds succeed. The production runbook also requires external TLS termination, connection-rate limiting, and deployment monitoring.

## Inventory

| Area | Present in archive | Assessment |
|---|---|---|
| Shared simulation | `src/ArenaStrike.Core` | Deterministic integer-based simulation; `netstandard2.0`, C# 9 |
| Server | `src/ArenaStrike.Server` | ASP.NET Core .NET 10, WebSocket transport, single authoritative tick loop |
| Unity client | `UnityClient` | Unity `6000.3.30f1`; rendering, input, prediction, interpolation, offline AI trial |
| Tests | `tests/ArenaStrike.Tests` | NUnit coverage for Core; server exercised by a live smoke test |
| Mobile | Android manifest, touch input, Android/iOS build methods | Build workflow exists; device builds and store readiness are unverified |
| Delivery | Dockerfile, Compose, GitHub Actions | CI/security/mobile workflows exist; runtime secrets and deployment infrastructure remain external |
| Persistence / accounts | Not present | Deliberately outside v1 scope |
| Matchmaking / rooms | Not present | One arena per server process |

## Findings and changes made during this audit

### High — pre-join clients could receive game snapshots

**Evidence:** `ConnectionManager` registered every accepted socket before the client completed `hello`, and `Broadcast` originally sent snapshots to every registered connection.

**Change:** Broadcast now sends snapshots only to connections with an assigned player ID. Unjoined sockets no longer receive the game-state stream.

### High — repeated `hello` could queue duplicate joins

**Evidence:** `PlayerId` is assigned asynchronously by the game tick thread. A client could send multiple `hello` frames before that assignment occurred.

**Change:** Added an atomic one-time join gate to each connection. Only the first valid `hello` can enqueue a join.

### High — disconnect racing with join could leave an orphan player

**Evidence:** A socket could close after its join command was queued but before the game tick assigned a player ID. A simple `RequestLeave(0)` would not remove a player subsequently created by the queued join.

**Change:** Connection close and player-ID assignment now coordinate through a lifecycle lock. The tick thread skips already-closed joins and removes a just-created player if assignment loses the race.

### High — unbounded concurrent socket intake

**Evidence:** The original connection manager had no process-level cap on simultaneously accepted sockets.

**Change:** Added a hard limit of 64 active connections. Public deployments still require reverse-proxy per-IP limits and connection-rate controls.

### Medium — join and leave channels could silently discard commands

**Evidence:** Join/leave channels used `DropOldest`, which could evict an earlier accepted lifecycle command without informing the connection handler.

**Change:** Join and leave channels now use `Wait` mode. A full join queue is explicitly rejected; the leave queue capacity is 128, above the 64-connection cap.

### High — Android cleartext traffic was enabled in the shipped manifest

**Evidence:** `AndroidManifest.xml` enabled `usesCleartextTraffic` globally.

**Change:** Cleartext traffic is disabled in the production manifest. Android online deployments must use `wss://`. Local plaintext testing should use a separate development-only manifest/configuration.

### Medium — repository verifier produced false positives

**Evidence:** The old shell verifier searched raw source text and matched forbidden library names, serializer names, and numeric types inside comments and documentation strings.

**Change:** Replaced it with a Python verifier that strips C# comments and literals before code-level checks. The verifier now passes against the audited source tree.

### Medium — Unity workflow actions were not SHA-pinned

**Evidence:** `unity-mobile.yml` referenced GameCI and artifact actions by floating major tags.

**Change:** Replaced those references with full commit SHAs and version comments. The selected upstream refs were checked against GitHub tag refs on 2026-12-08.

## Remaining release blockers

| Priority | Gap | Required evidence to close |
|---|---|---|
| P0 | .NET build and tests not executed in this environment | Green GitHub CI run on the new repository |
| P0 | Unity Editor import and EditMode tests not executed | Green Unity test job using a valid Unity license configuration |
| P0 | Android/iOS builds not executed on target toolchains | Successful APK and Xcode export artifacts; device smoke tests |
| P0 | Production ingress not provisioned | WSS endpoint, TLS, proxy connection limits, IP rate limits, 64 KB message cap |
| P1 | Client reconnect/backoff absent | Tested reconnect state machine with cancellation and bounded retries |
| P1 | Metrics are recorded but no `/metrics` exporter endpoint is configured | Exposed scrape endpoint and dashboard/alert definitions |
| P1 | No authentication or identity | Acceptable only while launch explicitly remains anonymous; add token auth before identity-bound features |
| P1 | No persistence or recovery | Product decision and migration/backup plan before persistent accounts or leaderboards |
| P1 | No multi-room/matchmaking | Keep single-arena scope explicit until protocol v2 and room lifecycle are designed |
| P2 | Origin policy not configured | Define allowed origins if a browser client is introduced; do not treat Origin as authentication |
| P2 | Container base images use tags, not immutable digests | Record and deploy verified base-image digests in release build provenance |

## Architecture and scope decisions

The archive's existing decisions are preserved: one authoritative server, one arena, protocol v1 frozen, in-memory state, no account system, no database, and TLS terminated at an external reverse proxy. This audit does not silently add a database, account provider, matchmaking service, or second networking framework.

## Verification performed

| Check | Result |
|---|---|
| Archive inventory | 72 entries inspected |
| Repository invariant script | PASS after verifier correction |
| Shell syntax | Pending final packaging check |
| Python syntax | Pending final packaging check |
| `dotnet build` / `dotnet test` | NOT RUN — .NET SDK unavailable |
| Live WebSocket smoke test | NOT RUN — requires built server |
| Unity EditMode tests | NOT RUN — Unity Editor unavailable |
| Android/iOS builds | NOT RUN — Unity platform toolchains/licensing unavailable |
| Container build / runtime | NOT RUN — Docker unavailable |

## Release acceptance gates

A release may be called production-ready only after all of the following are evidenced by CI or deployment records:

1. `dotnet build` and `dotnet test` pass in Release configuration.
2. `tools/verify-repo.sh` passes.
3. `tools/smoke-test.sh` passes, including the WebSocket join/input/snapshot/ping path.
4. Unity EditMode tests pass using the exact editor version in `ProjectVersion.txt`.
5. Android APK and iOS Xcode export complete; both are tested on real target devices.
6. Public traffic reaches the server only through TLS/WSS termination and a rate-limiting proxy.
7. A load test demonstrates acceptable tick duration, memory use, connection churn, and snapshot throughput at the intended concurrent-player target.
8. Deployment digest, rollback procedure, logs, health checks, and operational ownership are recorded.

# Phase log — 2026-12-11 — WebSocket lifecycle coverage, deterministic replay, architecture diagrams

## Scope
- Phase 1 (network correctness, P0): real-WebSocket lifecycle tests against the actual Kestrel endpoint.
- Phase 5 (determinism, P1/P2): fixed-input replay with canonical FNV-1a state hashes.
- Documentation: Mermaid diagrams for system context, wire protocol, tick loop, and CI workflow in `docs/ARCHITECTURE.md`.
- Test infrastructure: shared `ServerTestHost` and `WebSocketTestClient` helpers (no duplicated server-process code).

## Changes (branch `vibe/ws-integration-test-cb7810`, PR #13)
- `tests/ArenaStrike.Tests/ServerTestHost.cs` (new): builds and starts the real `ArenaStrike.Server` as a child process (`ARENASTRIKE_MIN_PLAYERS=0`), waits for `/health`, captures server output for failure diagnostics.
- `tests/ArenaStrike.Tests/WebSocketTestClient.cs` (new): `ClientWebSocket` wrapper enforcing one-send/one-receive concurrency, EndOfMessage reassembly (RFC 6455 section 5.4), pong tick verification, and server-close expectation.
- `tests/ArenaStrike.Tests/WebSocketLifecycleTests.cs` (new, 7 tests): ping/pong echo, duplicate hello produces exactly one welcome, binary frame ignored with surviving connection, malformed JSON ignored with surviving connection, fragmented hello reassembled into welcome, unjoined socket receives no snapshots, oversized message (> 256 bytes) causes server close.
- `tests/ArenaStrike.Tests/DeterministicReplayTests.cs` (new, 2 tests): 600-tick, 4-player scripted replay hashed every 60 ticks with FNV-1a over every int/bool field in canonical order; two identical runs must match, a one-player input divergence must differ.
- `tests/ArenaStrike.Tests/WebSocketIntegrationTests.cs` (refactor): now uses the shared helpers; assertions unchanged.
- `tests/ArenaStrike.Tests/WebSocketLoadTests.cs` (new, 4 tests): connection-flood rejection at the 64-socket cap with server survival, 20-cycle reconnect storm with unique ids and zero ghost players (`/api/info`), 10x disconnect races while join is pending followed by a healthy normal join, and a slow-reader scenario proving outbound DropOldest backpressure: snapshots drop, ticks keep advancing (>= 30 ticks during a 1.5 s pause), ping/pong stays interactive.
- `docs/ARCHITECTURE.md`: ASCII diagram replaced with four Mermaid diagrams.
- No changes to `src/` — simulation and server code untouched.

## External research applied
- [Microsoft Q&A — ClientWebSocket close-frame handling](https://learn.microsoft.com/en-us/answers/questions/1486421/why-the-receiveasync-method-of-clientwebsocket-nev): `ReceiveAsync` surfaces server close as a `Close` message type; used in `ExpectServerCloseAsync`.
- [C# Corner — testing WebSocket fragmentation in .NET](https://www.c-sharpcorner.com/article/how-to-test-websocket-reconnection-and-network-failures-in-net): fragmented messages must not be mistaken for complete messages; receive until `EndOfMessage` (implemented in `WebSocketTestClient.ReceiveTextAsync`).
- [Gaffer On Games — Deterministic Lockstep](https://gafferongames.com/post/deterministic_lockstep/) and [Floating Point Determinism](https://gafferongames.com/post/floating_point_determinism/): replay verification requires integer-only simulation and canonical state hashing; ArenaStrike Core already satisfies the integer-only rule (see `docs/WORLD-RULES.md`).
- [Bugnet — debugging desync in deterministic lockstep](https://bugnet.io/blog/how-to-debug-desync-in-deterministic-lockstep-games): hash the state on a periodic cadence and run replay checks in CI; CI already runs `dotnet test` on every PR/push, so the new replay tests gate every change.
- [beefed.ai — deterministic fixed-point physics](https://beefed.ai/en/deterministic-fixed-point-physics): canonical field-order hashing over raw integer representations (implemented in `DeterministicReplayTests.HashState`).

## Verification evidence (local run, .NET SDK 10.0.404, `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`)
- `dotnet build ArenaStrike.sln -c Release` — PASS, 0 errors, 0 warnings.
- `dotnet test ArenaStrike.sln -c Release` — PASS, **58/58** (45 pre-existing + 7 lifecycle + 2 replay + 4 load).
- `bash tools/verify-repo.sh` — PASS.
- `bash tools/smoke-test.sh` — PASS (real server + real wire protocol).
- CI on PR #13 head: all checks green (build-test-verify-smoke, CodeQL, Codacy, Bearer, Bandit, DevSkim, OSSAR, MobSF, Anchore SBOM, Defender, Scorecard).

## Defects found and fixed during test development
- Player names longer than 16 characters are rejected by `Validation.IsValidName` (protocol allows `[A-Za-z0-9_-]{1,16}`); initial test names were shortened.
- `tools/verify-repo.sh` caught `System.Text.Json` usage inside `WebSocketLoadTests.cs`, which violates the single-serializer invariant (ADR); replaced with a small hand-written integer scan of `/api/info`, consistent with the hand-written JSON style of `Wire`.
- `Wire.TryDecodePing` accepts type `ping` only; server pongs (`type: "pong"`) are verified by re-typing the message as ping and decoding, since no `TryDecodePong` exists in protocol v1. A future protocol revision could add symmetric pong decoding (not done here: protocol change requires an ADR).

## Blocked items (require humans or missing evidence — not fabricated)
- **BLOCKED — PR merge:** the automation connector refuses CLI-based PR merging by policy. Merging PR #13 into `main` requires a maintainer click in the GitHub UI. Repository consolidation to a single branch cannot complete until that merge happens.
- **BLOCKED — cross-runtime determinism:** replay-hash comparison .NET vs Unity 6.3 IL2CPP requires a licensed Unity runner (GameCI) and real Editor test assemblies.
- **BLOCKED — ingress policy tests (Phase 4):** require real trusted-proxy CIDRs and origin allowlist values; inventing them is forbidden by the roadmap.
- **BLOCKED — mobile/perf/device gates (Phase 6):** require Unity license, physical devices, and profiling.
- **NOT RUN — Unity EditMode/PlayMode:** same Unity license dependency; the .NET result does not imply Unity validation.

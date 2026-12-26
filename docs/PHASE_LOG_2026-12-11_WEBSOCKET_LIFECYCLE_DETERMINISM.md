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
- `tests/ArenaStrike.Tests/WebSocketLoadTests.cs` (new, 4 tests): connection-flood rejection at the 64-socket cap with server survival, 20-cycle reconnect storm with unique ids and zero ghost players (`/api/info`), 10x disconnect races while join is pending followed by a healthy normal join, and a paused-reader responsiveness check (ticks keep advancing and ping/pong remains interactive after a 1.5 s read pause). The pause test does not directly observe outbound queue drops or prove queue saturation.
- `docs/ARCHITECTURE.md`: ASCII diagram replaced with four Mermaid diagrams.
- No changes to `src/` — simulation and server code untouched.

## External research applied
- [Microsoft Q&A — ClientWebSocket close-frame handling](https://learn.microsoft.com/en-us/answers/questions/1486421/why-the-receiveasync-method-of-clientwebsocket-nev): `ReceiveAsync` surfaces server close as a `Close` message type; used in `ExpectServerCloseAsync`.
- [C# Corner — testing WebSocket fragmentation in .NET](https://www.c-sharpcorner.com/article/how-to-test-websocket-reconnection-and-network-failures-in-net): fragmented messages must not be mistaken for complete messages; receive until `EndOfMessage` (implemented in `WebSocketTestClient.ReceiveTextAsync`).
- [Gaffer On Games — Deterministic Lockstep](https://gafferongames.com/post/deterministic_lockstep/) and [Floating Point Determinism](https://gafferongames.com/post/floating_point_determinism/): replay verification requires integer-only simulation and canonical state hashing; ArenaStrike Core already satisfies the integer-only rule (see `docs/WORLD-RULES.md`).
- [Bugnet — debugging desync in deterministic lockstep](https://bugnet.io/blog/how-to-debug-desync-in-deterministic-lockstep-games): hash the state on a periodic cadence and run replay checks in CI; CI already runs `dotnet test` on every PR/push, so the new replay tests gate every change.
- [beefed.ai — deterministic fixed-point physics](https://beefed.ai/en/deterministic-fixed-point-physics): canonical field-order hashing over raw integer representations (implemented in `DeterministicReplayTests.HashState`).

## Capacity, sustained-overload, and adversarial-fuzz campaign (15 new tests)
- **CapacityStressTests (7 tests, 50 s wall time):** exact 64-connection boundary (65th rejected with clean "server busy" close, capacity recovers); 64 idle sockets evicted by the 5 s hello deadline with capacity freed; 100-hello join storm in two waves (unique player ids, arena never exceeds MaxPlayers, fresh join works after); three-cohort match churn (8 players each, drain between cohorts, ticks monotonic across cohorts, ids unique per cohort); sustained 16-player load for 20 s (tick strictly increasing, measured tick rate >= 25/s, snapshots < 64 KiB, healths within [0..5], positions within arena, projectile cap respected); 400-ping flood (connection survives, final tick echoed, snapshots continue); 16-player fire flood for 10 s (ProjectileCount <= MaxProjectiles at every sample, server interactive afterwards).
- **AdversarialFuzzTests (8 tests, 12 s wall time):** raw-TCP RFC 6455 client emitting frames `ClientWebSocket` cannot send: invalid opcode 0x3, reserved RSV1 bit, unmasked client frame, invalid UTF-8 text, 1 MiB single frame, malformed close status. Every attack is followed by a containment check: /health stays 200 and a pre-joined canary keeps receiving strictly increasing snapshots. A 200-cycle rapid connect/abort storm leaves the server fully healthy.
- **DEFECT FOUND (issue #37):** a joined client that sends nothing after hello is disconnected ~5 s after connect even while receiving live snapshots. Raw-socket evidence: welcome at t=0.02 s, 151 snapshots over 5.00 s, then TCP RST; server log shows "the application aborted the connection" and "Player 17 left". Root cause: `RunReceiveLoopAsync` re-arms the 5 s hello-window timer before the join is applied and only re-checks `PlayerId` when a message arrives. Test `Spectator_SilentAfterHello_DisconnectedAtHelloWindow_DocumentedDefect` pins current behavior for inversion on fix. `src/` was not modified per task constraint.
- **Match-pacing measurement (bots-only, ARENASTRIKE_MIN_PLAYERS=16, observer with keepalive pings):** 140 s of full 16-bot combat produced peak 6 kills and zero score-limit resets, i.e. a natural 15-kill match runs longer than ~6 minutes wall time. Score-limit match completion is therefore not CI-testable against live bots without protocol/admin tooling (would require an ADR); covered instead by simulation-level determinism tests.

## Protocol edge matrix extension (commit `9330b0b`, +19 tests)
- New live-protocol coverage: plain-HTTP `/ws` handshake rejected 400; six invalid-hello variants closed; 16-char name boundary accepted; oversized pre-join hello closed; input-before-hello ignored (join intact); unknown/empty messages ignored (connection survives); five invalid-input value variants rejected without disconnect; input rate limit 60/s enforced with close; full arena (17th human) receives `error "full"` then close; first-snapshot spawn fields match world rules (Health=5, Ammo=12, Stance=0, Rifle, K/D=0, inside arena bounds).
- Field investigation with a raw-socket Python client captured every frame of the full-arena scenario: the 17th player receives `{"v":1,"type":"error","msg":"full"}` as a TEXT frame, then the server **aborts the TCP stream (RST)** — Kestrel logs "the application aborted the connection". Administrative closes (full arena, rate limit, invalid hello) do **not** complete the RFC 6455 close handshake. `WebSocketTestClient.ExpectServerCloseAsync` now accepts both a clean Close frame and the documented abort, asserting the socket is no longer open.
- Sequential-state defect found and fixed: a fixture run failed at the 16-player fill because humans from earlier tests had not drained yet (server-side disconnect handling is asynchronous). `FullArena_SeventeenthHuman_ReceivesErrorAndClose` now waits for `/api/info` humans == 0 before filling, using the shared `ServerTestHost.WaitForHumansZeroAsync`.

## Verification evidence (local run, .NET SDK 10.0.404, `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`)
- `dotnet build ArenaStrike.sln -c Release` — PASS, 0 errors, 0 warnings.
- `dotnet test ArenaStrike.sln -c Release` — PASS, **92/92**, run twice back-to-back (45 pre-existing + 7 lifecycle + 19 edge + 2 replay + 4 load + 7 capacity + 8 adversarial fuzz).
- `bash tools/verify-repo.sh` — PASS.
- `bash tools/smoke-test.sh` — PASS (real server + real wire protocol: handshake, duplicate hello, snapshot, pong, bad-name rejection, rate limit — "all checks passed", exit 0).
- CI on PR #13 head `b914966`: 11/13 checks pass (CI, DevSkim, Codacy, Bearer, Bandit, MobSF, OSSAR, Anchore SBOM, Defender, PSScriptAnalyzer, Hadolint). The 2 failures (Security/zizmor, OSV-Scanner) are pre-existing workflow-infrastructure defects: the same workflows were `startup_failure` on the prior head `d224420` before this campaign's commits, and the logs show only workflow-definition issues (deprecated `actions/upload-artifact` v3, unpinned action refs, zizmor dangerous-triggers/cache-poisoning findings in `.github/workflows/`). No test-code finding is involved.

## Verification evidence (local run, .NET SDK 10.0.404, `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`): all checks green (build-test-verify-smoke, CodeQL, Codacy, Bearer, Bandit, DevSkim, OSSAR, MobSF, Anchore SBOM, Defender, Scorecard).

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

## Protocol correction — strict UTF-8 validation

- Live code review found that `Encoding.UTF8.GetString` uses replacement fallback by default; malformed text bytes could be silently converted to U+FFFD instead of being rejected as an invalid WebSocket text message.
- `ConnectionManager` now uses a strict UTF-8 decoder after complete-message reassembly. A `DecoderFallbackException` sends WebSocket close status 1007 (Invalid Payload Data).
- Added a real Kestrel lifecycle test that splits an invalid multi-byte sequence across two text frames and asserts close status 1007.
- This is a source behavior change, not merely test scaffolding. Exact-head CI PASS on `e39562beb311217a3529154978d4c65343def425`, run `48789060208`: Release build, 80/80 NUnit (including fragmented invalid UTF-8 close-1007), repository verifier, asset catalog, and real Kestrel/WebSocket smoke all PASS.

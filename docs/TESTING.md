# Testing

Three layers, all required. A PR must be green on all three.

## 1. Unit tests (Core)

```bash
dotnet test ArenaStrike.sln -c Release
```

What they cover (in `tests/ArenaStrike.Tests/`):

- `SimulationTests` - spawn, move, clamp, fire cooldown, projectile hit, death/respawn, determinism (same inputs = same snapshot JSON), remove player.
- `WireTests` - input/hello/welcome/snapshot round-trip, malformed input rejected, malformed snapshot rejected without corrupting state.
- `ValidationAndPredictionTests` - name rules, tick plausibility, prediction replay matches direct simulation, reconcile corrects divergence.
- `BotBrainTests` - bot evasion, lane alignment/firing, determinism, diagonal fairness, obstacle line-of-sight and steering.
- `MultiAgentTests` / `CapabilityStressTests` - 16-agent soak (500/1000 ticks) with bounds and determinism assertions.
- `WorldRulesTests` - config-level world laws (obstacle bounds, stance speed/hitbox trade-offs).

Determinism test is the most important: `Run()` twice must produce byte-identical snapshot JSON. If it fails, the simulation has hidden state (RNG, wall clock, dictionary order, non-integer arithmetic).

## 2. Repo invariants (`verify-repo.sh`)

```bash
bash tools/verify-repo.sh
```

Checks, all in one script (see `tools/verify-repo.sh` for the exact greps):

- No `pull_request_target`, no `ubuntu-latest` in workflows.
- Every `uses:` line in the ArenaStrike-owned (`arenastrike-*.yml`) workflows
  is SHA-pinned with a version comment. Third-party scanner workflows are
  tracked separately for pinning/permissions remediation.
- No second networking stack in executable C# code (comments are ignored).
- No second JSON stack in executable C# code (Wire.cs is the only serializer).
- No `float` / `double` / `Random` / `DateTime` / `Guid.NewGuid` in executable Core code.
- No secrets-shaped strings.
- Single decision file, no legacy docs.

## 3. Smoke test (real server + real wire protocol)

```bash
bash tools/smoke-test.sh
# Or directly: python3 tools/smoke-test.py (server must already be running)
```

What it does:

1. `GET /health` -> 200, `GET /api/info` -> protocol 1.
2. WebSocket handshake to `/ws`, send `hello`, expect `welcome` with an id.
3. Send `input`, expect a `snap` within 5 s.
4. Send `ping`, expect `pong` with the same tick.

The script additionally verifies: unjoined sockets receive no snapshots, a
pending-join disconnect leaves no ghost player, duplicate `hello` creates
exactly one player, invalid names close the connection, and input flooding
beyond 60/sec closes the connection.

This catches wiring bugs unit tests cannot (port, handshake, broadcast, welcome-before-snapshot ordering).

## Unity EditMode test

In `UnityClient/Assets/Tests/EditMode/ClientPredictionTests.cs`:

- Prediction replay matches direct simulation, using the exact same `PredictionBuffer` as the server tests.
- If this fails, the Core DLL in `Assets/Plugins/` is stale. Rebuild it: `bash tools/build-core-dll.sh`.

## Before you push

```bash
dotnet test ArenaStrike.sln -c Release
bash tools/verify-repo.sh
bash tools/smoke-test.sh
```

If any of these fail, the PR will fail. Fix it locally first.

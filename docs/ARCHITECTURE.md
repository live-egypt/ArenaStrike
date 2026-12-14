# Architecture

## The one rule

**The server is authoritative. The client sends intent, never results.**

The client sends `input` (move x/y, fire). The server runs `Simulation.Step`
and broadcasts `snap`. The client predicts locally for feel, then reconciles
against the snapshot. A modified client cannot change health, kills, speed,
or position beyond what the server's simulation produces from its inputs.

## Components

### Core (`src/ArenaStrike.Core`) - the shared simulation

- `GameState` - the whole world. Plain arrays, no dictionaries, no heap
  surprises. `CopyFrom` for prediction and tests.
- `Simulation` - the only place outcomes are decided. Deterministic:
  same state + same inputs + same call order = same next state.
  No RNG, no wall clock, no non-integer arithmetic.
  Spawn positions are a pure function of `(playerId, tick, attempt)`, so
  prediction replay reproduces respawns without the server's RNG state.
- `Wire` - protocol v1 encoder/decoder. Hand-written JSON, fixed field
  order, integers only. The only JSON implementation in the repo.
- `Validation` - every client-supplied value is checked here before it
  can affect the simulation (names, inputs, tick plausibility).
- `Prediction` - `PredictionBuffer`: reset to snapshot, replay local inputs
  newer than the snapshot. Shared by server tests and the Unity client.
- `GameConfig` - every gameplay constant in one place. Integers only.

Core targets `netstandard2.0` + C# 9 so the **same source** compiles under
Unity 6.3 (which compiles C# 9) and under .NET 10. Core has **zero**
NuGet dependencies, **zero** `UnityEngine`, **zero** ASP.NET.

### Server (`src/ArenaStrike.Server`) - thin WebSocket host

- `Program.cs` - Kestrel on `:8080`, `/health`, `/api/info`, `/ws`.
  No TLS in the app: TLS terminates at the reverse proxy (see RUNBOOK).
- `GameHost` - the authoritative loop. **One thread owns `GameState`.**
  Socket threads never touch it: they enqueue joins/leaves/inputs into
  bounded channels. The tick thread drains them, steps once at 30 Hz
  (`PeriodicTimer`, 33.333 ms), broadcasts one snapshot.
  If a tick runs long, the next tick still fires on schedule; the sim
  advances exactly one step per timer fire (no wall-clock debt).
- `ConnectionManager` - accepts at most 64 concurrent sockets, enforces
  per-connection rules (first message must be `hello`, one join per socket,
  max message size, 60 inputs/sec limit), and forwards valid messages to
  `GameHost`. Unjoined sockets do not receive snapshots. Never touches `GameState`.
- `Connection` - one socket. Outbound is a bounded channel (capacity 4,
  DropOldest): a slow client drops snapshots instead of stalling the tick
  loop. The `welcome` message is stored separately so it is never dropped
  by snapshot backpressure.

Concurrency model, in one sentence: **one writer (tick thread), many
readers via snapshots, no locks around the simulation.**

### Client (`UnityClient/`) - thin renderer + input

- `UnityWebSocketClient` - `ClientWebSocket` transport only. Background
  receive/send tasks push complete text frames into `ConcurrentQueue`s.
  The Unity main thread drains them in `Update`. Never touches Unity
  objects from a background task.
- `ClientBootstrap` - drains messages, advances the client tick at 30 Hz
  (accumulator), sends input, applies prediction for the local player,
  interpolates other players between the last two snapshots (100 ms behind
  newest, so motion is smooth at 30 Hz updates).
- `InputCollector` - legacy `Input` API (no Input System package).
  W/A/S/D or arrows + Space.
- `PlayerView` - pure presentation. Centimetres -> metres is the only
  conversion here (`pos / 100f`).

## Data flow (one tick)

```
Client: Collect input (tick N) -> Enqueue Wire.EncodeInput
  -> WebSocket -> Server ConnectionManager (validate, rate-limit)
  -> GameHost channel -> Tick thread: DrainInputs (latest wins per player)
  -> Simulation.Step(state, inputs) -> Wire.EncodeSnapshot(state)
  -> Broadcast to all Connections (bounded channel, DropOldest)
  -> Client: DrainIncoming -> PredictionBuffer.Reset(snapshot) + Replay
  -> Render: local = predicted, others = interpolated
```

## Why integers? Why 30 Hz? Why no engine?

- **Integers** make the simulation bit-identical across Mono/IL2CPP and
  .NET 10. Floating point differs by runtime, JIT, and CPU. A desync is
  a bug you cannot reproduce. Integers are a bug you can.
- **30 Hz** is enough for an arena game at this scale, and it keeps the
  snapshot small (one snapshot per tick, ~1 KB at 16 players).
- **No engine** (Mirror / FishNet / NGO / Photon) because the game needs
  one WebSocket endpoint, one tick loop, and one JSON protocol. An engine
  would add a second tick loop, a second serialiser, a second authority
  model, and a second set of version pins. See DECISIONS.md ADR-003.

## What is NOT here (deliberately)

- No database, no cache, no persistence. v1 state is in-memory.
  A restart clears the arena. See ROADMAP.md.
- No accounts / auth. `hello` carries a display name only, validated to
  `[A-Za-z0-9_-]{1,16}`. See SECURITY.md for the threat model.
- No matchmaking / rooms. One arena per server instance.
- No TLS in the app. The reverse proxy terminates TLS. See RUNBOOK.md.

## Diagrams

### System context (one authority, one tick owner, one serializer)

```mermaid
flowchart LR
    subgraph Client["UnityClient (untrusted)"]
        INP["Input capture + local prediction"]
    end
    subgraph Server["ArenaStrike.Server (authoritative)"]
        CM["ConnectionManager<br/>validate - rate limit - 64 sockets max"]
        GH["GameHost<br/>tick loop at 30 Hz"]
        SIM["Simulation.Step<br/>(ArenaStrike.Core)"]
        GS[("GameState<br/>one writer")]
    end
    INP -- "input JSON (intent only)" --> CM
    CM -- "JoinCommand / InputEnvelope<br/>(bounded channels)" --> GH
    GH --> SIM --> GS
    GH -- "Wire.EncodeSnapshot" --> CM
    CM -- "snap JSON" --> INP
```

### Wire protocol v1 (client lifecycle)

```mermaid
sequenceDiagram
    participant C as Client
    participant CM as ConnectionManager
    participant GH as GameHost (tick thread)
    C->>CM: WS connect /ws
    C->>CM: hello {v, type, name}
    CM->>GH: JoinCommand (bounded channel)
    GH-->>CM: welcome {id, t}
    CM-->>C: welcome
    Note over CM: unjoined sockets receive no snapshots
    loop every tick (30 Hz)
        C->>CM: input {t, x, y, f, s, l, sp, r, w} (max 60/s)
        CM->>GH: InputEnvelope (bounded channel)
        GH->>GH: DrainJoins - DrainLeaves - DrainInputs - Simulation.Step
        CM-->>C: snap {t, p[], j[], e[]}
    end
    C->>CM: ping {t}
    CM-->>C: pong {t}
    C->>CM: WS close
    CM->>GH: LeaveCommand(playerId)
```

### Authoritative tick loop (one thread owns GameState)

```mermaid
flowchart TD
    A["PeriodicTimer 33.333 ms (30 Hz)"] --> B["DrainJoins<br/>(bots yield slots to humans)"]
    B --> C["DrainLeaves"]
    C --> D["RebalanceBots"]
    D --> E["DrainInputs<br/>(latest per player, tick plausibility)"]
    E --> F["InjectBotInputs (BotBrain)"]
    F --> G["Simulation.Step (integer only)"]
    G --> H["Wire.EncodeSnapshot -> Broadcast"]
    H --> A
```

### CI pipeline (.github/workflows/arenastrike-ci.yml)

```mermaid
flowchart LR
    T["pull_request / push main / weekly cron"] --> CH["checkout (pinned SHA)"]
    CH --> SDK["setup-dotnet 10.0.x"]
    SDK --> B["dotnet build -c Release"]
    B --> TS["dotnet test -c Release<br/>(incl. live-protocol WebSocket tests)"]
    TS --> V["tools/verify-repo.sh"]
    V --> AC["tools/validate-asset-catalog.py"]
    AC --> S["tools/smoke-test.sh<br/>(real server + real wire protocol)"]
```

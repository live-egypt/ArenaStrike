# Engineering and Release Workflow

## Runtime request flow

```mermaid
flowchart TD
    A[Unity client input] --> B[WebSocket connection]
    B --> C[ConnectionManager]
    C --> D{Valid hello / input?}
    D -->|No| E[Reject, drop or close]
    D -->|Yes| F[Bounded command channels]
    F --> G[GameHost 30 Hz tick]
    G --> H[Core Simulation.Step]
    H --> I[Authoritative GameState]
    I --> J[Wire snapshot]
    J --> K[Connected players only]
    K --> L[Unity prediction reconciliation]
    L --> M[Interpolation and rendering]
```

## Change-to-release flow

```mermaid
flowchart TD
    A[Create focused change] --> B[Update tests and docs]
    B --> C[dotnet build + test]
    C --> D[Repository invariant checks]
    D --> E[Live server smoke test]
    E --> F[Unity EditMode tests]
    F --> G{All checks green?}
    G -->|No| H[Fix and rerun]
    H --> C
    G -->|Yes| I[Review and merge to main]
    I --> J[Build immutable container / mobile artifacts]
    J --> K[Security and deployment approval]
    K --> L[Deploy behind TLS proxy]
    L --> M[Health, metrics, logs and rollback readiness]
```

## Ownership boundaries

| Component | Owns | Must not own |
|---|---|---|
| Core | Deterministic rules, state transitions, validation, wire format | Unity APIs, sockets, database, wall-clock timing |
| Server | Socket lifecycle, rate limits, command queues, tick scheduling, authoritative execution | Client rendering or client-side authority |
| Unity client | Input, presentation, prediction, interpolation, connection UX | Final damage, health, score, authoritative position |
| Reverse proxy | TLS/WSS, per-IP limits, request/message limits, ingress policy | Game simulation |
| GitHub Actions | Repeatable build/test/security gates and artifacts | Production secrets beyond explicitly scoped jobs |

## Pull request checklist

- [ ] Change is within the existing architecture and protocol version.
- [ ] Tests cover the behavior changed, including boundary/race behavior where applicable.
- [ ] No secrets, generated Unity `Library/`, build outputs, or local credentials are committed.
- [ ] `dotnet build ArenaStrike.sln -c Release` passes.
- [ ] `dotnet test ArenaStrike.sln -c Release` passes.
- [ ] `bash tools/verify-repo.sh` passes.
- [ ] `bash tools/smoke-test.sh` passes for server/network changes.
- [ ] Unity EditMode tests and platform builds pass for client/build changes.
- [ ] `docs/DECISIONS.md`, `docs/ROADMAP.md`, and operational docs are updated when needed.

## Release checklist

- [ ] Main branch CI and security workflows are green.
- [ ] Release artifacts are traceable to a commit SHA.
- [ ] Container image is deployed by digest, not a mutable tag.
- [ ] Reverse proxy enforces TLS/WSS, per-IP connection limits, and payload limits.
- [ ] Health checks and operational telemetry are visible.
- [ ] Rollback target and responsible operator are known.

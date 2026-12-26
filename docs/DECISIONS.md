# Decisions (ADRs) - the ONLY decision file

**Rule:** If a decision is not here, it has not been made. Do not create
`docs/adr/`, `docs/decisions/`, or a second decision document. Add a new
ADR to this file, with the next number, in the same format.

Each ADR: Context, Decision, Consequences, and what would change it.
A decision without "what would change it" is a guess, not a decision.

---

## ADR-001: One branch, `main` only

- **Context:** Multi-branch repos (develop / feature / hotfix) drift, duplicate
  work, and make "which branch is truth?" a real question.
- **Decision:** `main` is the only branch. Every change lands on `main`
  via pull request + CI (build, test, verify, smoke). No `develop`,
  no `feature/*`, no `hotfix/*`, no release branches.
- **Consequences:** `main` must always be green and deployable. CI is the
  gate, not a branch. Reverts are new PRs, not force-pushes.
- **What would change it:** A second deployment target that must ship a
  different version than `main` at the same time (e.g. a stable LTS line
  with its own support window). That does not exist in v1.

## ADR-002: Core is netstandard2.0 + C# 9, zero dependencies

- **Context:** Unity 6.3 compiles C# 9. The server runs .NET 10 (C# 14).
  A shared simulation must compile under both, or there are two simulations.
- **Decision:** `src/ArenaStrike.Core` targets `netstandard2.0`, `LangVersion 9.0`,
  `Nullable disable`, `ImplicitUsings disable`, zero NuGet packages.
  Server and Tests use `net10.0` + latest C#. Unity consumes Core as a
  DLL built from this source (see `tools/build-core-dll.*`), never as a
  copied source folder.
- **Consequences:** No `record`, no `init`, no file-scoped namespaces, no
  `required`, no `System.Text.Json`, no `Span<T>`-only APIs in Core.
  If a Core file uses C# 10+ syntax, Unity will fail to compile it - CI
  does not catch this (CI builds .NET only). The Unity EditMode test
  (`Assets/Tests/EditMode/ClientPredictionTests.cs`) is the guard.
- **What would change it:** Unity shipping C# 12+ as its scripting
  language (Unity 7+). Then bump Core to match Unity, not to match .NET.

## ADR-003: No multiplayer engine (no Mirror / FishNet / NGO / Photon)

- **Context:** The game needs one WebSocket endpoint, one tick loop, one
  JSON protocol, and one authority model. An engine brings a second tick
  loop, a second serialiser, a second authority model, and a second set
  of version pins.
- **Decision:** `System.Net.WebSockets` on both ends. Server: ASP.NET Core
  WebSocket. Client: `ClientWebSocket`. No engine, no transport library.
- **Consequences:** We own ~150 lines of socket code (see `Connection.cs`,
  `ConnectionManager.cs`, `UnityWebSocketClient.cs`). That code is the
  whole networking surface, and it is covered by the smoke test.
- **What would change it:** A feature that needs NAT punch-through,
  relay, or lobby/matchmaking at scale. Then evaluate a relay (not an
  engine) first, and only add an engine if the relay cannot carry the
  protocol.

## ADR-004: Hand-written JSON in Core/Wire.cs, no JSON library

- **Context:** Unity (Mono/IL2CPP, .NET Standard 2.1) and .NET 10 do not ship
  the same JSON stack. A shared serialiser is a version-contradiction
  waiting to happen.
- **Decision:** `Core/Wire.cs` is the only JSON implementation. Hand-written
  encoder (fixed field order) + manual scanner (key search). No
  `System.Text.Json`, no Newtonsoft, no `JsonUtility` in code.
- **Consequences:** The protocol is small (7 message types) and the
  encoder/decoder is ~200 lines. Adding a message type means editing
  `Wire.cs` + `PROTOCOL.md` + tests, not adding a package.
- **What would change it:** The protocol growing past ~20 message types or
  needing nested structures. Then pick one JSON library that compiles
  under both Unity and .NET 10, and pin it in `Directory.Packages.props`.

## ADR-005: Integer-only simulation (no floating point)

- **Context:** Floating point differs by runtime, JIT, and CPU. A desync
  between Unity and .NET is a bug you cannot reproduce.
- **Decision:** Centimetres + ticks, integers only, in Core. No
  non-integer arithmetic, no RNG with hidden state, no wall clock in
  `Simulation`. Spawn positions are a pure function of `(playerId, tick, attempt)`.
- **Consequences:** All gameplay math is integer (see `Vec2.SegmentPointDistanceSquared`
  for swept collision). The Unity client converts cm -> m only for rendering.
- **What would change it:** A gameplay feature that cannot be expressed
  in integers (e.g. continuous physics with rotation). Then use
  fixed-point (scaled integers), not floating point.

## ADR-006: Server-authoritative, client predicts locally

- **Context:** A client that decides outcomes can be modified to cheat.
  A client that waits for the server feels laggy.
- **Decision:** The server decides everything. The client predicts only
  its own movement (via `PredictionBuffer`), then reconciles against
  snapshots. Other players are interpolated, never predicted.
- **Consequences:** Prediction is one player, one buffer, ~60 lines.
  No full rollback netcode, no input buffering for other players.
- **What would change it:** Latency above ~150 ms becoming the common case
  (then add interpolation delay tuning, not full rollback).

## ADR-007: Single in-memory instance, no persistence in v1

- **Context:** Persistence (database, accounts, sessions) is the largest
  source of security, migration, and operational risk in a multiplayer game.
- **Decision:** v1 state is in-memory, per process. A restart clears the
  arena. No database, no cache, no accounts, no sessions.
- **Consequences:** The server is trivially deployable (one container,
  one port, no dependencies). Horizontal scaling is out of scope for v1:
  two instances are two separate arenas.
- **What would change it:** A feature that needs data to survive a restart
  (accounts, leaderboards, cosmetics). See ROADMAP.md for the order.

## ADR-008: TLS terminates at the reverse proxy, not in the app

- **Context:** TLS in the app means certificate management in the app,
  secret files in the container, and a second TLS implementation to patch.
- **Decision:** The server listens on plain HTTP `:8080`. A reverse proxy
  (Caddy / Nginx / cloud LB) terminates TLS and forwards to `:8080`.
  The container never holds a private key.
- **Consequences:** Local dev is plain `ws://`. Production is `wss://`
  at the proxy, `ws://` behind it. The client `serverUrl` is the only
  thing that changes.
- **What would change it:** A deployment with no reverse proxy (e.g. a
  bare VM). Then add TLS via the proxy anyway - never by adding
  certificate handling to the app.

## ADR-009: Chiseled runtime, non-root, no HEALTHCHECK in the image

- **Context:** A full OS image has a shell, a package manager, and tools
  an attacker can use. A root process can write to the image.
- **Decision:** Runtime is `aspnet:10.0-noble-chiseled` (no shell, no
  package manager), `USER app` (UID 1654), read-only filesystem in
  Compose. No `HEALTHCHECK` in the Dockerfile: chiseled has no shell or
  curl. Orchestrators probe `GET /health` from outside the container.
- **Consequences:** `docker exec` into the container does not work
  (there is no shell). Debugging is via logs (`stdout`) and `/health` +
  `/api/info` from outside.
- **What would change it:** A debugging workflow that requires a shell
  in production. Then use an ephemeral debug container, not a shell in
  the production image.

## ADR-010: CI is the gate (build + test + verify + smoke)

- **Context:** A green `main` is the only release gate (ADR-001). CI must
  test what ships: the real server + the real wire protocol, not a fake.
- **Decision:** CI runs `dotnet build`, `dotnet test`, `tools/verify-repo.sh`
  (pins, forbidden libs, no secrets patterns, single decision file), and
  `tools/smoke-test.sh` (real server + real WebSocket handshake + real
  `hello`/`input`/`snap`/`ping`/`pong`). Security workflow runs gitleaks
  + zizmor. All actions are SHA-pinned with version comments.
- **Consequences:** CI is slower than a unit-test-only pipeline (it boots
  a server). That is the point: it catches wiring bugs unit tests cannot.
  The NUnit project may reference `ArenaStrike.Server` to unit-test pure,
  transport-independent server policies (for example ingress admission and
  forwarded-header parsing). This is a project reference, not a new external
  package or a fake HTTP/WebSocket host. Socket, handshake, and wire behavior
  remain verified by the real-server smoke test; do not add TestHost solely
  to simulate the transport boundary.
- **What would change it:** CI time becoming the bottleneck (then split
  smoke-test into its own job, but keep it as a required gate).

---

## ADR-011: Mobile build targets (Android 12+ APK & iOS 15.0+ Xcode export)

- **Context:** The project now ships a mobile-capable Unity client (`InputCollector` touch support, `ProceduralAudio`, `Offline AI Trial`, and `MobileBuild.cs`) built via GitHub Actions (`unity-mobile.yml`).
- **Decision:** Android builds target minimum API 31 (Android 12), `IL2CPP`, and `ARM64` with `usesCleartextTraffic="false"` in production. iOS exports an `IL2CPP` Xcode project targeting iOS `15.0+`. CI version codes bind to `GITHUB_RUN_NUMBER`.
- **Consequences:** The pinned Buildalon v3 activation path uses `UNITY_EMAIL` and `UNITY_PASSWORD`; it does not consume `UNITY_LICENSE` (that secret belonged to the previous GameCI path). The Unity Editor job is eligible on same-repository PRs and main push/schedule; fork PRs are skipped. Android and iOS export jobs run only after Editor tests succeed and only on an explicit `workflow_dispatch` from `main`. To avoid user-controlled build parameters, the dispatch has no inputs and intentionally runs both platform exports. Jobs declare the `unity-ci` environment, but a repository maintainer must still configure required reviewers/deployment restrictions and move credentials out of repository-level secrets; a YAML declaration alone is not a protection rule.
- **What would change it:** Moving to a self-hosted Unity Licensing Server or dropping mobile targets.

## ADR-012: Deterministic integer-only multi-agent AI (`BotBrain.cs`)

- **Context:** Mobile and solo testers need immediate arena opponents and automated stress testing without requiring external players.
- **Decision:** `BotBrain.cs` lives in `ArenaStrike.Core`, uses integer-only math (`int`/`long`), implements 3 tactical roles (`Aggressor`, `Flanker`, `Guardian`), and emits standard `InputCommand`s processed identically to human inputs.
- **Consequences:** Bot behavior is 100% deterministic across `.NET 10` and `Unity IL2CPP`, enabling both Offline AI Trial mode on mobile and deterministic NUnit stress tests.
- **What would change it:** Introducing non-deterministic ML inference or server-only navmesh pathfinding outside Core.

## ADR-013: Temporary migration branches only during the source import

- **Context:** ADR-001 defines `main` as the sole long-term integration branch, while the Phase 2 source import and the DXF workflow were prepared on two temporary branches (`import/phase2-source` and `automation/dxf-acis-manifold-verifier`). The mismatch makes the repository policy ambiguous.
- **Decision:** ADR-001 remains the permanent branch policy. The already-open PR #3 and PR #4 are explicit, time-limited migration exceptions only. They must target `main`, remain separate review units, and must not be merged without passing their own required checks and explicit maintainer approval. No new long-lived development branches are permitted. After these migration PRs are resolved, new work is submitted as short-lived PRs targeting `main`; the branch is deleted after merge or closure.
- **Consequences:** The repository can finish the current import without normalizing permanent feature branches. The exception does not authorize direct pushes to `main`, force-pushes, auto-merge, or release publication. PR #3 and PR #4 remain independent; a CAD workflow does not become a dependency of game CI.
- **What would change it:** A documented second supported deployment line with an independent release cadence, approved by the maintainer and recorded as a new ADR.

---

## ADR-014: Optional manual DXF / ACIS manifold verification (CI only)

- **Context:** ArenaStrike may receive CAD-authored geometry, but the repository currently has no canonical DXF/SAT/SAB asset or approved conversion pipeline. A CAD parser must not become a runtime or gameplay dependency.
- **Decision:** Keep the DXF ACIS manifold verifier as a separate, manually dispatched GitHub Actions workflow. Pin Inception-Engine-Systems/dxf-acis to commit 89e2aef4393a98691719ade57726f18026d3134c (v0.1.0). The workflow accepts a repository-relative DXF/SAT/SAB path, optionally includes BLOCKS, and uploads the JSON report. It is not a dependency of .NET CI, Unity CI, the game server, or the client.
- **Provenance:** The upstream project declares LGPL-2.1-or-later. The action is referenced as an external CI action; no parser source is copied into ArenaStrike and no LGPL code is linked into the game binaries. Re-check the exact upstream license and commit before upgrading the action.
- **Consequences:** Geometry acceptance remains blocked until a representative, licensed CAD fixture is committed and the action's manifold/unsupported-entity behavior is reviewed by a CAD/geometry specialist. A passing manifold report does not prove collision suitability, gameplay fairness, navmesh quality, polygon budget, or mobile rendering performance.
- **What would change it:** A production CAD content pipeline with approved source assets, deterministic geometry conversion, collision simplification, provenance/rights review, and map-build tests. Only then should CAD processing become part of an asset validation pipeline; it must still remain outside ArenaStrike.Core.

## ADR-015: Developer-side integrations are isolated from the game runtime

- **Context:** ArenaStrike development can benefit from GitHub, ChatGPT-connected apps, design/research tools, asset-authoring tools, and CI/security services. Treating every available integration as a game dependency would expand attack surface, licensing obligations, build size, privacy exposure, and operational coupling. ChatGPT tools are not automatically available inside shipped Android/iOS/Desktop clients.
- **Decision:** Maintain the integration inventory and admission policy in `docs/INTEGRATIONS.md`. ChatGPT-connected apps and developer tools are used only in authorized development workflows outside the gameplay hot path. `ArenaStrike.Core` remains dependency-free and deterministic; `ArenaStrike.Server` remains the sole gameplay authority; `UnityClient` receives no ChatGPT or third-party service credentials. No new Unity package, runtime SDK, backend service, database, networking framework, serializer, or production hosting integration is admitted by this ADR. Each such runtime/service integration requires its own evidence-backed ADR, privacy/security review, tests, rollback plan, and explicit human approval.
- **Consequences:** The team can use connected ChatGPT capabilities for repository inspection, research, design, documentation, and bounded PR work without coupling the game binary or server to those providers. Provider access remains conditional on the user's actual account connection and granted scopes. Existing integrations must be audited for coverage, permissions, action pinning, license, and real CI results; mere workflow presence is not a passing check.
- **What would change it:** A concrete shipped-game requirement that cannot be met by the existing platform/runtime, with a documented threat model, data-flow/privacy assessment, supported-platform evidence, measured performance impact, cost/availability plan, specialist review, and maintainer approval. Any proposed in-game AI or external service must be server-side and must never gain authority over deterministic gameplay outcomes.


## ADR-016: Unity built-in module packages in the client manifest

- **Context:** Commit `4625e41` added `com.unity.modules.imgui`, `com.unity.modules.physics`, and `com.unity.modules.particlesystem` (all `1.0.0`) to `UnityClient/Packages/manifest.json`, next to the existing `com.unity.modules.audio`. These are Unity built-in (bundled) module packages, not external registry assets. The Policy Gate requires any dependency-manifest change to be accompanied by a `docs/DECISIONS.md` entry; this commit merged without one, leaving main's Policy Gate red.
- **Decision:** Adopt the three built-in module packages at their stock `1.0.0` versions. They ship with the Unity 6.3 editor and carry no third-party license, registry, or version-pinning obligations beyond the editor version itself. No third-party runtime SDK is admitted; ADR-015's admission policy is unchanged. The server and `ArenaStrike.Core` are unaffected.
- **Consequences:** The Unity client can use IMGUI debug overlays, physics queries, and particle effects. `manifest.json` stays a small, auditable allowlist of built-in modules only. Future additions of external (registry) packages still require their own evidence-backed ADR per ADR-015.
- **What would change it:** Any external package, asset-store dependency, or version-pinned registry requirement for the client; or a decision to strip the client back to zero module packages for a minimal build.

## ADR-017: Unity Test Framework for Editor test assemblies

- **Context:** The exact Unity Editor log from workflow run `49869690647` shows `CS0246` for `NUnit` and `UnityTest` in both test assemblies. The project manifest did not declare `com.unity.test-framework`, so the test runner and its NUnit dependency were not resolved. The tests are development-time validation, not gameplay functionality.
- **Decision:** Add `com.unity.test-framework` version `1.4.6` to `UnityClient/Packages/manifest.json`. Use the package's transitive `com.unity.ext.nunit` dependency and explicitly reference `UnityEngine.TestRunner`, `UnityEditor.TestRunner` (EditMode only), and `nunit.framework.dll` from the test assembly definitions. Keep `ArenaStrike.Core.dll` as a precompiled reference only in the test assemblies that consume its types. Do not add NUnit NuGet packages or any test framework to `ArenaStrike.Core` or the server.
- **Consequences:** EditMode and PlayMode tests compile against the same pinned Unity Test Framework package; the test framework remains editor/test infrastructure and does not grant client code authority or add a runtime networking/service dependency. CI must verify package resolution, assembly compilation, and non-empty passing test results before this change is accepted.
- **What would change it:** A Unity Editor upgrade that requires a different compatible Test Framework version, or removal/replacement of the Unity EditMode/PlayMode test suites after equivalent automated coverage is established.


---

## ADR-018: Server ingress budgets and connection lifecycle stay in ArenaStrike.Server

- **Context:** The ingress hardening work initially placed the per-connection input rate budget and the five-second WebSocket drain-close fallback in `ArenaStrike.Core.GameConfig`. These are server abuse-control and transport-lifecycle settings, not deterministic gameplay rules or shared wire schema. A further disconnect race allowed `TryAssignPlayerId` to succeed after drain-close had begun.
- **Decision:** Keep frame/input/ping rate budgets and drain-close timeout in `ArenaStrike.Server`. `Connection.RequestDrainClose` and `Connection.TryAssignPlayerId` serialize through the lifecycle lock; once graceful drain-close begins, the connection cannot be assigned a player slot. `ArenaStrike.Core` remains limited to deterministic simulation, game rules, validation and protocol constants.
- **Consequences:** Moving the settings does not change the 120 data-frame/sec, 60 input/sec, 10 JSON-ping/sec budgets or the five-second fallback. It removes server transport policy from the shared deterministic Core assembly and closes the pending-join/drain-close race. No wire message or gameplay rule changes.
- **What would change it:** A future versioned protocol contract that requires clients and servers to share an input-rate value; that must be separately justified and must not move transport timeout settings into Core.


---

## ADR-019: Bounded active-player input slots and deterministic input ordering

- **Context:** PlayerIds increase monotonically across reconnects while the number of concurrent players is bounded by MaxPlayers. The previous GameHost keyed latest inputs by lifetime PlayerId in a Dictionary and enumerated that collection for each simulation tick. This couples storage to lifetime IDs and makes authoritative input order depend on collection iteration behavior.
- **Decision:** ArenaStrike.Server owns a bounded PlayerInputSlots mapper with exactly MaxPlayers active slots. It maps monotonic PlayerIds to reusable slots, stores only the latest input per active player, and collects inputs in ascending PlayerId order. GameHost's single simulation thread owns assignment, release, input updates and collection; Simulation.Step receives the resulting arrays and count.
- **Consequences:** Memory remains bounded by MaxPlayers, lifetime PlayerIds may exceed MaxPlayers safely, and the authoritative tick receives a stable input order. No Core gameplay rule, wire message, tick rate or dependency changes. NUnit tests cover high IDs, slot release/reuse, latest-input semantics and reversed input ordering; the real-server smoke exercises a high PlayerId through an authoritative movement update.
- **What would change it:** A measured requirement for more concurrent players or a different input scheduling model. Any replacement must retain bounded storage and an explicitly deterministic order, and must remain owned by the single GameHost simulation thread.

---

## ADR-020: Temporary stacked integration branch for CI convergence

- **Context:** The current ingress work (PR #17), Unity/CI baseline (PR #75), and player-slot work (PRs #46/#52) touch overlapping server, test and workflow files. PR #75 itself is based on an older main ancestry and diverges from current main.
- **Decision:** The branch integration/ingress-on-unity-ci-20261226 and Draft PR #80 are temporary stacked validation artifacts, not a second source-of-truth branch. PR #80 targets PR #75's integration branch only to validate the combined tree. It must not merge directly into main while the parent baseline remains divergent; after the parent is reconciled, port the unique changes onto a fresh main-based branch or explicitly reconcile the ancestry, then rerun all gates. No auto-merge, direct main update or branch deletion is authorized.
- **Consequences:** The combined ingress/Unity/player-slot source can be tested without rewriting existing PR heads. PRs #17, #46, #52 and #75 remain open until their unique changes and review evidence are reconciled. The temporary branch is removed only after a reviewed merge or explicit closure decision.
- **What would change it:** PR #75's CI/Unity baseline is reconciled with current main and the maintainer approves a final integration plan with exact-head green checks and specialist review.


---

## ADR-021: Strict bounded JSON parsing and atomic snapshot validation in Core

- **Context:** The previous wire parser searched for fields without validating the complete JSON envelope. Malformed trailing data, duplicate known properties, invalid nested values and out-of-range snapshot fields could be accepted or leave partially updated client state. The Core target is netstandard2.0 and must remain compatible with Unity/IL2CPP without adding a JSON dependency.
- **Decision:** Keep a small hand-written JSON grammar parser in ArenaStrike.Core. It accepts a single root object, validates JSON whitespace, strings, escapes, numbers and nested structures with a bounded depth, rejects duplicate known properties and trailing data, and parses integer protocol fields using invariant culture. Optional known fields may use backward-compatible defaults only when absent; if present, they must be unique, integer-encoded and within their field's protocol range. Tick fields are parsed as unsigned 32-bit integers (`0..uint.MaxValue`), while other signed integer fields retain Int32 bounds. Snapshot data is parsed and validated into temporary bounded arrays; the destination GameState is copied only after the entire snapshot is valid. Wire numeric encoding appends invariant ASCII digits directly to StringBuilder so netstandard2.0 does not need per-number temporary strings.
- **Consequences:** No external JSON library, dependency, float-based gameplay field or protocol-version change. Malformed input, duplicate optional fields, wrong-type/out-of-range optional values and invalid snapshots fail closed without partial state mutation. Existing messages that omit optional fields continue to decode using documented defaults. Full-width unsigned ticks are preserved instead of being truncated to Int32. The decoder currently uses temporary arrays and object substrings; its allocation budget and mobile IL2CPP performance still require measurement before competitive launch.
- **What would change it:** A measured need for a maintained parser library or a zero-allocation span parser compatible with both netstandard2.0 and Unity IL2CPP, documented through a separate ADR and cross-runtime tests.

---

## ADR-022: Prediction replay uses a monotonic per-replay tick cursor

- **Context:** PredictionBuffer replays locally buffered inputs after an authoritative snapshot. Comparing each input only with LastAckedTick does not explicitly reject a duplicate tick after the replay cursor has already advanced; Simulation.Step currently rejects stale ticks too, but the replay loop still performs redundant calls and leaves the ordering rule implicit.
- **Decision:** Track nextTick from LastAckedTick + 1. Skip every input with Tick less than nextTick, fill missing ticks with empty inputs, apply the next valid input once, then advance nextTick. Inputs remain ordered by Tick and only the local player is predicted.
- **Consequences:** Duplicate and out-of-order input records are explicitly skipped before entering Simulation.Step. Shared Core behavior remains integer-only and is exercised by .NET tests and Unity's imported Core assembly. No wire format or server authority change.
- **What would change it:** A versioned prediction protocol that supports rollback or multiple inputs per simulation tick; it must define deterministic ordering and add .NET/Unity replay-hash coverage.


---

## ADR-023: Unity mobile exports use a zero-input manual dispatch and scoped environments

- **Context:** Checkov flagged the workflow's boolean `workflow_dispatch` inputs for selecting Android and iOS builds. The inputs controlled only job conditions, not shell commands or build settings, but the policy explicitly requires zero manual inputs. The same workflow also uses Unity credentials for Editor tests and mobile exports, so secret access needs a dedicated Environment boundary.
- **Decision:** Remove all `workflow_dispatch` inputs. A manual dispatch from `main` runs the Editor test job first, then both Android ARM64/IL2CPP APK and unsigned iOS Xcode exports. Automatic PR/push/schedule execution remains validation-only; fork PRs do not receive Unity secrets. Secret-consuming jobs declare `environment: unity-ci`. APIsec, Appknox, Bearer and Crunch42 each declare their own dedicated named Environment. No workflow-level publishing or signing is added.
- **Consequences:** Manual mobile validation is more expensive because both platform jobs run together; a single-platform selection is intentionally unavailable under the zero-input policy. Environment declarations are only code references. The repository owner must create/configure environments, add required reviewers and deployment branch restrictions, move matching secrets from repository-level to environment-level, and remove repository duplicates. Until that settings work is independently verified, secret protection and the strict Security gate remain BLOCKED.
- **What would change it:** A policy-approved design using separate zero-input platform workflows or a reusable validated workflow, provided each retains main-only dispatch, editor-test dependency, artifact validation, and protected environment boundaries.

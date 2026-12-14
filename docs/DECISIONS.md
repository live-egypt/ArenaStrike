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
- **What would change it:** CI time becoming the bottleneck (then split
  smoke-test into its own job, but keep it as a required gate).

---

## ADR-011: Mobile build targets (Android 12+ APK & iOS 15.0+ Xcode export)

- **Context:** The project now ships a mobile-capable Unity client (`InputCollector` touch support, `ProceduralAudio`, `Offline AI Trial`, and `MobileBuild.cs`) built via GitHub Actions (`unity-mobile.yml`).
- **Decision:** Android builds target minimum API 31 (Android 12), `IL2CPP`, and `ARM64` with `usesCleartextTraffic="false"` in production. iOS exports an `IL2CPP` Xcode project targeting iOS `15.0+`. CI version codes bind to `GITHUB_RUN_NUMBER`.
- **Consequences:** `unity-mobile.yml` requires Unity license secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`), guarded so fork pull requests cannot access them.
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

## ADR-016: Optional 8-way aim lane in InputCommand + match timer reset

- **Context:** Two defects were proven by deterministic stress simulation (29M assertions, six JIT codegen configurations, identical SHA-256): (1) stationary shots fly along stale `Facing` because facing only updates from movement, so `BotBrain` stationary fire missed the target lane in 145,930 of 145,937 cases and 16-bot matches froze at 3 kills with zero damage forever; (2) `MatchDurationTicks` was declared but never enforced, so a match that never reaches `MatchScoreLimit` never resets. Industry references (Valve's latency-compensation protocol design, server-authoritative shooter guides) treat aim direction as part of client input.
- **Decision:** Add optional `AimX`/`AimY` (8-way unit lane, each in `{-1,0,1}`) to `InputCommand`. `Simulation` applies aim to facing before movement-derived facing when present; absent aim (legacy clients, value `0,0`) preserves the exact legacy behaviour. Wire `input` messages gain optional `ax`/`ay` keys; decode rejects out-of-range values; `Validation.ClampInput` clamps them. `BotBrain` emits aim toward its lead-adjusted target point. The round now also resets at every multiple of `MatchDurationTicks` via a shared `ResetRound` (used by the score-limit path too), emitting `GameEvent.RoundReset`; `Tick` never rewinds. Protocol version stays `1` because the extension is add-only and old messages decode unchanged.
- **Consequences:** Bots and future clients can shoot accurate stationary shots with no float math and no new dependencies. Server bandwidth grows by at most ~14 bytes per input message. UnityClient does not send aim yet; adding an aim stick is a client-only follow-up. The round timer makes bot-only offline matches terminate periodically. Score-limit and timer resets share one code path, so prediction replay stays exact. Player admission and timed respawn share the deterministic integer-only `TryFindSpawnPosition` allocator; round reset uses a separate staged-position search (`TryFindRoundSpawnPosition`) because candidates must be checked against the in-progress reset roster rather than stale live coordinates. Both paths enforce obstacle clearance and 300 cm separation, using 128 deterministic hashed candidates plus a bounded grid fallback. The duplicated candidate-validation loops are a maintenance risk and should be consolidated only with equivalence tests proving identical placement and replay behavior. Admission, respawn, and round reset are transactional: no player ID is consumed, no player is revived, and no round state is mutated unless a complete legal position is available; round-reset positions are staged and validated before commit. The staging buffer is preallocated per GameState and excluded from authoritative state copying, keeping the reset tick allocation-free without Span or APIs newer than Core's C# 9/netstandard2.0 contract.
- **What would change it:** A redesign toward free-angle (non-8-way) aiming would replace the lane fields with a finer encoding and bump the protocol; removing the match timer would require a documented replacement for unbounded matches.

## ADR-017: Hello timeout applies to pre-hello silence only; joined clients may idle

- **Context:** A real-runtime E2E campaign against the live server (WebSocket clients on `ws://127.0.0.1:8080/ws`) reproduced connection drops exactly 5.0 s after join for any client that sent no further input frames (diagnostic probe: 30.2 snapshots/s received, then `Connection reset by peer` at t=5002 ms). Root cause in `ConnectionManager.RunReceiveLoopAsync`: after processing hello, the loop re-checked `connection.PlayerId == 0` before the next `ReceiveAsync`, but `PlayerId` is assigned asynchronously by the GameHost tick thread up to one tick later; the pending receive was therefore armed with the 5-second pre-join deadline and never re-armed when the id arrived, so successfully joined but input-idle clients were dropped.
- **Decision:** Track hello receipt explicitly (`Connection.MarkHelloReceived`/`HelloReceived`). The 5-second deadline now guards only the pre-hello phase; once a hello frame has been seen, the receive loop switches to the ordinary receive path, regardless of whether the tick thread has assigned `PlayerId` yet. Pre-hello silence, oversized messages, and the 60 inputs/s flood limit keep their existing semantics.
- **Consequences:** A joined client that stands still without sending inputs stays connected (required by the protocol: inputs are optional per tick; bots keep the match live). No Core change, no determinism impact.
- **What would change it:** Introducing a documented keep-alive or input-idle kick policy would replace the indefinite post-join idle window and should add a protocol-visible close reason.

## ADR-018: CI supply-chain hardening — SHA-pinned actions, osv-scanner v2.7.1, dead-workflow removal, zizmor-clean gates

- **Context:** The zizmor CI gate failed with 61 findings (28 `unpinned-uses`, 3 `cache-poisoning`, 1 `dangerous-triggers`) and the `scan-pr` job failed because the pinned `google/osv-scanner-action` reusable workflow v1.7.1 (`1f1242919d8a60496dd1874b24b62b2370ed4c78`) internally calls the retired `actions/upload-artifact@v3`, which GitHub now hard-fails. Specialist references applied: GitHub's security-hardening guidance for GitHub Actions ("using a pinned SHA is the recommended way to pin a third-party action", motivated by tag-repointing attacks such as the tj-actions/changed-files incident, CVE-2025-30066); zizmor's own remediation docs for `unpinned-uses`/`cache-poisoning`/`dangerous-triggers`; and the osv-scanner community fix reports that v2.x reusable workflows dropped the retired `upload-artifact@v3` dependency (v2.7.1 = `32d3cd482bdadfb38b186c0ad1b031902d55d932`).
- **Decision:** (1) Pin every `uses:` reference in `.github/workflows/` to a full 40-character commit SHA resolved via the GitHub API, annotated with the resolved tag as a version comment; `grep uses: | grep -cvE "@[0-9a-f]{40}"` is now 0. (2) Bump both osv-scanner reusable workflow refs from v1.7.1 to v2.7.1 (`32d3cd482bdadfb38b186c0ad1b031902d55d932`). (3) Delete `.github/workflows/crda.yml`: upstream `redhat-actions/crda` returns HTTP 404 (repository removed by Red Hat with no successor under the org), so the workflow can never run again. (4) Add `persist-credentials: false` to every `actions/checkout` step except where a step genuinely needs runner credentials (none do today); Frogbot is included because it performs its own git operations with `JF_GIT_TOKEN`. (5) Grant `security-events: write` per-job instead of workflow-level, and add missing `permissions:` blocks (`defender-for-devops.yml`, `securitycodescan.yml`). (6) Add `.github/zizmor.yml` documenting two security-reviewed, intentional accepts: `appknox.yml`'s `workflow_run` trigger (contents/actions read only, default-branch checkout of `workflow_run.head_sha`, no untrusted code execution) and `arenastrike-unity-mobile.yml`'s Unity Library cache (least-privilege permissions, no package publication, GitHub PR-cache scoping prevents PR→main poisoning; zizmor's `lookup-only: true` auto-fix was rejected because it disables cache restore entirely).
- **Consequences:** Local zizmor 1.33.1 audit reports "No findings to report" (exit 0) with 4 documented ignores; the CI zizmor and scan-pr gates are expected to go green on the next run. Action tag drift no longer silently changes CI behaviour; upgrades are explicit SHA-bump commits. `crda.yml` removal is safe (upstream is gone). Checkout steps no longer leak the runner `GITHUB_TOKEN` into the workspace `.git` directory.
(7) The DevSkim workflow excludes rule DS117838: it raises Critical findings on the 40-hex action-pinning SHAs that GitHub's guidance mandates, and DevSkim's inline suppression comments are unsupported for the YAML language (verified locally with devskim CLI 1.0.103, including the exact output of `devskim suppress`); gitleaks remains the authoritative secret scanner. - **What would change it:** Dependabot-style automated SHA bumps with review could replace manual pins; a move to reusable, centrally-maintained security workflows would re-centralize these decisions; a real package-publication step in the Unity mobile workflow would require re-evaluating the cache-poisoning accept.

# Changelog

All notable changes to **ArenaStrike** are documented in this file.

## [Unreleased]
### Added
- WebSocket handshake Origin allowlist (`WebSocket:AllowedOrigins`, `IngressPolicy`) guarding `/ws` against cross-site WebSocket hijacking; native clients (no Origin header) are unaffected.
- Explicit `ForwardedHeaders:KnownProxies` / `ForwardedHeaders:KnownNetworks` configuration so only the declared reverse proxy can set `X-Forwarded-*` (see `docs/RUNBOOK.md`).
- Hot-path allocation guard tests: `BotBrain.Decide` and `Simulation.Step` must stay heap-allocation-free.
- Bounded `PlayerInputSlots` map monotonic PlayerIds to active slots and collect inputs in ascending PlayerId order; high-ID input routing is covered by the real WebSocket smoke.

### Fixed
- Strict Core JSON envelope and snapshot validation rejects malformed/trailing/duplicate fields and out-of-range state without partially mutating the destination state.
- Wire numeric encoding uses invariant ASCII digits without a temporary string allocation per number; prediction replay skips duplicate and out-of-order ticks.
- Arena-full join rejections now deliver the `error full` wire frame before the
  close handshake (`Connection.RequestDrainClose`). Previously the queued error
  was silently dropped: cancelling the pending `ReceiveAsync` hard-aborted the
  WebSocket, leaving rejected clients with a bare TCP reset. The real Kestrel/
  WebSocket smoke now verifies the 17th player receives `error full` and the
  server/client complete the close handshake.

## [1.1.0] - 2026-12-08
### Added
- Multi-agent deterministic integer-only AI (`BotBrain.cs`: `Aggressor`, `Flanker`, `Guardian`).
- On-device `ClientWatchdog` for early detection of FPS spikes, snapshot stalls, bounds violations, and prediction divergence.
- Mobile support targeting **Android 12+ (API 31+, IL2CPP, ARM64)** and **iOS 15.0+ (IL2CPP)** via `MobileBuild.cs` and `.github/workflows/unity-mobile.yml`.
- Procedural sound effects (`ProceduralAudio.cs`), live Scoreboard, Kill Feed, and Offline AI Trial mode.
- Governance files: `.github/CODEOWNERS`, `PRIVACY.md`, `CHANGELOG.md`, ADR-011, and ADR-012.

### Fixed
- Renamed `.csproj` files to `ArenaStrike.Core.csproj`, `ArenaStrike.Server.csproj`, and `ArenaStrike.Tests.csproj` to match `ArenaStrike.sln`.
- Fixed `AndroidManifest.xml` for clean Unity 6 Gradle manifest merging (`usesCleartextTraffic="false"`).
- Fixed diagonal movement/projectile speed fairness, respawn crowding check, `Wire.TryFindInt` overflow, and server pre-auth/zombie socket issues.

## [1.0.0] - 2026-12-08
### Added
- Initial authoritative 30 Hz arena shooter (`ArenaStrike.Core`, `ArenaStrike.Server`, `ArenaStrike.Tests`, `UnityClient`).

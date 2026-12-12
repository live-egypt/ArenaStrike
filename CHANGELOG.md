# Changelog

All notable changes to **ArenaStrike** are documented in this file.

## [Unreleased]
### Fixed
- Flanker bots no longer oscillate forever when a cover bunker sits between them and their target: new integer-only corner detour (`BotBrain.TryComputeCornerDetour`) with shadow-exit commitment rules; deterministic across .NET 10 and Unity IL2CPP.

### Added
- `GameConfig.FindBlockingObstacle` exposes the blocking AABB index; `PointHitsObstacle` delegates to it (no behavior change).
- Exhaustive detour test matrix (`FlankerDetourMatrixTests`): 4 bunkers x 4 approach sides, diagonal corner approaches, role regression for Aggressor/Guardian, and path determinism.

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

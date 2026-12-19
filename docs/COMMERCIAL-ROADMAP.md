# Commercial Release Roadmap & Architecture Blueprint

> Role: commercial release plan. The canonical operating policy and delivery
> sequence live in `IMPROVEMENT_ROADMAP.md`; product phases live in
> `ROADMAP.md`. This document does not introduce a competing roadmap.

This document defines the complete engineering, visual, operational, and store-release plan to take **ArenaStrike** from the verified v1.1 Mobile/AI Trial to a full commercial release on **Google Play (Android 12+)** and **Apple App Store (iOS 15+)**.

## 1. Mature Technology & Component Matrix

| Domain | Selected Solution | Status | Integration Notes |
| :--- | :--- | :--- | :--- |
| **Core Simulation** | `ArenaStrike.Core` (`netstandard2.0`, C# 9, integer-only) | Implemented | Shared 1:1 between `.NET 10` server and `Unity 6.3` client. |
| **Networking** | `System.Net.WebSockets` + `Wire.cs` | Implemented | Zero external engine (ADR-003, ADR-004). |
| **Mobile Touch Controls** | Floating Joystick + Multi-touch `fingerId` (`InputCollector` + `TouchControlsOverlay`) | Implemented | PUBG-style dynamic origin on left half + dedicated Fire button on right. |
| **Audio** | Procedural `AudioClip.Create` (`ProceduralAudio.cs`) | Implemented | Zero-latency synthesized SFX; replace/augment with FMOD/Wwise or `.ogg` bank in Phase 5. |
| **VFX** | Built-in `ParticleSystem` (`VfxManager.cs`) | Implemented | Impact sparks and elimination bursts with zero asset-store dependencies. |
| **AI & QA Watchdog** | `BotBrain.cs` (3 roles) + `ClientWatchdog.cs` | Implemented | Deterministic tactical bots + live FPS/stall/bounds/divergence detector. |
| **CI/CD & Security** | GitHub Actions (`arenastrike-ci.yml`, `arenastrike-security.yml`, `arenastrike-unity-mobile.yml`) | Implemented | SHA-pinned actions, `gitleaks`, `zizmor`, `verify-repo.py`. |

---

## 2. Remaining Commercial Phases

### Phase 2 — Production Hardening & Observability
- **TLS & Reverse Proxy (`wss://`):** Deploy Caddy or Nginx in front of `ArenaStrike.Server` (`:8080`), enforce `Origin` validation on `/ws`, and add connection-per-IP rate limiting.
- **Metrics Export:** Expose `System.Diagnostics.Metrics` (`arenastrike.tick.duration_ms`) via OpenTelemetry / Prometheus endpoint for alerting on tick > 25 ms.
- **Auto-Reconnect:** Exponential backoff reconnect in `UnityWebSocketClient` / `ClientBootstrap` with visible banner.

### Phase 3 — Accounts, Auth & Persistence
- **Authentication:** OAuth / Sign in with Apple & Google Play Games Services -> short-lived JWT validated at the reverse proxy.
- **Database:** PostgreSQL with a single migration tool (e.g. `DbUp` or `EF Core` migrations) for player profiles, ELO/MMR, and persistent Kills/Deaths/Wins.
- **Protocol v2:** Bump `GameConfig.ProtocolVersion = 2` to carry auth token in `hello` and match timer/score limits in `snap`.

### Phase 4 — Matchmaking, Rooms & Arena Content
- **Match Loop:** 3-minute round timer or first-to-15-kills win condition, post-match podium screen, and automatic rematch.
- **Arena Cover & Pickups:** Static obstacle AABBs in `GameConfig`/`Simulation` (with integer A* or grid-steering in `BotBrain`) + Health/Speed pickups.
- **Horizontal Scaling:** Room sharding across stateless server instances behind a lightweight matchmaker service.

### Phase 5 — Commercial Store Art, Audio & Store Packaging
- **3D Art & Animations:** Replace primitive `Cube`/`Sphere` views with rigged low-poly characters, URP shaders, and Animator states (`Idle`, `Run`, `Fire`, `Hit`, `Death`).
- **Store Packaging:**
  - **Google Play:** Switch `MobileBuild` to `androidAppBundle` (`.aab`), configure Play App Signing + Upload Keystore in GitHub Secrets.
  - **Apple App Store:** Run Xcode archive & `xcodebuild -exportArchive` on `macos-15` runner with App Store Connect API key + Provisioning Profile.
  - **Compliance:** Link `PRIVACY.md` in store listings and complete Google Play Data Safety / Apple Privacy Nutrition Labels.

# Roadmap

The v1 feature baseline exists: one arena, in-memory state, no accounts, and no persistence.
It is not production-approved until the release gates in `INITIAL-AUDIT.md` pass.
This file is the **product feature roadmap** (phases and ordering).
The canonical **operating policy and delivery sequence** live in
`IMPROVEMENT_ROADMAP.md`; the commercial release plan lives in
`COMMERCIAL-ROADMAP.md`. Do not create additional roadmap documents
(`TODO.md`, `FUTURE.md`, or duplicates of the files above).

Order matters. Each phase unlocks the next. Do not skip phases.

## Phase 2 - Hardening (next)

- [ ] **Proxy rate limiting + WAF rules** (see RUNBOOK.md checklist).
  Owner: ops. Gate for any public launch.
- [ ] **Expose server metrics** (`/metrics`): tick duration, player count,
  snapshot bytes/sec, dropped inputs. `GameHost` currently records tick duration
  with `System.Diagnostics.Metrics`, but no scrape endpoint/exporter is configured.
- [ ] **Client reconnection**: auto-reconnect on disconnect (exponential
  backoff, max 5 attempts), with a visible "Reconnecting..." state.
- [ ] **Prove the Unity CI pipeline**: EditMode tests, Android APK, and iOS
  Xcode export are configured in `arenastrike-unity-mobile.yml`; verify the workflow with
  repository Unity secrets, retain artifacts, and test the outputs on devices.

## Phase 3 - Accounts + persistence (only after Phase 2)

- [ ] **Accounts**: token-based auth via the reverse proxy (not in the app).
  See SECURITY.md - do not add fake auth (name lists) in the meantime.
- [ ] **Persistence**: one database, one migration path. Choice is
  deferred to Phase 3 (do not pick a database in v1 - that is a decision
  that belongs in DECISIONS.md at that time, with a new ADR).
- [ ] **Leaderboard**: kills/deaths persisted per account, not per name.

## Phase 4 - Scale (only after Phase 3)

- [ ] **Multiple arenas / rooms**: one `GameHost` per room, room id in
  the `hello` message (protocol v2 - see PROTOCOL.md compatibility rules).
- [ ] **Horizontal scaling**: rooms sharded across instances. State stays
  per-room, per-process (no shared mutable state across instances).

## Explicitly not planned

- **Voice chat.** Out of scope for an arena game at this scale.
- **Cosmetics / shop.** Needs accounts + persistence (Phase 3) first.
- **Spectator mode.** Needs rooms (Phase 4) first.
- **Mobile release polish.** Touch input and Android/iOS build targets already
  exist in the archive. A production mobile release still needs device QA,
  store-specific signing/configuration, and a dedicated UX/accessibility pass.

# Trial Release Execution Plan (corrected)

Operational plan to reach an installable APK/IPA with a stable server connection.
This corrects the originally proposed trial-release blueprint against the actual
repository state. Every claim below was verified against `main` at
`4625e41ffaae3d8071335fe8cc454e3e9f2ff800`, and the two external dependency areas
(GameCI licensing, WebSocket authentication) were checked against current
specialist sources cited inline.

**Rule:** nothing here executes before Phase 0 closure (see
`docs/DECISIONS.md` ADR-017 and the backlog consolidation plan in PR #55).

## Step 0 — Preparation (manual, owner-only)

| Item | Action |
| --- | --- |
| Local Unity check | Open `UnityClient/` once in Unity Hub (6000.3.30f1), confirm zero compile errors, close. Generates any missing `ProjectSettings/*.asset`. |
| Unused secrets | Remove `AI_GATEWAY_API_KEY` / `AI_GATEWAY_API_KEY2` from Settings → Secrets and variables → Actions if present (admin-only; agent tooling cannot list or delete secrets — HTTP 403). The repository contains no code or workflow referencing them. |

## Step 1 — Unity CI build (NO new workflow files)

The repository already owns the full GameCI path:

- `unity-license.yml` — Unity Personal license activation check.
- `arenastrike-unity-mobile.yml` — Android 12+ / iOS 15+ builds, generates the APK
  artifact. It fails today **only** on the missing `UNITY_LICENSE`, `UNITY_EMAIL`,
  `UNITY_PASSWORD` Actions secrets.

Creating additional `unity-activation.yml` / `unity-build.yml` workflows would
duplicate the existing two and violate the no-duplicates rule while the #54
workflow consolidation cluster is pruning workflow surface.

**Licensing path (specialist finding, 2026-12):** Unity removed offline/manual
.alf → .ulf activation for Personal licenses
(`license.unity3d.com/manual` now serves Enterprise/Industry only; see
[game-ci/cli#246](https://github.com/game-ci/cli/pull/246) and
[game-ci/documentation#408](https://github.com/game-ci/documentation/issues/408)).
Current GameCI-recommended path:
1. Activate a Personal seat locally in **Unity Hub**, locate the `.ulf`
   (Windows: `C:\ProgramData\Unity\Unity_lic.ulf`), copy its **contents** into
   `UNITY_LICENSE` ([game.ci activation docs](https://game.ci/docs/github/activation/)).
2. Sign out of Unity Hub afterwards — Hub 3.7+ no longer shows "Return license";
   signing out is how the seat is returned so CI is not blocked.
3. Fallback if Hub export fails: the
   [`game-ci/unity-license-activate`](https://github.com/game-ci/unity-license-activate)
   CLI exchanges `.alf` for `.ulf` from CI.
4. `UNITY_EMAIL`/`UNITY_PASSWORD` remain required by builder/test steps for
   reactivation; GameCI does not store them.

**Checkpoint:** rerun `Unity Mobile Build` → green run + `ArenaStrike-Android`
artifact. If the builder fails on Unity 6.6+ shared memory, GameCI already passes
`1025m`; version mismatch is the next suspect.

## Step 2 — WSS + reverse proxy (deployment config, plus PR #17 for code)

- Server listens on **8080** (`Program.cs:24`), not 5000. Any nginx/Caddy upstream
  must target `127.0.0.1:8080`.
- TLS termination, per-IP rate limits, and forwarded-header trust are documented in
  `docs/RUNBOOK.md` and hardened in **open PR #17** (`IngressPolicy`: Origin
  allowlist with empty/wildcard rejection, `KnownProxies`/`KnownNetworks`).
- Native clients send no `Origin` header; browser clients must match the exact
  scheme+host+port allowlist. Do not add a competing `UseWebSockets` Origin filter
  in `Program.cs` — it would conflict with PR #17.
- nginx WebSocket upgrade requirements (`proxy_http_version 1.1`, `Upgrade`,
  `Connection "upgrade"`) are correct and already reflected in the runbook.
- `KeepAliveTimeout` **does not exist** on `WebSocketOptions` (compile error);
  `KeepAliveInterval = 30s` is already set.

**Checkpoint:** `wscat -c wss://<domain>/ws` succeeds; APK on a real device connects.

## Step 3 — Authentication (belongs to Commercial Phase 1, gated on Phase 0)

Pattern decision, per [OWASP ASVS 5.0 V4.4.3](https://safeguard.sh/resources/blog/asvs-5-v4-4-3-dedicated-tokens-for-websocket-sessions/)
and [RFC 6455 §10.5](https://datatracker.ietf.org/doc/html/rfc6455#section-10.5):

- **Never** long-lived tokens in the query string: access logs, proxy logs, browser
  history, and error trackers retain the full request line.
- Preferred: an authenticated HTTPS call issues a **short-lived (30–60 s),
  single-use, origin-bound ticket** that is redeemed atomically during the WSS
  handshake; or a token in `Sec-WebSocket-Protocol` (some proxies log it — verify
  the log format first); or first-frame auth with a strict connect deadline and
  per-IP unauthenticated caps.
- This step requires real account identity (guest + Google + Apple) — Commercial
  Phase 1. It must not be built as an ad-hoc `?token=` filter.

**Checkpoint:** unauthenticated WSS attempt → 401 before upgrade; a redeemed ticket
cannot be reused.

## Step 4 — Connection and message limits

- Application cap already exists: `MaxConcurrentConnections = 64`
  (`ConnectionManager.cs:16`). Raising it (e.g. to 500) is an architectural change
  requiring an ADR and a load-test justification, not an inline edit.
- Unity client byte caps and queue limits are enforced and guarded by
  `tools/verify-repo.py`.
- Missing piece (safe to add): nginx edge limits
  (`limit_conn perip 5`, handshake rate limit with 429/503 statuses) in the
  deployment config — same values as the runbook's flood-control section.
- Any application-level message-size cap must be derived from the actual
  `Wire.cs` protocol maxima, not an arbitrary 4 KB.

**Checkpoint:** 100 concurrent connections from one IP → excess rejected at the
edge; server stays responsive.

## Step 5 — Metrics (belongs to Commercial Phase 2)

`ConnectionTracker.ActiveCount` does not exist. Expose
`System.Diagnostics.Metrics` (e.g. `arena_connections`, `arena_tick_duration_ms`)
via OpenTelemetry/Prometheus as designed in `docs/COMMERCIAL-ROADMAP.md` Phase 2,
with liveness/readiness separation. No ad-hoc `/metrics` text endpoint in Phase 0/1.

## Step 6 — Load test + real devices

- Load script must obtain valid tickets/tokens from the real issuance path (a
  `token=test` constant will be rejected once Step 3 lands). Record: successful
  connections, p50/p95/p99 latency, server state after 30 s, tick jitter.
- Device gate (Commercial Phase 2): at least one real Android 12+ device, full
  match connect → arena ≥ 2 minutes without disconnect; Android blocks cleartext,
  so only `https://` / `wss://`.

## Step 7 — Distribution

- Internal: download APK from the `arenastrike-unity-mobile.yml` artifact.
- Google Play closed testing: 12–20 testers for 14 consecutive days — only after a
  locally verified APK, and only after the licensing decision (ADR-017) and store
  compliance file (Commercial Phase 3) are complete.

## Execution order (binding)

1. Phase 0 closure: merge PRs #17/#27/#48 and the #54 CI cluster, add Unity secrets (Step 1),
   owner secrets cleanup (Step 0).
2. Rerun Unity workflows → APK artifact (Step 1 checkpoint).
3. Edge limits + proxy config (Steps 2/4 deployment parts).
4. Commercial Phase 1 (identity + ticket auth, Step 3), then Phase 2 (metrics,
   Step 5; device matrix + load test, Step 6), then Phase 3 (store, Step 7).

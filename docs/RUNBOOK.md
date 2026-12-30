# Runbook

## Local development

```bash
# Server (terminal 1)
dotnet run --project src/ArenaStrike.Server -c Release
# -> http://localhost:8080/health, ws://localhost:8080/ws

# Client (Unity)
bash tools/build-core-dll.sh
# Open UnityClient/ in Unity 6.3, ArenaStrike > Setup Arena Scene, Play.
```

## Docker (local dev only)

```bash
docker compose up --build
curl -f http://localhost:8080/health
curl -s http://localhost:8080/api/info
```

The Compose file is for local dev. Production uses the image from
`src/ArenaStrike.Server/Dockerfile` behind a TLS-terminating reverse
proxy (see below). Do not use Compose's `ports: 8080:8080` in production
without a proxy in front.

### Compose services, ports, and variables

| Item | Value | Notes |
| --- | --- | --- |
| Services | `server` (the only service) | Built from `src/ArenaStrike.Server/Dockerfile` |
| Ports | `8080:8080` | HTTP dev port. Production must sit behind the TLS proxy below; never expose `8080` directly. |
| Environment | `ASPNETCORE_ENVIRONMENT=Development` | The only env var. No secrets exist in v1; nothing else is passed to the container. |
| Hardening | `read_only: true`, `tmpfs: /tmp`, `cap_drop: ALL`, `no-new-privileges: true`, `user: 1654:1654` | Mirrors the production `docker run` flags in the next section. |
| Restart policy | `unless-stopped` | Local convenience only; in production the restart policy belongs to the orchestrator. |
| Health | none inside the container | The chiseled image has no shell; probe from outside: `curl -f http://localhost:8080/health`. |

## Production deployment (single instance)

1. **Build the image.** Pin the digest in the release pipeline:
   `docker buildx build --push -t ghcr.io/<org>/arenastrike:<sha> .`
   Record the digest. Never deploy `:latest`.
2. **Run one container.** `docker run --read-only --cap-drop ALL
   --security-opt no-new-privileges:true --user 1654:1654 -p 8080:8080
   ghcr.io/<org>/arenastrike:<digest>`. The current v1 server does not
   consume application authentication secrets. This does **not** mean its
   production ingress policy can use defaults: complete step 3 before
   exposing the endpoint publicly.
3. **Put a reverse proxy in front.** Caddy / Nginx / cloud LB:
   terminate TLS, forward to `http://localhost:8080`, set a sane
   client-max-body-size (64 KB is enough), and rate-limit connections
   per IP (see SECURITY.md - this is the distributed-flood control).
   Before public exposure, configure the actual trusted proxy and browser
   origins; the committed production defaults intentionally contain empty
   allowlists. Declare the proxy to the server so it is the only peer whose
   `X-Forwarded-*` headers are trusted: set
   `ForwardedHeaders:KnownProxies` (list of proxy IPs) and/or
   `ForwardedHeaders:KnownNetworks` (list of CIDRs) in
   `appsettings.Production.json` or environment variables, for example
   `ForwardedHeaders__KnownProxies__0=<trusted-proxy-ip>` or
   `ForwardedHeaders__KnownNetworks__0=<trusted-proxy-cidr>`. Values
   forwarded by any other peer are ignored, so clients cannot spoof their IP.
   Configure `WebSocket:AllowedOrigins` with exact browser origins
   (scheme, host and port), for example
   `WebSocket__AllowedOrigins=https://<public-host>`. Multiple origins
   may be comma-separated. A missing or empty allowlist denies every
   request carrying an Origin header; native clients are eligible only
   when the Origin header is absent. A present but empty or whitespace-only
   Origin header is malformed and is rejected. Wildcards are rejected.
4. **Health check from outside the container:** `curl -f https://<host>/health`.
   The chiseled image has no shell or curl, so there is no in-container
   `HEALTHCHECK`. Orchestrators must probe from outside.
5. **Logs:** stdout only. Collect with the orchestrator (container logs,
   systemd journal, cloud logging). The server logs joins/leaves and
   nothing sensitive.

## Production checklist (before any public launch)

- [ ] Proxy terminates TLS (`wss://` at the edge).
- [ ] `ForwardedHeaders:KnownProxies`/`KnownNetworks` list the real proxy so `X-Forwarded-For` cannot be spoofed by clients.
- [ ] Every browser origin is explicitly listed in `WebSocket:AllowedOrigins`; empty and wildcard policies are rejected.
- [ ] Application ingress is capped at 64 concurrent sockets and per-connection token buckets of 120 application-visible inbound data frames/sec, 60 gameplay inputs/sec, and 10 JSON pings/sec; proxy adds per-IP connection, connection-rate, and aggregate bandwidth limits.
- [ ] Android production manifest has cleartext traffic disabled; mobile online config points to `wss://`.
- [ ] Proxy rate-limits connections per IP.
- [ ] Proxy sets client-max-body-size to 64 KB.
- [ ] `/health` is probed from outside the container.
- [ ] Logs are collected and retained.
- [ ] CI is green on `main` (build + test + verify + smoke).
- [ ] Image digest (not tag) is recorded for the deployed version.
- [ ] No secrets exist in the image, env vars, or repo (gitleaks green).

## Common problems

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| Client cannot connect | Server not running, or wrong `serverUrl` | Check `curl /health`. Desktop local default is `ws://localhost:8080/ws`; Android/iOS online builds need a reachable URL and production must use `wss://`. |
| Client connects but never joins | Name invalid | Name must be `[A-Za-z0-9_-]{1,16}`. No spaces, no special chars. |
| Player moves but snaps back | Prediction vs server mismatch | Check the Core DLL is fresh: `bash tools/build-core-dll.sh`. Stale DLL = stale simulation. |
| Server log shows many joins/leaves | Client reconnecting | Check proxy timeouts (WebSocket idle timeout must be > 30 s, the keep-alive interval). |
| Smoke test fails on `/health` | Port in use, or server did not start | Kill the old server (`lsof -i :8080`), check the server log at `/tmp/arenastrike-server.log`. |
| `dotnet build` fails on Core | C# 10+ syntax in Core | Core is C# 9. Remove `record` / `init` / file-scoped namespaces / `required`. See ADR-002. |
| Unity fails to compile Core DLL | Stale `.meta` or wrong DLL | Delete `Assets/Plugins/ArenaStrike.Core.dll.meta`, rebuild the DLL, reopen Unity. |

## Secrets incident (if a secret is ever committed)

1. **Rotate the secret immediately** (revoke it at the provider). Do not
   wait for cleanup - the secret is compromised the moment it is pushed.
2. Remove it from the repo in a new commit. Do not rewrite history on
   `main` (see ADR-001 - reverts are new PRs).
3. Run gitleaks on the full history to confirm no other copy exists.
4. File a private security report (see CONTRIBUTING.md). Do not paste the
   secret into the report - describe it (provider, prefix, date).

## Restart / rollback

- **Restart:** stop the container, start the same digest. State is
  in-memory, so a restart clears the arena. That is expected (ADR-007).
- **Rollback:** deploy the previous digest. No migrations, no data to
  roll back. The only state is the running process.

## GitHub Actions — Unity verification

The Unity workflow is a build/test pipeline only; it no longer creates a
GitHub Release automatically.

The current workflow uses the pinned Buildalon v3 Unity Personal activation
action. It consumes these credentials:

- `UNITY_EMAIL`: Unity account email.
- `UNITY_PASSWORD`: corresponding Unity account password.

The current Buildalon workflow does **not** consume `UNITY_LICENSE`; that
variable belonged to the previous GameCI activation path. Do not add it unless
the workflow is deliberately migrated back to that implementation.

**Security blocker:** Unity jobs now declare `environment: unity-ci`, and the
strict zizmor auditor passes on PR #80 head `131af5fb` with no findings. However,
the YAML declaration does not create protection rules or move credentials.
Before treating secret-bearing PR workflows as operationally protected, a
repository maintainer must create/configure the `unity-ci` GitHub Environment,
require an appropriate reviewer, restrict deployment branches, move
`UNITY_EMAIL` and `UNITY_PASSWORD` from repository-level secrets into that
environment, and remove the repository-level duplicates after verifying the
environment secrets. The Editor, Android and iOS jobs all use these
credentials. Fork PRs are skipped; same-repository PRs are eligible but must
be gated by the configured environment. No secret value or Environment
setting was changed by this repository patch.

Never place these values in source files, workflow YAML, issue comments, build
artifacts, logs, or chat. Do not send them to a reviewer. No secret value has
been read, copied, or changed during this work.

Run **Actions → Unity Mobile Build (Android 12+ & iOS) → Run workflow**
only from `main`, after the Unity Environment is configured. The manual
dispatch has **no inputs**: after Core/.NET and EditMode/PlayMode validation
succeed, both the Android 12+ ARM64/IL2CPP APK job (Ubuntu runner) and the
unsigned iOS 15+ IL2CPP Xcode export job (macOS 15 runner) run. Both artifacts
are uploaded for inspection; no release or deployment occurs. This is
intentionally more expensive than selecting one platform, but avoids
user-controlled build-dispatch parameters. The iOS export is not code signing
or an App Store release. A signed iOS application requires a separate
macOS/Xcode signing process and explicit release approval.

Unity test artifacts are diagnostic evidence, not a release approval. Check
that EditMode and PlayMode test counts are non-zero and that both suites pass.
A successful Core DLL build alone is not evidence that Unity imported or
compiled the project.

## Production ingress — required configuration (2026-12-10)

The repository does not contain deployment-specific trusted proxy addresses
or browser origins. Do not invent these values.

- Record exact trusted proxy IPs/CIDRs from the hosting topology; do not
  guess. The app must trust forwarded headers only from those sources.
- Record exact browser origins (scheme, hostname and port) that are allowed
  to open WebSockets. Wildcard origins are rejected.
- A missing Origin header is accepted only for native clients that omit it;
  this is a separate transport policy and is not authentication.
- Configure reverse-proxy TLS/WSS, trusted upstream routing, per-IP
  connection and connection-rate limits, handshake/idle timeouts, message
  and bandwidth budgets. Apply corresponding application limits after
  WebSocket upgrade.
- Keep local `ws://localhost` development settings isolated from production.

Required verification before launch: trusted vs untrusted forwarded-header
tests, allowed/denied/malformed browser Origin tests, native no-Origin tests,
connection-flood tests, fragmentation/UTF-8/oversize tests, slow-reader tests,
and a production WSS smoke test. All must be backed by actual test runs.


## Protected GitHub Actions secret environments

The strict zizmor auditor previously blocked the integration PR because secret-bearing workflow references lacked `environment:` declarations. Those declarations now exist and the strict auditor passes on exact head `131af5fb`. The remaining operational gate is a maintainer action: create the named GitHub Environments, configure reviewers/branch restrictions, migrate matching secrets from repository-level to Environment-level secrets, remove repository-level duplicates and verify the resulting settings/run. No credential value is read, copied or changed by this runbook.

Suggested separate environments:

| Proposed environment | Workflow(s) |
| --- | --- |
| `apisec-scan` | `.github/workflows/apisec-scan.yml` |
| `appknox-scan` | `.github/workflows/appknox.yml` |
| `unity-ci` | `.github/workflows/arenastrike-unity-mobile.yml`, `.github/workflows/unity-license.yml` |
| `bearer-scan` | `.github/workflows/bearer.yml` |
| `crunch42-scan` | `.github/workflows/crunch42.yml` |

Workflow jobs now contain matching `environment:` declarations, but the
Environment settings and secret migration have **not** been performed by this
repository change. For each environment, a repository maintainer must:

1. Open **Settings → Environments** and create the named environment if it does not exist.
2. Configure required reviewers and deployment branch restrictions appropriate to the credential's risk.
3. Move only that workflow's credentials from repository-level secrets into the matching environment secrets, preserving the secret names expected by the workflow.
4. Verify the environment secret works in an approved run, then remove the repository-level duplicate. Leaving the repository-level copy means the job may still access an unprotected repository secret.
5. Verify the workflow job declares the exact environment name shown above.
6. Re-run strict zizmor and verify all `secrets-outside-env` findings are gone. Then separately review Environment settings to verify protection rules; a green static auditor does not prove reviewers or branch restrictions are configured.

Do not combine unrelated scanner credentials in one shared environment. Do not paste secret values into PRs, logs, source files or chat. The current Unity Buildalon v3 workflow uses `UNITY_EMAIL` and `UNITY_PASSWORD`, not `UNITY_LICENSE`.

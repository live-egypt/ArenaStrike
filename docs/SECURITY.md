# Security

## Threat model (v1)

| Threat | Mitigation | Where |
| --- | --- | --- |
| Modified client sends fake results (health, kills, position) | Server is authoritative. Client sends intent only. Server decides all outcomes. | `ARCHITECTURE.md`, `Simulation.cs` |
| Malformed / oversize messages crash the server | Size limits enforced before parsing. Malformed `input` dropped, oversize frames close the connection. No exceptions escape the receive loop. | `ConnectionManager.cs`, `Wire.cs` |
| Concurrent socket exhaustion | Hard cap of 64 active connections in the server; reverse proxy must also enforce per-IP limits. | `ConnectionManager.cs`, reverse proxy |
| Input flood (DoS) | 60 inputs/sec per connection. Flooders are dropped. Outbound is bounded (capacity 4, DropOldest) so a slow client cannot stall the tick loop. Connection attempts and aggregate connection rates still require proxy-level controls. | `ConnectionManager.cs`, `Connection.cs`, reverse proxy |
| Tick manipulation (future/stale inputs) | `Validation.IsTickPlausible`: reject >30 ticks future, >300 ticks stale. | `Validation.cs` |
| Name injection (HTML / JSON / log injection) | Names validated to `[A-Za-z0-9_-]{1,16}`. No HTML, no quotes, no newlines. Names are never logged with raw user input beyond the validated name. | `Validation.cs` |
| Secrets in the repo | Gitleaks + `verify-repo.sh` tripwire. No secrets are ever committed. | `.github/workflows/security.yml`, `tools/verify-repo.sh` |
| Supply chain (malicious action / package) | All CI actions SHA-pinned + version comment. NuGet: single feed (`nuget.org`), central package management, transitive pinning. No floating versions. Dependabot proposes updates; CI must pass before merge. | `Directory.Packages.props`, `NuGet.config`, `.github/dependabot.yml` |
| Container escape / privilege escalation | Chiseled runtime (no shell), `USER app` (UID 1654), read-only filesystem, `cap_drop: ALL`, `no-new-privileges`. No secrets in the image. | `Dockerfile`, `docker-compose.yml`, ADR-009 |
| Workflow privilege escalation | `pull_request_target` is forbidden. `permissions: contents: read` everywhere. Unity license secrets are exposed only to the protected Unity build/test steps; do not run those jobs for untrusted fork code. | `.github/workflows/*.yml` |
| Pre-join snapshot disclosure | Unjoined sockets must not receive broadcast snapshots before a valid `hello` has been accepted and a player id assigned. | `ConnectionManager.cs` |

## What is NOT protected in v1 (deliberately)

- **No authentication.** `hello` carries a display name only. Anyone can
  join as any name. Do not treat a display name as an identity or authorization. This is the correct trade-off for a v1 arena game with
  no accounts, no persistence, and no paid items. Do not add "auth" by
  checking a name against a list - that is not auth, it is a filter that
  gives a false sense of security. When accounts arrive (ROADMAP.md),
  add real auth (token-based, via the reverse proxy) at that point.
- **No encryption in the app.** TLS terminates at the reverse proxy
  (ADR-008). Local dev is plain `ws://`. Production must be `wss://`
  at the proxy. Do not ship production on plain `ws://`.
- **No connection-level rate limiting in the app.** The app limits inputs per
  established connection (60/sec). A distributed flood (many connections) is a
  proxy / cloud-LB concern. Add connection limits and rate limiting
  before any public launch (see RUNBOOK.md checklist).

## CI / workflow rules (must never be broken)

1. **Never use `pull_request_target`.** It checks out PR code with write
   secrets. `pull_request` is safe: read-only token, no secrets.
2. **Never use `ubuntu-latest`.** Pin `ubuntu-24.04`.
3. **Every `uses:` line must be `@<40-hex-SHA> # vX.Y.Z`.** No tags, no
   branches, no `@main`. Dependabot rewrites the SHA + comment together.
4. **Least-privilege permissions.** Use `contents: read` by default. The only planned write exception is the manual GHCR publish job: `packages: write` is scoped to that job, the workflow is `workflow_dispatch` only, and its `confirmation` input must equal `PUBLISH`. No automatic publication on branch pushes/tags, no `contents: write`, and no `latest` tag. Do not invoke this workflow without explicit maintainer approval.
5. **No secrets in logs.** Logs go to stdout. Never log a full message,
   a token, or a connection string. The server logs player id + validated
   name only.
6. **Scoped `secrets.*` policy:** Only `GITHUB_TOKEN` (for `gitleaks` / test reporting) and
   Unity build-activation secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) inside
   `unity-mobile.yml` (guarded against fork PRs) are permitted.

## Reporting

Security issues are not filed as public GitHub issues. See `CONTRIBUTING.md`
for the private reporting path. Do not paste secrets into issues, PRs,
or chat - rotate them immediately if you do (see RUNBOOK.md).

## Manual package publication gate

The GHCR workflow is a manually invoked operation, not part of CI or a release
trigger. It publishes only the source commit tag and writes the resulting
registry digest to the workflow summary. The human operator must review the
source SHA and CI/security evidence before entering the exact confirmation
word `PUBLISH`. This repository has not authorized an actual publication.


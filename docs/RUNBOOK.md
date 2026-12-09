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

## Production deployment (single instance)

1. **Build the image.** Pin the digest in the release pipeline:
   `docker buildx build --push -t ghcr.io/<org>/arenastrike:<sha> .`
   Record the digest. Never deploy `:latest`.
2. **Run one container.** `docker run --read-only --cap-drop ALL
   --security-opt no-new-privileges:true --user 1654:1654 -p 8080:8080
   ghcr.io/<org>/arenastrike:<digest>`. No env vars are required.
   No secrets are passed to the container (there are none to pass).
3. **Put a reverse proxy in front.** Caddy / Nginx / cloud LB:
   terminate TLS, forward to `http://localhost:8080`, set a sane
   client-max-body-size (64 KB is enough), and rate-limit connections
   per IP (see SECURITY.md - this is the distributed-flood control).
4. **Health check from outside the container:**
   `curl -f https://<host>/health`. The chiseled image has no shell or
   curl, so there is no in-container `HEALTHCHECK`. Orchestrators must
   probe from outside.
5. **Logs:** stdout only. Collect with the orchestrator (container logs,
   systemd journal, cloud logging). The server logs joins/leaves and
   nothing sensitive.

## Production checklist (before any public launch)

- [ ] Proxy terminates TLS (`wss://` at the edge).
- [ ] Application ingress is capped at 64 concurrent sockets; proxy adds per-IP connection and connection-rate limits.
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
4. File a private security report (see CONTRIBUTING.md). Do not paste
   the secret into the report - describe it (provider, prefix, date).

## Restart / rollback

- **Restart:** stop the container, start the same digest. State is
  in-memory, so a restart clears the arena. That is expected (ADR-007).
- **Rollback:** deploy the previous digest. No migrations, no data to
  roll back. The only state is the running process.

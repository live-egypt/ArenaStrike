# Security

## Threat model (v1)

| Threat | Mitigation | Where |
| --- | --- | --- |
| Modified client sends fake results (health, kills, position) | Server is authoritative. Client sends intent only. Server decides all outcomes. | `ARCHITECTURE.md`, `Simulation.cs` |
| Malformed / oversize messages crash the server | Size limits enforced before parsing. Malformed `input` dropped, oversize frames close the connection. No exceptions escape the receive loop. | `ConnectionManager.cs`, `Wire.cs` |
| Concurrent socket exhaustion | Hard cap of 64 active connections in the server; reverse proxy must also enforce per-IP limits. | `ConnectionManager.cs`, reverse proxy |
| Inbound WebSocket flood (DoS) | Per connection, monotonic token buckets cap application-visible inbound data frames at 120/sec (including fragmented, binary and unknown-message frames), gameplay `input` messages at 60/sec, and JSON `ping` messages at 10/sec. Exceeding a budget initiates a graceful drain-close with a five-second abort fallback. Outbound snapshots remain bounded (capacity 4, DropOldest). Per-IP connection attempts, aggregate connection rates and bandwidth still require proxy/cloud-LB controls. | `ConnectionManager.cs`, `Connection.cs`, reverse proxy |
| Tick manipulation (future/stale inputs) | `Validation.IsTickPlausible`: reject >30 ticks future, >300 ticks stale. | `Validation.cs` |
| Name injection (HTML / JSON / log injection) | Names validated to `[A-Za-z0-9_-]{1,16}`. No HTML, no quotes, no newlines. Names are never logged with raw user input beyond the validated name. | `Validation.cs` |
| Secrets in the repo | Gitleaks + `verify-repo.sh` tripwire. No secrets are ever committed. | `.github/workflows/arenastrike-security.yml`, `tools/verify-repo.sh` |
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
- **No per-IP or aggregate connection-admission rate limiting in the app.**
  The application enforces per-connection token buckets: 120 application-
  visible inbound data frames/sec, 60 gameplay inputs/sec, and 10 JSON pings/sec.
  These limits do not stop a distributed flood using many sockets or guarantee
  aggregate bandwidth limits. The reverse proxy/cloud load balancer must enforce
  per-IP connection count/rate and aggregate bandwidth limits before public
  launch (see RUNBOOK.md checklist).

## CI / workflow rules (must never be broken)

1. **Never use `pull_request_target`.** It checks out PR code with write
   secrets. `pull_request` is safe: read-only token, no secrets.
2. **Never use `ubuntu-latest` as a runner value.** Pin `ubuntu-24.04` (or a currently supported, explicitly versioned platform runner). Comments that merely mention `ubuntu-latest` are not executable runner configuration.
3. **Every `uses:` line must use an immutable 40-hex commit SHA.** Add an auditable comment with the upstream release tag (`vX.Y.Z` where published; a shorter tag only when that is the upstream's documented release format). If the upstream action publishes no semantic release, use `# commit-only: <reason>` and record the repository, commit SHA, and verification evidence in `docs/INTEGRATIONS.md`. Never use mutable tags, branches, or `@main`.
4. **Least-privilege permissions.** Use `contents: read` by default. The only planned write exception is the manual GHCR publish job: `packages: write` is scoped to that job, the workflow is `workflow_dispatch` only, and its `confirmation` input must equal `PUBLISH`. No automatic publication on branch pushes/tags, no `contents: write`, and no `latest` tag. Do not invoke this workflow without explicit maintainer approval.
5. **No secrets in logs.** Logs go to stdout. Never log a full message,
   a token, or a connection string. The server logs player id + validated
   name only.
6. **Scoped `secrets.*` policy:** Only `GITHUB_TOKEN` (for `gitleaks` / test reporting) and
   Unity build-activation secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) inside
   `unity-mobile.yml` (guarded against fork PRs) are permitted.

## Reporting

Security issues are not filed as public GitHub issues. See
`CONTRIBUTING.md` for the private reporting path. Do not paste secrets into
issues, PRs, or chat - rotate them immediately if you do (see RUNBOOK.md).

## Manual package publication gate

The GHCR workflow is a manually invoked operation, not part of CI or a release
trigger. It publishes only the source commit tag and writes the resulting
registry digest to the workflow summary. The human operator must review the
source SHA and CI/security evidence before entering the exact confirmation
word `PUBLISH`. This repository has not authorized an actual publication.

## Unity client transport policy

- A non-development Unity build must connect only to an absolute `wss://` endpoint.
- Plain `ws://` is accepted only in the Unity Editor or a **desktop** Development Build. Android/iOS builds require `wss://` even when built with development flags; Android cleartext traffic is disabled in the manifest for all build configurations.
- The transport validates the URL again immediately before opening the socket; it does not trust the UI or PlayerPrefs.
- Reject malformed URLs, non-WebSocket schemes, URI user-info and fragments. Do not embed tokens or credentials in a WebSocket URL.
- The client endpoint defaults to unset. Mobile clients retain the Offline AI Trial when no endpoint or only a loopback endpoint is configured; desktop builds show the connection panel until an endpoint is supplied.
- This client-side transport rule complements, but does not replace, production TLS termination, trusted-proxy configuration, Origin policy, authentication and edge/application limits.

## Ingress security gate — revalidated 2026-12-10

The current server bootstrap uses `UseForwardedHeaders` for
`X-Forwarded-For` and `X-Forwarded-Proto`, but does not declare the
deployment's trusted proxy IPs/networks in repository configuration.
The `/ws` endpoint accepts WebSocket upgrades without an explicit browser
`Origin` allowlist. These are **P1 release blockers**, not evidence that
forwarded headers are currently trusted from every peer.

Before any public deployment:

- Configure exact trusted proxy addresses/networks from the real hosting
  topology. Do not clear ASP.NET Core's safe defaults or trust arbitrary
  forwarded headers. Reject malformed proxy configuration at startup.
- Validate browser WebSocket `Origin` against an explicit exact-origin
  allowlist (scheme + host + port). Missing, malformed, and unlisted browser
  origins must be rejected. Origin validation is a browser cross-site
  protection, **not authentication**.
- Define a separate explicit policy for native clients that omit `Origin`.
  Native-client admission must not be inferred from an arbitrary supplied
  Origin, and it does not replace authentication.
- Keep local development configuration separate from production. Production
  clients use `wss://`; no production cleartext exception is permitted.
- Enforce connection count/rate, handshake timeout, idle timeout, message
  size/rate and bandwidth limits at both the reverse proxy and application.
  HTTP body-size limits do not constrain a WebSocket after upgrade.
- Add real-Kestrel tests for trusted/untrusted forwarded headers, allowed and
  denied origins, native clients with no Origin, malformed Origin, connection
  floods, oversized/fragmented frames and slow readers.

Do not invent proxy IPs, networks, browser origins, or native-client policy
values. They must come from the approved deployment and client configuration.

### GitHub Actions secret environments — open security gate (2026-12-26)

- The normal zizmor persona filters findings according to its selected persona; the stricter --persona=auditor run surfaces additional findings, including lower-confidence cases that may be false positives. Disposition auditor findings individually; do not treat the normal persona result as a complete security review.
- On the ingress/Unity integration branch, the auditor reported 54 findings: 11 informational, 26 low, 17 medium, and 0 high. The 17 medium findings are all secrets-outside-env references across apisec-scan.yml, appknox.yml, arenastrike-unity-mobile.yml, bearer.yml, crunch42.yml, and unity-license.yml.
- Three excessive-permission findings were corrected by narrowing Bearer, DevSkim and Scorecard token permissions. The auditor count fell from 59 to 54; no suppression was added.
- Workflow jobs now declare dedicated Environment names (`apisec-scan`, `appknox-scan`, `unity-ci`, `bearer-scan`, `crunch42-scan`) for all 17 secret references. This is only the code-side scope declaration. Owner action remains: create/configure each GitHub Environment, set required reviewers and deployment branch restrictions, migrate matching credentials from repository-level to environment-level secrets, and remove repository-level duplicates. Do not share or copy secret values into source or chat.
- Exact head `131af5fb0a6d4dd94a24fa24cd747f2a2aea21c0` now passes strict zizmor auditor and Gitleaks with no findings or suppressions. The code-side static workflow gate is PASS. The operational credential-protection gate remains **BLOCKED / NOT VERIFIED** until repository settings show the named Environments exist with required reviewers/deployment-branch restrictions and secrets have been moved from repository-level to Environment-level scope. Do not equate the static scan result with verified GitHub Environment configuration.


#### Proposed environment mapping (not yet configured)

- `apisec-scan` → `.github/workflows/apisec-scan.yml`
- `appknox-scan` → `.github/workflows/appknox.yml`
- `unity-ci` → `.github/workflows/arenastrike-unity-mobile.yml` and `.github/workflows/unity-license.yml`
- `bearer-scan` → `.github/workflows/bearer.yml`
- `crunch42-scan` → `.github/workflows/crunch42.yml`

These names are now referenced by the corresponding workflow jobs. The Environment objects, approval rules and environment-scoped secrets are still **NOT CONFIGURED / NOT VERIFIED**. A repository maintainer must create each environment, configure approval rules, move matching credentials into it, remove the repository-level duplicate, and then verify an approved workflow run. Do not place unrelated provider credentials in one shared environment.


### Strict workflow auditor gate — 2026-12-26

The strict zizmor auditor on PR #80 head 6ef7840f reported 54 findings: 11 informational, 26 low, 17 medium, and 0 high. The 17 medium findings are secrets referenced outside dedicated GitHub Environments. The normal persona reports no unsuppressed findings but suppresses these 54 findings; it is not a complete security pass. Three excessive-permission findings in Bearer, DevSkim and Scorecard were narrowed without suppressions. Owner action remains required: create protected GitHub Environments, migrate credentials into them, configure reviewers/deployment restrictions, and declare the matching environment on every consuming job. No secrets were read or changed. Until then, the strict Security gate remains FAIL/BLOCKED.


### Strict auditor disposition — exact validated head 0780eb68 (2026-12-26)

The strict zizmor auditor run 51903667493 reported 54 findings: 11 informational, 26 low, 17 medium, and 0 high. The 11 informational findings are `anonymous-definition` on unnamed workflow jobs; explicit job names were added on the integration branch in the subsequent CI cleanup. The 17 medium findings are `secrets-outside-env` in APIsec, Appknox, Unity mobile, Bearer, 42Crunch and Unity-license workflows. The 26 low findings include concurrency and permission-documentation observations surfaced by the auditor persona. The exact low-finding rule IDs and locations remain to be dispositioned; no blanket suppressions are permitted.

**Credential boundary:** Adding an `environment:` declaration alone is not a fix. Each secret-bearing workflow must be bound to a protected GitHub Environment, with credentials migrated from repository-level secrets into that environment, required reviewers and deployment branch restrictions configured. This repository work cannot create the environment or move secret values. The 17 medium findings remain an owner-controlled security gate.


### Strict auditor exact-head result — 2026-12-26, PR #80 head 5f40adf6

- Strict zizmor run [51928692110](https://github.com/live-egypt/ArenaStrike/actions/runs/51928692110): **17 findings, all medium `secrets-outside-env`; 0 high, 0 low, 0 informational**. The normal persona reports no unsuppressed findings but suppresses all 17; this is not a strict security pass.
- The previously reported 11 informational anonymous-job findings and 26 low findings were corrected without suppressions: explicit workflow/job names, workflow concurrency limits, and inline explanations for non-obvious token permissions. The new exact-head run confirms these classes are gone.
- Exact remaining secret references: APIsec (4), Appknox (2), Unity mobile (6), Bearer (1), 42Crunch (2), Unity license validation (2). No secret values were read or modified.
- Owner-controlled remediation: create protected GitHub Environments, move credentials from repository-level to the corresponding environment scope, configure required reviewers and deployment branch restrictions, then add the matching environment to each secret-consuming job. Do not merely add an environment declaration while leaving the credentials repository-wide; that does not scope the secrets.
- Security status remains **FAIL / BLOCKED** until this migration is completed and a fresh strict auditor run reports no findings.


### Exact strict-auditor finding locations — 2026-12-26

The strict auditor's 17 medium findings are all `secrets-outside-env`, not literal credentials committed to source:

| Workflow | Findings | Secret use |
|---|---:|---|
| `.github/workflows/apisec-scan.yml` | 4 | APIsec scan credentials |
| `.github/workflows/appknox.yml` | 2 | Appknox credentials |
| `.github/workflows/arenastrike-unity-mobile.yml` | 6 | Unity Personal username/password in Editor, Android and iOS jobs |
| `.github/workflows/bearer.yml` | 1 | Bearer token |
| `.github/workflows/crunch42.yml` | 2 | Crunch42 credentials |
| `.github/workflows/unity-license.yml` | 2 | Unity Personal username/password |
| **Total** | **17** | **All require environment scoping** |

The three DevSkim comments on Unity secret expressions are not hard-coded credentials; they reference the Actions secret context. However, the separate zizmor finding is valid because those references are not protected by GitHub Environments. Do not close the underlying security gate based only on the DevSkim false-positive distinction.


### CI workflow security refactor — 2026-12-26

- Added job-level Environment declarations: `unity-ci` for Unity Editor/mobile/license jobs, and separate `apisec-scan`, `appknox-scan`, `bearer-scan` and `crunch42-scan` environments for external scanner credentials. This gives each provider a distinct secret boundary in workflow code.
- Removed `workflow_dispatch` inputs from the Unity mobile workflow. Manual dispatch from `main` runs Editor tests first, followed by both Android and unsigned iOS export jobs. The platform jobs are not eligible on PR, push or schedule events. This resolves the Checkov complaint about non-empty mobile workflow dispatch inputs without suppressions.
- Security status is still **BLOCKED** until repository settings prove required reviewers/deployment branch restrictions exist and credentials are migrated into environment-scoped secrets. Environment declarations alone do not enforce protections and do not remove repository-level secret availability.
- Exact-head strict auditor and Checkov results after these changes are pending; previous 17 `secrets-outside-env` findings remain historical evidence and must not be relabeled as fixed until the fresh run completes.


### Current exact-head workflow security status — 2026-12-26

- Head: `131af5fb0a6d4dd94a24fa24cd747f2a2aea21c0`.
- Security run [51944383294](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383294): Gitleaks PASS; zizmor normal persona PASS; strict `--persona=auditor` PASS, `No findings to report`, zero suppressions.
- The strict scan now recognizes each secret reference as scoped to a named workflow Environment. This only validates the workflow YAML. The Environment resources, required-reviewer rules, deployment-branch restrictions, environment-scoped secret migration and removal of repository-level duplicate secrets have **not** been verified or changed here.
- Static workflow security: PASS. Operational secret/environment configuration: BLOCKED / NOT VERIFIED pending repository-owner evidence. No secret values or settings were accessed.


### Exact-head strict workflow audit — 2026-12-26 (PR #80)

At PR #80 head `fdd6477f1c127e54687cd426380ac6ce93c9b4be`, Security run [51944870470](https://github.com/live-egypt/ArenaStrike/actions/runs/51944870470) completed both the default zizmor persona and `--persona=auditor` with `No findings to report`; Gitleaks also reported no leaks. This is a verified static workflow audit result, superseding the earlier 17 `secrets-outside-env` findings on prior heads.

The Unity test, Android and iOS jobs declare the `unity-ci` environment in workflow YAML. This only proves job-level environment scoping is declared. The actual GitHub Environment's required reviewers, deployment branch restrictions, and whether Unity credentials have been migrated from repository-level secrets into environment-scoped secrets were **not independently verified** through the available GitHub integration. Owner-side environment configuration remains a release gate until inspected in repository Settings.

The auditor ran in offline mode; online-only audits/fixes were unavailable. Therefore record this as static workflow audit PASS in offline mode, not as proof of complete security assurance. The workflow run also reports a Node.js 20 deprecation warning for an action; update the affected pinned action to a Node 24-compatible release in a separately tested CI change.


### Scanner coverage reconciliation — 2026-12-26

- The integration candidate originally removed six legacy workflows. MobSF was identified as unique mobile-source coverage and restored as .github/workflows/mobsf.yml on the integration branch. Its scanner action and SARIF upload action are pinned to immutable commit SHAs, checkout credentials are not persisted, and the scan no longer uses --no-fail.
- CRDA and Debricked are optional dependency analytics workflows not retained; OSV-Scanner and dependency review remain the required dependency vulnerability baseline. This is not a claim of vendor-feature parity.
- Frogbot's privileged auto-fix workflow is not retained; weekly Dependabot updates for GitHub Actions and NuGet remain the dependency update mechanism.
- EthicalCheck remains NOT ADMITTED because the pinned upstream action source was not verifiable (404). SecurityCodeScan's legacy manual workflow is not retained pending immutable action pins and compatibility evidence; CodeQL remains the primary C# SAST workflow, without a claim of exact rule parity.
- MobSF exact-head execution after restoration is NOT RUN / PENDING. Do not report mobile scanner coverage as passing until its SARIF artifact and exit status are inspected.
- Independent security review of this scanner coverage decision remains required. Static zizmor/Gitleaks PASS does not prove the repository's GitHub Environment resources, reviewers, deployment branch restrictions or environment-scoped secret migration are configured.


### MobSF and dependency-scan coverage — exact PR #80 head 8687e981 — 2026-12-26

- MobSF run [51948474145](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474145) PASS: scanner pinned to verified upstream release commit `e48f780d04c4fdd38ec07c1de3d2210513f48ecd` (release tag `1.2.0`, no leading `v`); `--exit-warning` is enabled; SARIF upload completed successfully. The repository verifier requires either a `vX.Y.Z` comment or a `commit-only:` explanation, so the pin comment records the verified no-v-prefix release tag.
- MobSF's documented supported source formats include Java/Kotlin, Android XML, iOS Info.plist, Swift/Objective-C and JS/TS; it does not list C#. Therefore this scan is **not** coverage of Unity C# gameplay code, nor an Android/iOS IL2CPP binary scan. Keep Unity C# SAST and native binary/device security validation as separate gates. Upstream scope: https://github.com/MobSF/mobsfscan.
- OSV run [51948474640](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474640) reports workflow PASS, but logs say `No package sources found` / `No lockfiles found`; its no-issues report is not evidence that NuGet dependencies were checked. No `packages.lock.json` is currently tracked. Dependency audit coverage is **BLOCKED** until resolved NuGet lockfiles (or another supported, reproducible inventory) are generated, committed, and confirmed present in the OSV scan.
- `Directory.Build.props` currently sets `RestoreLockedMode=true` but the repo has no tracked NuGet lockfiles; do not describe this as deterministic dependency pinning yet. Generate and commit lockfiles for the test project after verifying the restore graph, then require locked restore in CI.
- Security run [51948474122](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474122) PASS: strict zizmor auditor no findings and Gitleaks PASS. zizmor offline mode still limits online-only audits.

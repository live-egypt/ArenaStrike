# Phase log — ingress security revalidation — 2026-12-10

## Status
**PARTIAL / BLOCKED** — repository inspection and security documentation updated. No runtime code or infrastructure changed.

## Baseline
- Repository: `live-egypt/ArenaStrike`
- PR: #4, OPEN / DRAFT, base `main`
- Branch: `import/phase2-source`
- Inspected head: `9874b27489da78dea817728a8b95ad14434f5d18`
- `main` base SHA: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`

## Findings
1. `src/ArenaStrike.Server/Program.cs` enables forwarded X-Forwarded-For and X-Forwarded-Proto processing without explicitly declaring the deployment's trusted proxy IPs/networks.
2. `/ws` has no explicit browser Origin allowlist.
3. `ConnectionManager` enforces 64 concurrent application sockets and 60 inputs/sec/player, but connection-rate and per-IP admission controls still depend on the edge proxy.
4. The repository does not identify the actual production proxy addresses, browser origins, or native-client no-Origin policy. These cannot be guessed.
5. ASP.NET Core's built-in trusted-proxy defaults mean the current code should not be described as trusting every peer. The gap is lack of explicit deployment configuration and regression coverage.

## Scope and files
- Updated `docs/SECURITY.md`: explicit P1 ingress gate, exact proxy trust requirements, browser Origin policy, separate native-client policy, and real-Kestrel test matrix.
- Updated `docs/RUNBOOK.md`: production launch blockers and required deployment inputs/evidence.
- Updated `docs/IMPROVEMENT_ROADMAP.md`: status, latest exact-head CI, unresolved reviews, and next implementation gate.
- Added this phase log.
- No changes to `ArenaStrike.Core`, server runtime code, dependencies, workflows, secrets, hosting, or production infrastructure.

## Verification evidence
- Core CI: **PASS**, run [48452642747](https://github.com/live-egypt/ArenaStrike/actions/runs/48452642747).
- Anchore SBOM: **PASS**, run [48452642959](https://github.com/live-egypt/ArenaStrike/actions/runs/48452642959). This is inventory evidence, not a vulnerability-free certification.
- Unity Mobile: **FAIL/BLOCKED**, run [48452642929](https://github.com/live-egypt/ArenaStrike/actions/runs/48452642929), license activation not configured; EditMode/PlayMode and Android/iOS builds not verified.
- Security / Hadolint / OSV-Scanner / njsscan / SecurityCodeScan: **BLOCKED / startup_failure**, runs [48452649778](https://github.com/live-egypt/ArenaStrike/actions/runs/48452649778), [48452645918](https://github.com/live-egypt/ArenaStrike/actions/runs/48452645918), [48452648441](https://github.com/live-egypt/ArenaStrike/actions/runs/48452648441), [48452647206](https://github.com/live-egypt/ArenaStrike/actions/runs/48452647206), [48452644685](https://github.com/live-egypt/ArenaStrike/actions/runs/48452644685). No job records/logs were available to identify root cause.
- Scan analyze: **FAIL**, run [48452642859](https://github.com/live-egypt/ArenaStrike/actions/runs/48452642859); exact step-level cause not yet established.
- 11/11 automated DevSkim review threads remain unresolved. No qualified networking/security specialist approval is recorded.

## Risk
Changing proxy trust or Origin behavior without knowing actual deployment addresses and client origins can either break legitimate connections or widen trust incorrectly. This phase therefore does not add guessed defaults. Origin is not authentication; native clients that omit Origin require a separate policy.

## Acceptance criteria for next phase
- Maintainer provides exact proxy IPs/CIDRs and browser origins from the approved hosting configuration.
- Native-client no-Origin behavior is explicitly decided.
- Configuration fails safely on malformed entries and does not trust arbitrary forwarded headers.
- Real-Kestrel tests prove trusted/untrusted proxy behavior, allowed/denied/malformed Origin, native no-Origin handling, connection floods, fragmentation, UTF-8, oversize payloads and slow readers.
- Security/backend specialist review is recorded.
- CI passes on the exact resulting commit.

## Next action
Implement one bounded server-ingress change after the deployment inputs are known. Keep PR #4 draft; no merge, publication, deployment, secret change, or review-thread resolution was performed.


## Documentation commit evidence

- Security gate documentation commit: `34c8a4fcb0f59ca6e7d59a74c8cb50c5840721d0`.
- Runbook ingress checklist commit: `4c3c82ec036cbc1ca05b2e602a18a1f14ea33f6e`.
- Roadmap update commit / current PR head at final inspection: `5f9771a0c328322a28f2db6f51e61c5ab97aa945`.
- Phase log creation commit: `84b24c98bed46c593afc2310e09a9e3c831a8f36`.
- PR #4 was re-fetched after the updates: still OPEN/DRAFT, base SHA unchanged, not merged. Review threads: 11 total, 11 unresolved.
- No workflow runs were returned for the documentation-only current head at final inspection. Exact-head CI status is therefore **NOT RUN / NOT YET REPORTED**, not PASS.

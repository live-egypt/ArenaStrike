# Phase log — exact-head CI and ingress revalidation — 2026-12-10

## Objective
Re-establish the live repository/PR/CI state before the next implementation slice. Record evidence and keep security-sensitive configuration changes blocked until actual deployment policy is known.

## Repository state
- Repository: `live-egypt/ArenaStrike`.
- Working branch: `import/phase2-source`.
- Inspected PR #4 head: `c3104b176cc19e21a23032b697fa0be64fde8da2`.
- PR #4: OPEN / DRAFT, base `main`, not merged.
- PR #3: OPEN, separate DXF workflow PR, not merged.
- `main`: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`.
- PR #4 contains 147 changed files. GitHub review API reports 11 inline DevSkim threads, all unresolved and current at the inspected head. The only submitted review is automated GitHub Advanced Security COMMENTED; no specialist approval is recorded.

## Exact-head CI evidence
Queried pull_request runs for `c3104b176cc19e21a23032b697fa0be64fde8da2`.

### PASS
- .NET CI [48625671702](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671702): Release build, NUnit, repository invariant verifier, and real Kestrel/WebSocket smoke passed.
- Anchore SBOM [48625671739](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671739): container build, SPDX SBOM generation, and artifact upload passed. SBOM is inventory evidence, not proof of zero vulnerabilities.
- Bearer [48625671728](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671728).
- MobSF [48625671693](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671693).
- Bandit [48625671797](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671797).
- DevSkim [48625671801](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671801).
- Codacy [48625671707](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671707).
- PSScriptAnalyzer [48625671680](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671680).
- Microsoft Defender [48625671671](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671671).
- OSSAR [48625671611](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671611).

### BLOCKED
- Unity Mobile [48625671842](https://github.com/live-egypt/ArenaStrike/actions/runs/48625671842): Core DLL build passed. The job log explicitly shows `HAS_UNITY_LICENSE=false`, `HAS_UNITY_EMAIL=false`, and `HAS_UNITY_PASSWORD=false`. The secret preflight failed; Unity EditMode/PlayMode tests were skipped, and Android/iOS jobs were skipped. No Unity test count, mobile artifact, or device result is claimed.
- Security [48625674384](https://github.com/live-egypt/ArenaStrike/actions/runs/48625674384), Hadolint [48625679872](https://github.com/live-egypt/ArenaStrike/actions/runs/48625679872), and OSV-Scanner [48625676988](https://github.com/live-egypt/ArenaStrike/actions/runs/48625676988): each completed with `startup_failure`; the GitHub Actions jobs endpoint returned an empty job list for each. Root cause is UNKNOWN / BLOCKED. No YAML, permission, runner, or code cause is asserted without evidence.

## Source findings
- `src/ArenaStrike.Server/Program.cs` blob `40e2349373fd5af6af55d29f3a4eb83563ade4ad`: forwarded headers include X-Forwarded-For and X-Forwarded-Proto but no explicit deployment-specific KnownProxies/KnownNetworks are configured. The `/ws` route checks WebSocket upgrade only and has no visible browser Origin allowlist.
- `src/ArenaStrike.Server/ConnectionManager.cs` blob `a7eb88cd4805263b4778e7768ef8ed4494db329b`: incoming complete text messages are decoded with `Encoding.UTF8.GetString` (replacement fallback); non-text messages are silently ignored. This requires explicit malformed-UTF-8/binary-frame protocol behavior and regression tests. No runtime change was made in this phase.
- `src/ArenaStrike.Server/appsettings.Production.json` contains no deployment proxy/origin values. Do not invent them.
- `docs/SECURITY.md` blob `d3cf5f3e9d0f7afeb54db92b712cdf62e0838c91` already records the ingress gate and required real-Kestrel coverage.
- `.github/workflows/contrast-scan.yml` is absent on the inspected branch (GitHub contents fetch returned 404); PR changed-file metadata records its deletion. Contrast is not an active scan and provides no security coverage.

## Risk and decision
Do not implement an allowlist with guessed proxy CIDRs or origins. Production must have explicit trusted proxies, exact browser origins, and a separate native-client no-Origin policy. Origin validation is not authentication. Keep TLS termination at a trusted reverse proxy and production clients on WSS. Keep PR #4 draft.

The next protocol slice should specify whether malformed UTF-8 and binary WebSocket messages close the connection, then add real-server tests for fragmentation, invalid UTF-8, binary frames, oversized messages, duplicate hello, disconnect races, slow readers, and reconnect. No dependency or networking framework is justified.

## Files changed in this phase
- `docs/IMPROVEMENT_ROADMAP.md`: appended exact-head CI, Unity secret-preflight, review, ingress, and protocol findings.
- `docs/PHASE_LOG_2026-12-10_EXACT_HEAD_REVALIDATION.md`: this evidence record.
- No runtime code, workflow, dependency, secret, infrastructure, review-thread state, merge, publication, or deployment was changed.

## Verification classification
- Repository/PR snapshot: PASS.
- Exact-head .NET build/tests/invariants/real WebSocket smoke: PASS (run 48625671702).
- Container build/SBOM generation: PASS (run 48625671739); no vulnerability-free claim.
- Unity EditMode/PlayMode and Android/iOS: BLOCKED by missing Unity activation secrets.
- Security/Hadolint/OSV: BLOCKED, startup_failure with zero job records; root cause unknown.
- Ingress adversarial tests: NOT RUN / NOT EVIDENCED.
- WebSocket adversarial matrix: NOT RUN / NOT EVIDENCED.
- Specialist review: NOT RUN.
- Merge/release/deployment: NOT AUTHORIZED.

## Commit
The roadmap update commit is `d53bd3b6c2989681b17c68d48e4519678bd2277c`. This phase-log file is committed separately immediately after it.

## Next action
Inspect GitHub check-suite/workflow metadata for the three startup failures. In parallel, design a narrowly scoped real-WebSocket test matrix and request backend/networking security review before ingress policy implementation. Keep all release gates closed.

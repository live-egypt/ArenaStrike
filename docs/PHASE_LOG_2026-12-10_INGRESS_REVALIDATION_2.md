# Phase log — 2026-12-10 live PR revalidation (head 547bef74)

## Objective
Refresh the source-of-truth repository evidence before further ingress implementation. Keep the source-import PR as the review boundary and avoid making code changes without a testable policy.

## Repository state
- Repository: `live-egypt/ArenaStrike`
- PR #4: OPEN, DRAFT, base `main`, head branch `import/phase2-source`.
- Inspected PR #4 head: `547bef74ed33368ab90cac98b8b69b1a300da23c`.
- `main` head: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`.
- PR #3 (DXF workflow): OPEN, separate from game changes.
- ADR-013 still limits temporary migration exceptions to these already-open PRs. No direct main write, merge, or publication was performed.

## Source inspection
- `src/ArenaStrike.Server/Program.cs` blob `40e2349373fd5af6af55d29f3a4eb83563ade4ad`: `UseForwardedHeaders` enables X-Forwarded-For and X-Forwarded-Proto without an explicit trusted proxy/network allowlist. The `/ws` route checks only that the request is a WebSocket request; no browser Origin allowlist is visible.
- `src/ArenaStrike.Server/ArenaStrike.Server.csproj` blob `de99b33fc7ce1c48dd73b3a38583f102d7388ce9`: server uses ASP.NET Core framework plus Core; no additional package is currently required or justified.
- `tests/ArenaStrike.Tests/ArenaStrike.Tests.csproj` blob `2210da225a27a2f7537baa67245f97bc3e34ead6`: existing NUnit project covers Core only and explicitly avoids a TestHost dependency; server networking is exercised by the real-server smoke harness.
- `docs/SECURITY.md` blob `050b10f49bf70656d95e4fb933ee0ff187015271`: production WSS at TLS-terminating proxy is required; app-level concurrent connection cap is 64, while connection-attempt/aggregate rate controls remain proxy responsibilities.
- `docs/DECISIONS.md` blob `ea867b8f34d91339266433cc005490923d3265cb`: ADR-001/013 constrain branch policy; no new networking stack or dependency is warranted for this ingress fix.

## CI snapshot for exact head
Queried pull_request runs for `547bef74ed33368ab90cac98b8b69b1a300da23c`:
- **PASS** Core CI: [48440330413](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330413).
- **IN PROGRESS at inspection** Unity Mobile: [48440330500](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330500). No Unity/mobile pass is claimed.
- **PASS** Bandit [48440330494](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330494), Codacy [48440330481](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330481), Bearer [48440330575](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330575), PSScriptAnalyzer [48440330439](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330439), MobSF [48440330432](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330432), DevSkim [48440330428](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330428).
- **IN PROGRESS at inspection** Microsoft Defender [48440330401](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330401) and OSSAR [48440330455](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330455).
- **FAIL / startup_failure** Security [48440333025](https://github.com/live-egypt/ArenaStrike/actions/runs/48440333025), Hadolint [48440335691](https://github.com/live-egypt/ArenaStrike/actions/runs/48440335691), OSV-Scanner [48440339292](https://github.com/live-egypt/ArenaStrike/actions/runs/48440339292), njsscan [48440337463](https://github.com/live-egypt/ArenaStrike/actions/runs/48440337463), SecurityCodeScan [48440341271](https://github.com/live-egypt/ArenaStrike/actions/runs/48440341271).
- **FAIL** Scan analyze workflow [48440330510](https://github.com/live-egypt/ArenaStrike/actions/runs/48440330510); underlying job/log analysis is still required before assigning a root cause.

## Review state
- PR #4 has 11 review threads, all unresolved.
- Recorded review submission is automated GitHub Advanced Security **COMMENTED** only.
- CodeRabbit explicitly skipped automatic review because the PR is draft. No qualified networking/security/Unity/QA specialist approval is recorded.

## Findings and risk
The ingress finding is security-sensitive. Trusting arbitrary forwarded headers can let untrusted clients influence the server's perceived client address/scheme. Accepting browser WebSocket connections without an Origin policy can expose browser-based cross-site WebSocket abuse. However, blindly requiring Origin would reject native clients that may omit it; allowing all missing-Origin requests without a distinct policy is also unsafe. Production proxy addresses and browser origins are not known and must not be fabricated.

The next code slice must therefore:
1. Define configuration for explicit trusted proxies/networks and browser origins, with production-safe behavior when values are absent.
2. Keep native-client handling explicit and separately tested; do not treat a missing Origin as proof of a trusted native client.
3. Extend the actual Kestrel/WebSocket smoke harness for trusted/untrusted forwarded headers and allowed/denied/missing Origin cases.
4. Preserve local development without making insecure defaults acceptable in production.
5. Avoid new packages and changes to Core.
6. Obtain actual security/backend specialist review before closing the ingress gate.

## Verification classification
- Repository/PR snapshot: **PASS**.
- .NET Core CI on exact inspected head: **PASS** (run 48440330413).
- Unity/mobile: **BLOCKED / IN PROGRESS at snapshot**; licensing and final run evidence remain unverified.
- Security coverage: **FAIL / PARTIAL**; several scans passed, five scanners failed at startup, two were still running, and Scan analyze failed.
- Ingress adversarial tests: **NOT RUN / NOT EVIDENCED**.
- 11 automated review threads: **OPEN / UNRESOLVED**.
- Qualified specialist review: **NOT RUN**.
- Merge/release/deployment: **NOT AUTHORIZED**.

## Files changed in this documentation-only slice
- `docs/IMPROVEMENT_ROADMAP.md`: appended exact-head CI/review snapshot and next ingress acceptance gate.
- `docs/PHASE_LOG_2026-12-10_INGRESS_REVALIDATION_2.md`: this evidence record.

## Commit and tests
- Roadmap commit: `8865594170bcf5e856c5f1f8c3a5cfb878f46b67`.
- Documentation-only change; no local .NET build, tests, smoke, workflow lint, or Unity tests were executed by this chat action. CI triggered by the new commit must be inspected separately.

## Next step
Implement the smallest ingress policy slice on PR #4 only after reviewing the smoke harness and selecting explicit configuration semantics. Keep Unity/mobile blocked until a supported licensed runner exists.
# Phase log — 2026-12-10 repository revalidation and next-step triage

## Objective
Revalidate the live import PR before further implementation, preserve the migration boundary, and record the highest-priority unblocked work without making unsupported security or test claims.

## Repository snapshot
- Repository: `live-egypt/ArenaStrike`
- Target review branch: `import/phase2-source`
- PR: [#4 — Import ArenaStrike Phase 2 source and hardening](https://github.com/live-egypt/ArenaStrike/pull/4)
- PR state: OPEN, DRAFT; base `main`; mergeable reported by GitHub.
- PR head SHA: `a09ed5909d43c9761078733bdb54c75d40c0e773`
- Main SHA: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`
- Separate PR #3 (DXF verifier) remains OPEN and is not part of this game-code work.
- Existing migration branches remain the only temporary branch exceptions under ADR-013.

## Evidence inspected
- `docs/DECISIONS.md` (blob `ea867b8f34d91339266433cc005490923d3265cb`): ADR-001 and ADR-013 prohibit direct main changes and restrict temporary migration branches to PR #3/#4.
- `src/ArenaStrike.Server/Program.cs` (blob `40e2349373fd5af6af55d29f3a4eb83563ade4ad`): forwarded headers are enabled without an explicit KnownProxies/KnownNetworks allowlist; no WebSocket Origin policy is visible at the endpoint.
- `src/ArenaStrike.Server/Connection.cs` (blob `7dbe8e192d01b9c82c2aa8dc7096e27b7c5f35f3`): bounded outbound channel (capacity 4, DropOldest), a separate welcome slot, atomic pending-join guard, and lifecycle locking are present. These are implementation observations, not proof of complete race safety.
- `src/ArenaStrike.Server/ConnectionManager.cs` (blob `a7eb88cd4805263b4778e7768ef8ed4494db329b`): application-level concurrent socket cap is 64; receive path and lifecycle require further real-WebSocket edge-case coverage.
- `tools/smoke-test.py` (blob `d6b3f5d16e6009120c8da31275c8004714995de9`) covers handshake, pre-hello silence, pending-join disconnect, duplicate hello, welcome and subsequent protocol checks. It does not establish coverage for fragmentation, invalid UTF-8, binary frames, oversized payloads, slow readers, or reconnect races.
- `tools/smoke-test.sh` (blob `98308dd0802fe96a5f8eba735de5a08e2d9fbc24`) runs the real server and smoke client.
- PR #4 has 11 review threads; all 11 remain unresolved. They are automated DevSkim comments across Android manifest, server, Unity client/tests and smoke tooling. No thread was auto-resolved.
- Recorded review submission: automated GitHub Advanced Security COMMENTED only; no qualified specialist approval was found in the review list.

## CI evidence and status
Queried GitHub Actions runs for PR head `a09ed5909d43c9761078733bdb54c75d40c0e773` (pull_request event):
- **PASS** Core CI: run [48431813409](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813409).
- **FAIL / BLOCKED by licensing** Unity Mobile: run [48431813457](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813457); Unity licensing/test execution is not proven, and Android/iOS outputs are not accepted as verified builds.
- **PASS** individual scan runs: Bandit [48431813363](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813363), PSScriptAnalyzer [48431813377](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813377), Codacy [48431813399](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813399), DevSkim [48431813483](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813483), Bearer [48431813537](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813537), MobSF [48431813426](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813426), Microsoft Defender [48431813391](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813391), OSSAR [48431813341](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813341).
- **FAIL (startup_failure)** Security [48431822410](https://github.com/live-egypt/ArenaStrike/actions/runs/48431822410), Hadolint [48431818998](https://github.com/live-egypt/ArenaStrike/actions/runs/48431818998), OSV-Scanner [48431820381](https://github.com/live-egypt/ArenaStrike/actions/runs/48431820381), njsscan [48431817308](https://github.com/live-egypt/ArenaStrike/actions/runs/48431817308), SecurityCodeScan [48431815518](https://github.com/live-egypt/ArenaStrike/actions/runs/48431815518).
- **FAIL (configuration/placeholder)** Contrast [48431813450](https://github.com/live-egypt/ArenaStrike/actions/runs/48431813450); prior run evidence identifies placeholder artifact path and missing organization configuration. This is not a confirmed source vulnerability.
- These runs are tied to the recorded head SHA; no claim is made that they are newer than that commit.

## Scope and decisions
No application code, workflow, dependency, security finding, branch protection, or release configuration was changed in this phase.
No review thread was resolved. No PR was merged. No action was taken on `main`.

The most important engineering blocker remains ingress trust: forwarded headers are consumed without explicit trusted proxy configuration, and the WebSocket endpoint has no visible Origin policy. This must be addressed with explicit configuration and integration tests; do not infer client identity from arbitrary forwarded headers. Because it affects network security and production ingress, implement only as a small, reviewed change with security/backend specialist review. Do not invent proxy addresses or production domains.

## Verification classification
- Repository/PR state inspection: **PASS** (GitHub API snapshot).
- Core CI on recorded head: **PASS** (run 48431813409).
- Unity EditMode/PlayMode and Android/iOS build: **BLOCKED** (license/runner evidence absent).
- Full security coverage: **FAIL / PARTIAL** (some scans pass; five startup failures and Contrast configuration failure remain).
- WebSocket adversarial matrix (fragmentation, UTF-8, binary, oversize, slow-reader, reconnect races): **NOT RUN / NOT EVIDENCED**.
- Qualified specialist review: **NOT RUN**.
- Merge/release/deployment: **NOT AUTHORIZED**.

## Acceptance criteria for the next implementation slice
1. Define explicit trusted proxy configuration without trusting arbitrary forwarded headers.
2. Define browser Origin allowlist behavior and a separately documented native-client policy.
3. Add integration tests for trusted/untrusted proxy headers, allowed/denied browser origins, and native clients.
4. Preserve local development behavior without making insecure defaults valid for production.
5. Run Core CI and the real WebSocket smoke test; record security scan outcomes separately.
6. Obtain an actual security/backend specialist review before closing the ingress gate.

## Next action
Inspect the existing configuration and test harness, then prepare a minimal ingress policy change with safe defaults and tests on the authorized PR #4 branch. Keep Unity/mobile work BLOCKED until a supported licensing environment exists.
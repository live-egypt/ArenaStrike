# Phase log — exact-head CI revalidation — 2026-12-10

## Objective
Recheck the live repository state and record CI, review, Unity activation, and protocol blockers for the exact current PR head. This is a documentation/evidence phase; no runtime behavior is changed.

## Repository state
- Repository: `live-egypt/ArenaStrike`.
- Branch: `import/phase2-source`.
- Starting head verified before documentation write: `53ed9ce649f30a26301c4bc85f77c90121d12154`.
- PR #4: OPEN / DRAFT, base `main`, not merged.
- PR #3: OPEN, independent DXF workflow PR, not merged.
- No merge or release authorization was exercised.

## Exact-head evidence
- **PASS** .NET CI [48637344076](https://github.com/live-egypt/ArenaStrike/actions/runs/48637344076): Release build, tests, repository invariants, and Kestrel/WebSocket smoke job completed successfully.
- **PASS** Anchore SBOM [48637343858](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343858): SBOM/container job completed; this does not prove zero vulnerabilities.
- **PASS (execution only; findings open)** DevSkim [48637343638](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343638) reports 11 new alerts. The PR has 11 unresolved current inline threads.
- **PASS (execution)** Bandit [48637343939](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343939), Bearer [48637343843](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343843), MobSF [48637343919](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343919), Codacy [48637343758](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343758), OSSAR [48637343681](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343681), and PSScriptAnalyzer [48637343719](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343719).
- **BLOCKED** Unity Mobile [48637343950](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343950): Core DLL build passed; secret validation failed; EditMode/PlayMode skipped; Android/iOS skipped. Missing secret names are UNITY_LICENSE, UNITY_EMAIL, UNITY_PASSWORD. Values were not accessed.
- **BLOCKED / UNKNOWN ROOT CAUSE** Security [48637349918](https://github.com/live-egypt/ArenaStrike/actions/runs/48637349918), OSV-Scanner [48637352397](https://github.com/live-egypt/ArenaStrike/actions/runs/48637352397), and Hadolint [48637347287](https://github.com/live-egypt/ArenaStrike/actions/runs/48637347287): all `startup_failure`, zero jobs returned, no actionable error in exposed run metadata.
- **IN PROGRESS at snapshot** Microsoft Defender for DevOps [48637343706](https://github.com/live-egypt/ArenaStrike/actions/runs/48637343706); no final status claimed.

## Review and source findings
- 11/11 DevSkim inline threads are unresolved and current at the exact head. Only an automated COMMENTED review exists; no qualified security/networking specialist approval is recorded.
- `Program.cs` uses forwarded headers without deployment-specific trusted proxy values and accepts WebSocket upgrades without an explicit browser Origin allowlist.
- `ConnectionManager.cs` decodes text using replacement-fallback UTF-8 and ignores non-text frames. Existing tests are under `tests/ArenaStrike.Tests`; no dedicated server WebSocket integration test project was found.
- `appsettings.Production.json` does not supply actual proxy CIDRs, browser origins, or native-client no-Origin policy. Do not invent them.

## Decisions and risks
- Do not weaken or suppress DevSkim findings. Review each finding against its exact source context; distinguish development/test localhost references from production endpoints with evidence.
- Do not change WebSocket malformed UTF-8 or binary-frame behavior without an explicit protocol close/error policy and regression tests against a real Kestrel WebSocket endpoint.
- Do not implement trusted-proxy or Origin allowlists using guessed deployment values.
- Keep PR #4 draft and all release gates closed.

## Verification classification
- Repository/PR/CI snapshot: PASS.
- .NET CI: PASS (48637344076).
- SBOM generation: PASS (48637343858), inventory only.
- Unity tests/mobile builds: BLOCKED by missing Unity activation secrets.
- Security/OSV/Hadolint startup: BLOCKED; root cause unknown.
- DevSkim: executed, 11 unresolved findings.
- WebSocket adversarial tests, ingress tests, cross-runtime deterministic replay, device tests, load/soak: NOT RUN / NOT EVIDENCED.
- Specialist review: NOT RUN.
- Merge/release/deployment: NOT AUTHORIZED.

## Files changed
- `docs/IMPROVEMENT_ROADMAP.md`: exact-head CI/review/source recheck appended.
- `docs/PHASE_LOG_2026-12-10_EXACT_HEAD_CI_RECHECK.md`: this evidence record.
- No source code, workflow, dependency, secret, or infrastructure change.

## Next phase
1. Diagnose startup_failure from GitHub Actions run/check-suite diagnostics; do not guess.
2. Triage all 11 DevSkim findings with source evidence and qualified review.
3. Specify WebSocket close/error semantics and add real-Kestrel regression coverage before modifying receive-loop behavior.
4. Obtain Unity Personal activation secrets through repository Settings, never chat, then rerun Unity tests and mobile builds.
5. Keep PR #4 open and draft until all required evidence and human approval exist.

# ArenaStrike — Engineering Execution Plan

**Status:** Active, evidence-driven plan  
**Baseline commit:** `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1`  
**Default/integration branch:** `main`  
**Last verified repository snapshot:** 2026-12-11  
**Authority:** `docs/DECISIONS.md` is the only architectural decision record.

## 1. Operating model

- `main` is the only permanent branch. Short-lived PR branches are permitted only as temporary review workspaces and must be deleted after merge/closure. Do not delete a branch while an open PR depends on it.
- One bounded work package at a time. Every package has an owner, paths, tests, acceptance evidence, rollback and dated phase log.
- Never merge a change before its own required checks pass. A successful earlier SHA is not evidence for a newer SHA.
- Do not dismiss automated findings or mark specialist review complete without a recorded disposition.
- External agents and generated outputs are untrusted until reviewed. Give each specialist a narrow brief and no production secrets.
- Do not use CI automation as a substitute for a qualified human review of networking, security, simulation, Unity/mobile, legal/licensing, or release-critical decisions.
- Do not expose player data, secrets, private repository credentials or unreleased commercial information to external generation providers.

## 2. Current repository facts

- PR #4 was merged into `main` on 2026-12-10. Merge commit: `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1`.
- The imported source PR had 11 unresolved DevSkim review threads at merge time. They are now historical findings to re-triage against the merged tree, not proof that the current code is vulnerable or safe.
- The branch search currently returns multiple open-PR branches in addition to `main`. The repository ADR says `main` is the only permanent branch; cleanup must follow PR disposition, not delete active PR heads.
- PR search returned 11 open PRs: three game/code changes, one DXF/CAD workflow, and seven Dependabot updates. Each needs current diff, base/head, CI and dependency compatibility review before merge or closure.
- Main commit CI run `48675452681`: PASS. The CI job includes Release build, tests, repository invariants, asset catalog validation and real server/protocol smoke.
- Main commit Unity run `48675452761`: FAIL at Unity license preflight. The log explicitly reports all three Unity Actions secrets absent; Unity Editor tests did not run and Android/iOS jobs were skipped.
- Main commit Frogbot run `48675452633`: FAIL because `JF_URL` is unset. The workflow also had broad write permissions, `ubuntu-latest`, and a mutable checkout tag; bounded correction is required.
- Main commit Security, OSV-Scanner and Hadolint runs `48675454887`, `48675456352`, `48675457948`: STARTUP_FAILURE with zero jobs exposed by the connector. Root cause is UNKNOWN; do not attribute this to YAML or source without diagnostics.
- Other recorded scans on the merge commit completed successfully (including Defender, OSSAR, Bearer, Codacy, Bandit, MobSF, DevSkim, PSScriptAnalyzer and Syft). Successful execution does not mean zero findings or complete security coverage.
- Branch protection endpoint returned 403 to the connected GitHub integration; rulesets API returned an empty list. Protection configuration is therefore NOT VERIFIED, not proven absent.
- Asset catalog contains 35 concept records across 10 categories. It contains no production models/audio/textures; its 2,654,208 figure is a theoretical upper bound before compatibility filtering.

## 3. Priority sequence and exit gates

### P0-A — Repository governance and branch hygiene
1. Inventory every open PR and map its head branch, base SHA, changed files, review comments and latest checks.
2. Classify each PR: merge-ready, fix-required, stale/superseded, or close-with-rationale.
3. Merge only after exact-head CI and required reviews pass; delete its head branch after merge. Close stale PRs only with a recorded rationale, then delete their branch.
4. Keep `main` as the sole permanent branch. Use one temporary PR branch at a time.
5. Verify branch protection through repository-owner settings because the connected API cannot read it.
**Exit:** only `main` remains after all open PRs are resolved; required review/status/conversation rules are independently verified.

### P0-B — CI and toolchain reliability
1. Preserve the green .NET build/test/invariant/real-wire smoke job as the baseline.
2. Diagnose startup failures for Security, OSV-Scanner and Hadolint using GitHub Actions check-suite diagnostics; do not mask failures with `continue-on-error`.
3. Keep optional vendor tools conditional on their required account configuration and use least-privilege permissions.
4. Configure Unity Personal secrets in GitHub Settings, never in chat or files. Then verify non-zero EditMode and PlayMode test counts.
5. Verify the pinned Unity editor image and modules for the exact project version. Build Android IL2CPP and iOS Xcode export only after Unity tests pass.
**Exit:** exact-head CI green; security scanners execute; Unity Editor tests pass; mobile artifacts are inspected and reproducible.

### P0-C — WebSocket protocol and lifecycle security
1. Re-audit every existing review finding against current source and distinguish test-only localhost from production endpoints.
2. Add real-Kestrel regression tests for fragmented messages, strict UTF-8, binary frames, malformed JSON, oversized messages, duplicate hello, pending-join disconnect, reconnect, slow readers, bounded queues and disconnect races.
3. Preserve one socket → at most one player and one authoritative server tick.
4. Never weaken validation or suppress scanner rules to obtain a green check.
**Exit:** adversarial WebSocket suite passes against the actual endpoint and findings have evidence-backed dispositions.

### P0-D — Ingress and identity design
1. Obtain exact proxy IP/CIDR values from the selected hosting topology and exact browser origins from the shipped client/web distribution.
2. Decide a separate native-client no-Origin policy; Origin is not authentication.
3. Implement trusted forwarded headers, exact browser Origin allowlist, native policy, handshake/idle limits, connection and bandwidth budgets at edge and app.
4. Design authentication/identity and abuse controls before any public competitive release.
5. Add real-Kestrel tests for trusted/untrusted proxies and every Origin/native admission path.
**Exit:** no guessed proxy/origin values; all ingress tests pass; security specialist signs off.

### P1-A — Determinism and fairness
1. Define deterministic replay fixtures with explicit seed, initial state, tick and input stream.
2. Produce stable state hashes and compare .NET with Unity/IL2CPP.
3. Add property/scenario tests for collision edges, spawn contention, simultaneous events, reload interruption, projectile order and bot roles.
4. Measure RTT/jitter/loss before tuning interpolation or considering lag compensation.
**Exit:** cross-runtime replay hashes match and a simulation/network specialist reviews the evidence.

### P1-B — Art and content production
1. Produce original, modular concept and blockout batches; use fal for bounded concept/media generation only after model/endpoint, cost and output format are reviewed.
2. Keep generated images as concept references; images are not rigged models or Unity-ready assets.
3. Create editable Blender source and reproducible GLB exports. Validate GLB with Khronos glTF Validator and import into the exact pinned Unity editor.
4. Record per-file author/provider/model/prompt, source, license/terms, modification, generation date, SHA-256 and review disposition.
5. Obtain legal/provenance review for every third-party asset; do not infer a whole site's license from a pack or search result.
6. Measure topology, texture, material, skeleton, animation, draw-call and memory budgets on real devices. No visual design axis changes gameplay.
**Exit:** art direction, provenance, technical art, Unity import, visual QA and mobile profiling all pass.

### P1-C — Mobile performance and accessibility
- Test low/mid/high Android hardware and supported iOS devices.
- Measure frame-time percentiles, CPU/GPU, GC, memory, thermal, battery, startup and network bytes.
- Test touch/multitouch, safe areas, background/resume, Arabic RTL and production WSS.
**Exit:** real-device evidence and QA sign-off, not Editor-only estimates.

### P1-D — Operations and release readiness
- Configure TLS/WSS reverse proxy, trusted proxy policy, observability, alerting, incident response, backups/restore where persistence exists, and rollback.
- Build immutable container images and record digests; never use `:latest`.
- Run load/soak and failure-recovery exercises.
- Public competitive launch remains blocked until identity, authentication, abuse controls, monitoring, device tests, incident plan, specialist reviews and explicit owner approval are complete.
**Exit:** documented launch review with no open P0/P1 blockers and explicit human release authorization.

## 4. External specialist review map

| Discipline | Review package | Required evidence |
|---|---|---|
| Network/security | WebSocket lifecycle, Origin, proxy trust, flood/backpressure | Threat model, real-Kestrel tests, code review |
| Deterministic simulation | Tick, integer math, replay hashes, bot fairness | Cross-runtime fixtures and state-hash report |
| Unity/mobile | IL2CPP, Editor tests, import, thermal/battery | Android/iOS artifacts and device profiler captures |
| Technical art | Blender source, GLB, rigs, LOD, materials | Validator report, import log, budgets |
| Rights/licensing | Generated and third-party asset provenance | Per-asset license record and restrictions |
| QA/SRE | Load, soak, recovery, monitoring | Reproducible run report and incident exercise |

No named external expert has yet been contracted or reviewed this repository. Public documentation and community guidance are references, not endorsements or human approvals.

## 5. Research references

- OWASP WebSocket Security Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html
- Microsoft ASP.NET Core WebSockets: https://learn.microsoft.com/en-us/aspnet/core/fundamentals/websockets?view=aspnetcore-10.0
- GitHub protected branches: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches
- Unity 6 profiling tools: https://docs.unity.cn/6000.0/Documentation/Manual/performance-profiling-tools.html
- GameCI Test Runner: https://game.ci/docs/github/test-runner/
- Blender Studio asset pipeline: https://studio.blender.org/tools/pipeline-overview/introduction
- Khronos glTF 2.0 registry: https://registry.khronos.org/glTF/
- Khronos glTF Validator: https://github.com/KhronosGroup/glTF-Validator
- Poly Haven license: https://polyhaven.com/license
- Quaternius Asset License: https://quaternius.com/license.html

## 6. Session completion contract

At the end of each active work session:
- record the exact base/head SHA and all run IDs;
- classify each check PASS / FAIL / BLOCKED / NOT RUN;
- list files changed and commit/PR URLs;
- list unresolved risks and required human decisions;
- identify the single next bounded work package.

A chat session cannot execute continuously between messages. Scheduled workflows are finite checks, not an autonomous engineer. Continue from the latest repository evidence at the next session.

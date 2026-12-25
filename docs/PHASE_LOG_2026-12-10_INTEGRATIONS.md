# Phase log — 2026-12-10 ChatGPT and project integration inventory

## Objective
Establish a safe, evidence-based integration plan covering Unity packages/plugins, GitHub automation and security tooling, ChatGPT-connected developer apps, design/research/content tools, and possible operations integrations.

## Repository state before this slice
- Repository: `live-egypt/ArenaStrike`
- PR #4: OPEN, DRAFT, base `main`, head branch `import/phase2-source`.
- Pre-change head: `5353f47cb52e6576dca8bd05d6144a45db2a6705`.
- `main`: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`.
- PR #4 remains the existing migration/review boundary. No direct `main` write, merge, or release action was performed.

## Source inspection
- `UnityClient/Packages/manifest.json`: empty `dependencies` and `scopedRegistries`; no Unity package is currently declared.
- `UnityClient/Assets/Plugins/README.md`: documents only the generated `ArenaStrike.Core.dll`, built from the single Core source tree; no third-party runtime plugin is declared there.
- `docs/DECISIONS.md`: ADR-002 through ADR-010 protect shared deterministic Core, single networking/serialization authority, server authority, no persistence in v1, reverse-proxy TLS, and CI release gates. ADR-013 limits the temporary import branch to the existing migration PR.
- Existing repository includes numerous GitHub Actions security and quality workflows. Their presence alone does not prove successful execution or unique coverage.

## Changes made
- Added `docs/INTEGRATIONS.md`: integration catalogue, admission checklist, ChatGPT developer-tool boundary, data/permission policy, current baseline, and next implementation slices.
- Added ADR-015 to `docs/DECISIONS.md`: ChatGPT-connected apps are developer-side only; no new runtime SDK, Unity package, database, hosting service, or in-game AI service is approved without a separate evidence-backed ADR and human approval.
- Updated `docs/IMPROVEMENT_ROADMAP.md` with the integration program and explicit blockers.

## CI snapshot for pre-change head
Queried pull_request runs for `5353f47cb52e6576dca8bd05d6144a45db2a6705`:
- Core CI: **PASS** (run 48440554950).
- Several scanners passed, including Codacy, OSSAR, MobSF, Bandit, Bearer, PSScriptAnalyzer, DevSkim, and Microsoft Defender.
- Security, OSV-Scanner, njsscan, Hadolint, and SecurityCodeScan: **FAIL / startup_failure**.
- Scan analyze workflow: **FAIL**.
- Unity Mobile Build: **FAIL**.
- These are pre-change-head results and do not verify the documentation commits.

## CI snapshot for documentation commit
- New head: `9cce67d30a06f1ac703c426cd6c355d2284b90b3`.
- At inspection, Core CI and several scans were **IN PROGRESS/QUEUED**; njsscan, OSV-Scanner, Hadolint, Security, and SecurityCodeScan were **FAIL / startup_failure**.
- Unity Mobile Build was **IN PROGRESS** at the snapshot. No mobile build pass is claimed.
- Run set: [GitHub Actions for commit 9cce67d](https://github.com/live-egypt/ArenaStrike/actions).

## Verification classification
- Repository/PR state inspected: **PASS**.
- Unity manifest/plugin inventory: **PASS** (inventory only).
- Integration registry and ADR-015 committed: **PASS**.
- .NET build/tests for this documentation-only slice: **NOT RUN locally**.
- Exact-head CI: **IN PROGRESS / QUEUED at inspection**, with several independent workflow startup failures; no aggregate green claim.
- Unity Android/iOS artifacts: **BLOCKED / NOT VERIFIED** (license and actual artifacts not confirmed).
- ChatGPT provider account connections: **NOT VERIFIED**; tool visibility in this session does not prove external account authorization.
- Qualified specialist review: **NOT RUN**.
- Merge, publication, deployment, infrastructure change, and secret changes: **NOT AUTHORIZED / NOT PERFORMED**.

## Risks and constraints
- Do not install every ChatGPT app as a game dependency. Most are developer-side tools and must remain outside the shipped game.
- Do not add Supabase or another persistence service while ADR-007 remains active.
- Do not add networking engines, serializers, runtime SDKs, or Unity packages without a separate ADR and compatibility/performance evidence.
- ChatGPT-connected tools must not receive player credentials, private player data, production secrets, or authority over gameplay outcomes.
- Existing workflow failures require job-log/root-cause review before consolidation or suppression. Do not disable checks to obtain a green dashboard.

## Next steps
1. Audit each GitHub workflow: trigger, permissions, pinned action SHA, data exposure, coverage, duplication, exact-head result, and owner.
2. Inspect startup-failure logs and repair root causes before changing workflow coverage.
3. Audit Unity plugin/asset provenance, licenses, IL2CPP and platform compatibility before selecting any package.
4. Connect optional design/QA tools only after the user explicitly authorizes the relevant provider account and scopes.
5. Keep PR #4 open and draft until required checks, unresolved review comments, specialist reviews, and maintainer approval are complete.


## Live connected-tool inventory refresh — 2026-12-10

### Repository and PR state before this documentation commit
- Repository: live-egypt/ArenaStrike (public).
- Default branch: main at 68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8.
- Working branch: import/phase2-source.
- PR #4: OPEN, DRAFT, base main, head 8b53f9623549eded63e18bd9f1a172b1b4d1c9dc; 97 commits and 133 changed files. No merge was performed.
- PR #3 remains OPEN as a separate DXF workflow change.
- GitHub repository permissions visible to this session: admin, maintain, push, pull, and triage. No direct main update was performed.
- PR #4 has 11 inline review threads. The normalized thread response did not include resolved-state fields, so this refresh does not claim their resolution state. CodeRabbit explicitly commented that the draft PR had not been reviewed automatically and requested a manual review. The recorded review submission was an automated GitHub Advanced Security COMMENTED review; no qualified human specialist approval was found.

### Tool inventory and permission boundary
- The ChatGPT tool environment exposed 52 provider/tool namespace families during this session.
- Project-relevant families include GitHub and supervised coding agents; Browser/Browser Use, Firecrawl, Parallel, Consensus, and TinyFish for research; Figma and 3D/content tools for authoring and asset inspection; Airtable/Coda/Todoist/Automations/Fireflies for QA and project tracking; Descript for approved media; and Render/Vercel/Supabase/WebsitePublisher/Wix for evaluation only.
- Exact provider routing, use cases, and restrictions are recorded in docs/INTEGRATIONS.md.
- GitHub repository access was verified. Other provider account states, OAuth scopes, workspace IDs, and write permissions were **NOT VERIFIED** individually. No other provider was called and no data was sent to those providers in this slice.

### CI evidence on the pre-change head 8b53f9623549eded63e18bd9f1a172b1b4d1c9dc
Queried GitHub Actions pull_request runs for the exact head:

- **PASS — 10 runs:** CI (48542435349), Anchore Syft SBOM scan (48542435350), Bandit (48542435398), Codacy Security Scan (48542435437), PSScriptAnalyzer (48542435460), Bearer (48542435459), DevSkim (48542435382), MobSF (48542435451), OSSAR (48542435444), Microsoft Defender For Devops (48542435288).
- **FAIL — 2 runs:** Scan analyze workflow (48542435370), Unity Mobile Build (Android 12+ & iOS) (48542435310).
- **STARTUP_FAILURE — 5 runs:** Security (48542445704), njsscan sarif (48542443478), SecurityCodeScan (48542441443), Hadolint (48542437351), OSV-Scanner (48542439425).

These are workflow-level conclusions only. The two failing job logs were not re-read in this slice, and startup failures are not clean security scans. The prior phase logs retain the earlier evidence about the Unity licensing configuration blocker. This new documentation commit must receive its own exact-head CI check; these results do not validate it.

### Changes in this slice
- Expanded docs/INTEGRATIONS.md with the live-session tool routing snapshot, task-to-provider mapping, and per-category data/permission boundaries.
- Updated docs/IMPROVEMENT_ROADMAP.md with cross-cutting integration enablement acceptance criteria and next actions; no gameplay phase was marked complete.
- Updated AGENTS.md with mandatory tool selection, agent review, privacy, and infrastructure restrictions.
- Updated docs/CHATGPT_PROJECT_INSTRUCTIONS_AR.md with Arabic project instructions for using connected ChatGPT tools safely. The file is a copy source; this repository change does not automatically modify the ChatGPT Project settings UI.

### Verification classification
- Repository/branch/PR/current-head inspection: **PASS**.
- GitHub repository access: **PASS** (repository-level access only).
- Session tool namespace inventory: **PASS** (52 families visible in the current session).
- Other provider authentication/scopes/workspace access: **NOT VERIFIED**.
- Integration registry and policy documentation update: **PENDING COMMIT** at log authoring time.
- .NET build/tests and Unity tests/build for this documentation-only slice: **NOT RUN**.
- CI for the resulting documentation commit: **NOT RUN at log authoring time**; exact-head run must be checked after push.
- Asset creation/import, QA workspace writes, email, API-key setup, and infrastructure operations: **NOT RUN / NOT AUTHORIZED**.
- Specialist review: **NOT RUN**.
- Merge, release, deployment, infrastructure changes, and secret changes: **NOT AUTHORIZED / NOT PERFORMED**.

### Risks and next actions
1. Keep PR #4 in draft until its required CI, review threads, specialist reviews, and explicit maintainer approval are addressed.
2. Inspect current run logs for Scan analyze and Unity Mobile Build; do not infer causes from workflow names.
3. Repair the five startup-failure workflows at their configuration/permission root cause; do not silence or remove scanners to make CI green.
4. Verify each provider's connection and least-privilege scopes immediately before the first task that needs it.
5. Start with one concrete project task per provider; do not create duplicated QA systems or connect runtime infrastructure without an approved ADR.

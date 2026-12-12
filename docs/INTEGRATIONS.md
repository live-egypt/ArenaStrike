# ArenaStrike integration registry

## Purpose and boundary

This document inventories optional development, quality, content, and operations integrations for ArenaStrike. It does **not** authorize adding every available service, SDK, Unity package, or ChatGPT app to the shipped game.

ChatGPT-connected apps/tools are developer-side capabilities used from an authorized ChatGPT session. They are not automatically installed in the repository, available to every project member, or callable by the mobile/desktop game client. Any in-game service requires a separate product requirement, threat model, ADR, server-side adapter, privacy review, and explicit release gate.

## Non-negotiable architecture boundaries

- `ArenaStrike.Core` remains deterministic, integer-only, dependency-free, and isolated from Unity, sockets, clocks, SDKs, and external services.
- `ArenaStrike.Server` remains the sole gameplay authority. No ChatGPT tool or external service may decide hit, damage, ammunition, death, match outcomes, or simulation ticks.
- `UnityClient` consumes the existing protocol and remains presentation/input/platform integration only.
- Developer integrations run outside the gameplay hot path. Credentials stay in the provider's secret store or approved CI secret store; never in source, Unity assets, client builds, logs, or prompts.
- Integrations are opt-in, least-privilege, auditable, revocable, and fail closed for privileged actions.
- No new package, service, networking framework, serializer, database, or runtime SDK is admitted without a new ADR in `docs/DECISIONS.md`.

## Integration catalogue

| Domain | Candidate integration / capability | Intended ArenaStrike use | Admission status |
|---|---|---|---|
| Source control | GitHub (repository, PRs, issues, Actions, code search) | Source review, branch/PR state, CI evidence, release checklist | Available through connected ChatGPT tooling in this session; permissions still govern writes |
| Code assistance | CodeAgent, Coder, Lovable, Vercel | Draft or review isolated tooling/UI changes; never bypass repository review | Optional; project owner must authorize repository access |
| Design | Figma | UI flows, HUD, menus, accessibility and design handoff | Optional; connect only when design work is approved |
| Data/workspace | Airtable, Coda | QA matrix, asset inventory, defect triage, release evidence | Optional; no gameplay state or player PII without separate approval |
| Backend platform | Supabase | Future identity/persistence evaluation only | NOT ADMITTED to runtime; ADR-007 says no persistence in v1 |
| Research | Consensus, Firecrawl, Parallel and web research | Technical literature, vendor/license/security research | Developer-side only; findings require source verification |
| 3D/content | Spline, Flatma, WebCAD, to3D, MolViewer, anatomy/3D tools | Prototypes, reference assets, geometry inspection | Optional authoring tools; exported assets require provenance, license, optimization and import review |
| Media | Descript and animation tools | Trailers, tutorials, marketing and animation production | Optional content pipeline; not runtime dependencies |
| Operations | Render, Vercel, WebsitePublisher, Wix | Evaluate hosting/admin/documentation sites where appropriate | NOT ADMITTED to production game infrastructure; deployment requires a separate approved ADR and explicit human approval |
| Work management | Todoist, Automations | Reminders and scheduled review prompts | Optional; never an autonomous merge/deploy authority |
| Security/review | CodeQL, OSV, secret scanning, workflow lint, SAST/SCA, SBOM, mobile scans | CI gates and supply-chain evidence | Use existing pinned workflows where valid; consolidate duplicate/noisy scans only after coverage comparison |
| Unity packages/plugins | Unity Package Manager, native Android/iOS plugins, asset packages | Client-only features after compatibility and license checks | Current manifest has no package dependencies; add individually after evidence and ADR |

The catalogue is an inventory of integration classes and tools exposed to this ChatGPT environment, not proof that the user's external accounts are connected or that every provider is enabled for this repository.

## Integration admission checklist

For each proposed integration, record:

1. Exact capability and user-visible requirement; why existing code/platform APIs are insufficient.
2. Owner, data classification, data flow, regions, retention, subprocessors, and privacy impact.
3. Required scopes/permissions; read-only by default; explicit approval for writes, deployments, purchases, or account changes.
4. Authentication method, secret location, rotation/revocation plan, audit trail, and incident response.
5. License/terms, source provenance, maintenance, vulnerability history, and vendor lock-in.
6. Supported Unity, .NET, IL2CPP, Android, iOS, desktop, and CI runner versions as applicable.
7. Binary/build size, transitive dependencies, CPU/GPU/GC, startup, bandwidth, latency, and battery impact.
8. Failure behavior, rate limits, timeout/retry policy, offline behavior, and removal/rollback procedure.
9. Automated tests and acceptance evidence, including real-device tests where relevant.
10. New ADR approval before any production/runtime dependency or external service is introduced.

## ChatGPT-assisted workflow policy

- ChatGPT may inspect repository state, summarize CI, draft code/docs, and propose bounded changes through connected tools.
- All source changes must be committed to an authorized review branch and reviewed through a PR. Never write directly to `main`.
- No automatic merge, release publication, production deployment, infrastructure change, secret rotation, or security-control bypass.
- A tool being visible in ChatGPT does not imply the user has connected its provider account or granted permission.
- Never pass player credentials, access tokens, private player data, unreleased secrets, or security-sensitive logs to research/design tools.
- AI-generated code, assets, and research are untrusted inputs: run repository checks, verify licenses/provenance, and obtain qualified review for security/networking/simulation/mobile changes.
- Scheduled automation is bounded execution, not an always-running autonomous engineer.

## Current baseline (2026-12-10)

- Unity Package Manager manifest: empty dependencies and empty scoped registries.
- `UnityClient/Assets/Plugins` documents only the generated `ArenaStrike.Core.dll`; it is not committed as a binary.
- Existing architecture explicitly rejects a second multiplayer networking stack, serializer, simulation authority, and runtime persistence.
- The repository already contains a large set of GitHub Actions security and quality workflows. Their presence is not proof of successful coverage: latest inspected runs include startup failures and failures; inspect exact run logs before consolidation.
- Unity activation/build remains blocked until licensed runner credentials and actual Android/iOS artifacts are verified.
- No new third-party Unity package, runtime SDK, external production service, or ChatGPT-to-game runtime bridge is approved by this registry.

## Next implementation slices

1. Produce a workflow inventory with owner, trigger, permissions, action SHA, coverage, last result, and overlap; then consolidate only proven duplicates.
2. Audit Unity asset/plugin provenance and licensing; add a minimal package only for a measured feature requirement.
3. Define read-only GitHub/ChatGPT-assisted release evidence workflow; keep privileged actions manual and human-approved.
4. Evaluate Figma and structured QA/asset inventory integrations only when accounts are explicitly connected.
5. Keep Supabase and hosting vendors blocked pending a product requirement and ADR that supersedes the v1 no-persistence/no-new-infrastructure constraints.


## Live ChatGPT tool routing snapshot — 2026-12-10

This is a snapshot of the ChatGPT tool environment exposed to the current ArenaStrike project conversation. The session exposed **52 provider/tool namespace families** in total. This is not proof that every provider account is connected, authenticated, enabled for this project, or authorized to write. Repository-level GitHub access to this repository was verified; account scopes and project access for the other providers were not individually verified in this audit.

### Project-relevant provider families observed

| Workstream | Provider/tool families | Approved ArenaStrike use | Boundary |
|---|---|---|---|
| Source control and code delegation | GitHub, CodeAgent Mobile, Codelit, Coder, Lovable, Manus, Remote Desktop Commander | Inspect repository state, plan bounded changes, delegate a narrowly scoped implementation task, inspect a user-authorized development machine | GitHub remains the source of truth. Agents must work on an authorized branch; inspect their diff and tests. No direct main writes, auto-merge, destructive host commands, or unsupervised deployment. |
| Research and technical evidence | Browser, Browser Use, Firecrawl, Parallel, Consensus, TinyFish | Compare authoritative documentation, protocols, engine/platform compatibility, licenses, vulnerabilities, networking research, and mature project patterns | Prefer primary sources, record publication/version dates, cite claims, and never submit secrets, player data, private logs, or credentials. |
| Product/UI and 3D authoring | Figma, Spline, Thrixel, to3D, Topview 3D Builder, Polytweaks, WebCAD, Flatma, MolViewer, QtMesh Cloud, Anatomy, atlas | HUD/menu flows, concept exploration, environment/prop prototypes, model inspection, topology/asset-quality review, and design handoff | Authoring tools do not define gameplay authority. Every exported asset needs source provenance, license review, size/format checks, optimization, Unity import validation, and specialist review when needed. |
| Physical asset/prototype tooling | AutoQuote3D, Hardware API, NameSTL, PrintNexus Toolbox, 3DPACK.ING | Optional physical mockups, fixtures, or non-runtime prototype assets | Not part of the shipped game pipeline unless a specific product requirement and acceptance plan are approved. |
| QA and project records | Airtable, Coda, Todoist, Automations, Fireflies | Defect triage, test matrices, asset inventory, task tracking, meeting action summaries, and bounded reminders | Do not store gameplay state, credentials, player PII, or production secrets. Automations must not merge, publish, deploy, or change infrastructure. Meeting recordings/transcripts require explicit sharing authorization. |
| Media and communications | Descript, Cyber AI, Animation Maker capabilities, Gmail/email capabilities | Approved trailers, tutorials, original visual/media assets, and project correspondence when explicitly requested | Verify rights, consent, and licensing. Do not send or forward mail, publish media, or upload private discussions without explicit user direction. |
| Hosting and backend evaluation | Render, Vercel, Supabase, WebsitePublisher, Wix | Evaluate isolated documentation sites, internal tools, or future service options | No production game deployment or runtime dependency is authorized. Supabase persistence conflicts with the v1 no-persistence decision; hosting changes require a new ADR and explicit approval. |
| API setup and safety support | OpenAI Platform, Plugin Management, Norton, Equation.io | Explicitly requested API setup, connection/scope inspection, suspicious-link triage, and visual exploration of math | Never create/rotate keys or modify scopes unless specifically authorized. Norton is not a substitute for SAST/SCA/fuzzing; graph/visual output is not a deterministic test. |
| Isolated game prototyping | Game App Builder and similar prototype tools | Throwaway interaction or art-direction prototypes that answer a specific design question | They must not replace the approved Unity client, duplicate the simulation, or introduce a second networking/gameplay architecture. |

Provider families visible in ChatGPT that have no current ArenaStrike use case are intentionally parked. They must not receive repository, project, or user data merely because a tool is visible.

### Default workflow routing

1. **Repository truth:** use GitHub to inspect the current branch, exact commit, PR discussions/review threads, and Actions results before proposing or applying a change.
2. **Research:** use one suitable evidence provider first; cross-check high-impact claims against primary documentation or a second independent source.
3. **Implementation:** use the repository workflow directly for small edits. Use a coding agent only for a bounded task with an explicit branch, expected files, acceptance tests, and mandatory diff review.
4. **Design and assets:** use Figma/3D/media tools only for the relevant deliverable. Exported content enters the repository only after rights, provenance, compatibility, size, and performance checks.
5. **QA and planning:** use Airtable/Coda/Todoist only as external tracking aids after workspace access is verified. The repository phase log and CI remain the auditable engineering evidence.
6. **Operations:** do not connect a hosting/database provider to the live game until the product requirement, threat model, operational design, ADR, rollback plan, and human approval exist.

### Operating rule

Do not invoke every provider for every task. Select the smallest provider set that can complete the requested work, inspect its current connection and permission scope immediately before any external write, minimize the data shared, and record only verifiable outcomes. A tool being available in ChatGPT is not evidence that its external account is connected or that it has project access.


## Optional scanner disposition — 2026-12-10

- The imported Contrast Scan workflow was removed from active GitHub Actions because it was not a functioning scan configuration: it ran automatically on pull requests, used the placeholder artifact `mypath/target/myartifact.jar`, used `ubuntu-latest` and mutable action tags, and required Contrast account secrets that are not in the approved repository secret allowlist.
- This is **not** a claim that Contrast scanning passed or that its findings were cleared. Contrast is **NOT ADMITTED / NOT CONFIGURED**. No credentials were added, requested, or read.
- Reconsider only after an explicit maintainer decision, a real .NET artifact path, vendor account approval, a documented secret/data-flow review, pinned action and runner references, and an ADR/secret-policy update. Until then, the required security coverage remains the existing approved CI/security workflows; failures in those workflows remain visible and must be investigated independently.


## Workflow consolidation review — 2026-12-12

This review was performed against `main` at `13cbf504053e7c5d2de49518d9ff75bf9f78ff5c`. The cleanup is proposed on a short-lived review branch; it does not modify `main`.

### Removed from the proposed branch

| Workflow | Disposition | Evidence / rationale |
|---|---|---|
| `.github/workflows/crda.yml` | REMOVE | It is a reusable `workflow_call` template and no caller exists in the repository workflow inventory. It is not an active scan. |
| `.github/workflows/debricked.yml` | REMOVE | Manual starter-template scan requiring an external `DEBRICKED_TOKEN`; dependency coverage already has Dependabot and OSV-Scanner. No Debricked execution evidence was found in the inspected run set. |
| `.github/workflows/frogbot-scan-and-fix.yml` | REMOVE | It grants `contents: write` and `pull-requests: write` to automate dependency-fix PRs, duplicating Dependabot's update role. Its latest observed main-head run (48883830996) failed. Avoid this broad write-capable automation without a demonstrated requirement. |

### Retained deliberately

- `arenastrike-ci.yml`, `arenastrike-security.yml`, `arenastrike-unity-mobile.yml`, `anchore-syft.yml`, `osv-scanner.yml`, and `scorecard.yml`: core build/test, secrets/workflow security, mobile validation, SBOM, dependency vulnerability, and supply-chain coverage.
- `hadolint.yml`: directly targets `src/ArenaStrike.Server/Dockerfile`.
- `bandit.yml` and `powershell.yml`: the repository contains Python and PowerShell helper scripts, so these scanners have matching source targets.
- `mobsf.yml` and `appknox.yml`: mobile source and produced-APK security coverage; the latter remains conditional on a successful APK build and configured vendor credentials.
- `dxf-acis-manifold.yml`: retained because ADR-014 explicitly defines it as an optional, manual, isolated verifier. No CAD workflow is made a game-runtime or CI dependency.
- API-specific manual workflows (`apisec-scan.yml`, `crunch42.yml`, `ethicalcheck.yml`) remain parked pending an approved API contract, a real test target, and verified account/configuration. They were not represented as active coverage.
- Other existing static-analysis workflows were not removed in this pass because a coverage comparison and exact finding triage are still required before reducing security coverage.

### Boundaries and limitations

This is a repository workflow cleanup, not deletion of external vendor accounts, ChatGPT connections, Marketplace installations, repository secrets, or provider data. No secret values were read, changed, or printed. A workflow's presence is not proof that a provider account is configured; a failed or startup-failed run is not evidence that a scanner is unnecessary.


## OSV-Scanner workflow repair — 2026-12-12

- Main-head run [48915975744](https://github.com/live-egypt/ArenaStrike/actions/runs/48915975744) failed during GitHub Actions job setup. The runner explicitly rejected the reusable workflow's deprecated `actions/upload-artifact` v3 reference before the scanner step could start; this was an action compatibility failure, not a vulnerability finding.
- The workflow is updated in PR #22 from `google/osv-scanner-action` reusable workflow v1.7.1 to v2.7.1, pinned to release commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`. The upstream v2.7.1 reusable workflow uses supported, SHA-pinned artifact actions.
- Caller permissions are scoped per scan job to `actions: read`, `contents: read`, and `security-events: write`; runner selection is explicit `ubuntu-24.04`.
- This update does not claim the vulnerability scan passed or that dependencies are clean. Exact-head CI must confirm the scanner actually runs and inspect its findings.


- Follow-up exact-head run [48949460195](https://github.com/live-egypt/ArenaStrike/actions/runs/48949460195) confirmed the v2.7.1 container and reusable workflow started successfully, but both scanner invocations rejected the removed `--skip-git` option and produced no JSON results. The obsolete flag has been removed in the review branch; `-r ./` remains. A new scan is required before this integration can be marked passing.

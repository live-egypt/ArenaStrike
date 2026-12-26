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


## CI remediation evidence — 2026-12-12

- PR #25 run 48951466845: .NET build, unit tests, repository verification, asset catalog validation, and real protocol smoke passed; Policy Gate failed on a YAML indentation error in `.github/workflows/ossar.yml`. Fixed in the PR branch.
- PR #25 run 48951466837: Gitleaks passed. zizmor identified three cache-poisoning risks caused by a shared Unity Library restore prefix and one overly broad workflow-level OSV `security-events: write`. Unity cache keys are now ref-scoped with no restore prefix; OSV permissions are scoped to the individual reusable-workflow jobs.
- PR #25 run 48951467206: OSV-Scanner startup_failure returned no job records. Caller workflow now uses the verified v2.7.1 reusable workflow contract with explicit `ubuntu-24.04` and per-job permissions, matching the successful PR #22 run 48950137293. A new exact-head run is required.
- Unity Mobile run 48951466833: Core DLL build passed. Secret preflight failed because `UNITY_LICENSE` and `UNITY_EMAIL` were absent while `UNITY_PASSWORD` was present. No secret values were accessed. Unity EditMode/PlayMode and Android/iOS remain blocked until a valid license workflow is connected to the build path.


- Appknox is manual-dispatch only. The workflow now requires a Unity run ID and validates repository, `main` branch, exact workflow path, successful conclusion and full commit SHA before downloading the APK. It remains optional and skips scanning when `APPKNOX_ACCESS_TOKEN` is not configured. No Appknox credential was read or changed.


## Workflow action pin comment policy — 2026-12-22

- Every GitHub Action reference must remain pinned to a full immutable 40-character commit SHA.
- The trailing comment is audit metadata: use the upstream release tag where one exists; accept a major-only tag only when that is the upstream's documented reference format.
- If the upstream action has no published semantic release, use `# commit-only: <reason>` and record the exact action repository, SHA, inspected upstream metadata, and reason here. This exception does not permit a mutable ref or an unverified action source.
- If the upstream repository/commit cannot be verified or is inaccessible, the action is BLOCKED and must not be treated as an admitted or functioning scanner. Prefer removing an unusable optional workflow from the active workflow directory until the source can be verified.


### 2026-12-22 action reference evidence

| Workflow action | Immutable SHA | Audit comment | Evidence / disposition |
|---|---|---|---|
| APIsec scan | `025432089674a28ba8fb55f8ab06c10215e772ea` | `commit-only: action.yml has no upstream version field` | Inspected upstream `action.yml` at the pinned commit; no version field. No package.json at that commit. Commit-only marker is metadata, not a release claim. |
| Appknox | `b7d2bfb2321d5544e97bffcba48557234ab953a4` | `v1.1.2` | Upstream commit title is `Version: 1.1.2`; [pinned commit](https://github.com/appknox/appknox-github-action/commit/b7d2bfb2321d5544e97bffcba48557234ab953a4). |
| Bearer | `828eeb928ce2f4a7ca5ed57fb8b59508cb8c79bc` | `v2` | Upstream README documents `bearer/bearer-action@v2`; this project preserves the immutable commit pin and records the upstream's major-only reference format. |
| Codacy | `d840f886c4bd4edc059706d09c6a1586111c540b` | `v1.1.0` | Upstream commit is pinned; a Dependabot update record identifies this prior action release as 1.1.0 before moving to 4.4.7. [Upstream action](https://github.com/codacy/codacy-analysis-cli-action/commit/d840f886c4bd4edc059706d09c6a1586111c540b). |
| 42Crunch | `fc01ea7a89e6268875868f9d89598af7a9899ae0` | `commit-only: package.json version is 0.0.0` | Inspected upstream `package.json` at the pinned commit; package metadata reports version 0.0.0. Action definition is `action.yaml`. No semver version is asserted. |
| Hadolint | `f988afea3da57ee48710a9795b6bb677cc901183` | `v2.1.0` | Upstream pin is documented as v2.1.0 in the [upstream action history](https://github.com/hadolint/hadolint-action/commit/f988afea3da57ee48710a9795b6bb677cc901183). |

### EthicalCheck disposition — 2026-12-22

- The workflow referenced `apisec-inc/ethicalcheck-action@005fac321dd843682b1af6b72f30caaf9952c641`.
- The connected GitHub source lookup returned 404 for both the pinned commit and root `action.yml`; therefore the action source and its release identity could not be independently verified from the authorized repository context.
- Removed `.github/workflows/ethicalcheck.yml` from active workflow discovery. This is **BLOCKED / NOT ADMITTED**, not a successful scan and not a finding-clearing action. Re-admit only after the vendor provides accessible source, immutable release evidence, license and data-flow review, and an approved secret/target policy.


### Security scanner inventory and coverage disposition — 2026-12-26

The Unity/CI integration stack removed six legacy workflow files from active discovery. The removals are not equivalent and must not be described collectively as "security coverage preserved":

| Removed workflow | Prior purpose | Current disposition | Coverage caveat |
|---|---|---|---|
| .github/workflows/crda.yml | Red Hat dependency analytics | Optional SCA workflow not retained; OSV-Scanner remains the CVE/dependency gate. | OSV is not asserted to provide identical Red Hat analytics. Re-admit CRDA only after action/source, license, credentials and result quality are verified. |
| .github/workflows/debricked.yml | Debricked SCA | Optional SCA workflow not retained; OSV-Scanner and dependency review remain the baseline. | No claim of vendor-feature parity. |
| .github/workflows/frogbot-scan-and-fix.yml | Automated dependency-fix PRs with write permissions | Replaced operationally by the repository's weekly Dependabot configuration for GitHub Actions and NuGet. | Dependabot is the approved lower-privilege update path; no automatic dependency write workflow is retained. |
| .github/workflows/ethicalcheck.yml | API security testing | NOT ADMITTED; upstream pinned action source and action.yml returned 404 during authorized source verification. | No successful scan is claimed. Re-admit only with verified upstream source, target/API spec and approved secret/data-flow review. |
| .github/workflows/securitycodescan.yml | Manual C#/VB.NET static scan | Legacy manual workflow not retained; CodeQL C# analysis remains active. | CodeQL is the primary supported SAST path; no exact rule-for-rule parity is claimed. The legacy workflow used mutable action refs and requires a pinned, tested re-admission proposal. |
| .github/workflows/mobsf.yml | Mobile source security scan | RESTORED on the integration branch as a dedicated MobSF workflow with immutable action pins, least-privilege permissions and persist-credentials: false. | Findings are intended to fail the job; SARIF upload runs after the scan. Exact-head execution is pending. |

The restored MobSF workflow is .github/workflows/mobsf.yml. It runs on PRs/pushes targeting main and weekly schedule. The scan no longer uses --no-fail; do not classify it as passing until a fresh exact-head run completes. This restores the unique mobile-source scan that was absent from the earlier integration candidate.

Before merge, a qualified security reviewer must confirm that the retained scanner set is sufficient for the product's threat model. Do not delete or suppress a scanner merely to make CI green.


### MobSF exact-head coverage and dependency inventory gap — 2026-12-26

- PR #80 head `8687e981d145ec8342f4d1a800c62bdf47e61031`: MobSF run [51948474145](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474145) PASS, `--exit-warning` enabled, SARIF uploaded. Action pinned to verified immutable upstream commit `e48f780d04c4fdd38ec07c1de3d2210513f48ecd` (upstream release tag `1.2.0`, whose tag has no leading `v`).
- Scope caveat: MobSF supports Java/Kotlin, Android XML, iOS Info.plist, Swift/Objective-C and JS/TS; it does not list C# or IL2CPP binaries. It is supplementary mobile configuration/native-source coverage, not a substitute for Unity C# SAST, IL2CPP binary analysis or device security testing.
- OSV [51948474640](https://github.com/live-egypt/ArenaStrike/actions/runs/51948474640) job PASS is coverage-incomplete: scanner log explicitly reports no package sources/lockfiles. No tracked `packages.lock.json` exists. Do not count this as a successful NuGet vulnerability assessment. Generate/commit resolved NuGet lockfiles, then confirm the scanner detects the package graph.

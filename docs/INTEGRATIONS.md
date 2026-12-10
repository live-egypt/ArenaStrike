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

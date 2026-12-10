# ArenaStrike — Permanent Project Instructions

These instructions apply to every contributor, automation agent, and AI assistant working in this repository.

## Mission and truth
- Build a fair, responsive, server-authoritative multiplayer arena shooter for Android/iOS and desktop.
- Treat the repository source and recorded CI evidence as the source of truth. Never claim a build, test, security review, device test, deployment, or approval succeeded unless its result is recorded.
- The current product state is Prototype / Pre-release. Public competitive release is prohibited until every release gate in `docs/IMPROVEMENT_ROADMAP.md`, `docs/SECURITY.md`, and `docs/RUNBOOK.md` is evidenced as complete.
- During the source-import transition, work on `import/phase2-source` through PR #4. Do not merge it or rewrite history without explicit maintainer approval. After the import is accepted, use `main` as the canonical integration branch and PRs for all changes.

## Architecture boundaries
- `ArenaStrike.Core` owns deterministic integer-only simulation and protocol data. Keep it compatible with the declared Unity C# language/runtime profile; no Unity APIs, sockets, wall clock, rendering, or external SDKs.
- `ArenaStrike.Server` owns authoritative simulation ticks, player/session lifecycle, validation, rate limits, ingress controls, and operational metrics.
- `UnityClient` owns input capture, presentation, interpolation, local movement prediction, UI, audio, VFX, and platform integration. The client never decides authoritative damage, hits, kills, ammo, or final movement.
- Preserve one simulation authority, one tick owner, and one wire serializer. Do not add a networking engine, JSON library, package, service, or second simulation without a documented ADR in `docs/DECISIONS.md`.
- Never trust client-provided outcomes or forwarded headers from untrusted proxies.

## Mandatory workflow
1. Inspect the current branch, working tree, relevant files, open PR comments, and latest CI before editing.
2. Make small, isolated, reviewable changes. Keep commits scoped and explain why each change is needed.
3. Update the single architecture decision record `docs/DECISIONS.md` when changing architecture or admitting dependencies.
4. Update the relevant docs and phase log in the same PR as behavior changes.
5. Run the strongest available checks: `dotnet build ArenaStrike.sln -c Release`, `dotnet test ArenaStrike.sln -c Release`, `bash tools/verify-repo.sh`, `bash tools/smoke-test.sh`, Unity EditMode/PlayMode, platform builds, and applicable security checks.
6. Report each check as PASS, FAIL, BLOCKED, or NOT RUN, with commit SHA, run URL/ID, failure summary, and limits. A successful .NET test run does not imply Unity or device validation.
7. Fix root causes; do not weaken assertions, skip failing tests, silence scanners, or mark review threads resolved merely to obtain green status.
8. Never merge, publish, deploy, rotate credentials, change production infrastructure, or waive a release gate without explicit authorized human approval.

## Security and operations
- Production client connections use `wss://`; TLS terminates at a configured trusted ingress. Local development may use `ws://`.
- Configure explicit trusted proxy addresses/networks and WebSocket Origin policy for browser clients. Define a separate explicit policy for native clients that do not send Origin.
- Enforce connection, handshake, message-size, message-rate, timeout, and bandwidth limits at both edge and application layers. HTTP request limits alone do not protect established WebSocket sessions.
- Do not log credentials, tokens, private payloads, or unnecessary personal data. Use bounded-cardinality metrics.
- Pin GitHub Actions to full commit SHAs, use least-privilege permissions, and do not expose secrets to fork pull requests.
- Deploy immutable image digests, never `:latest`; retain rollback and incident procedures.

## Testing and release gates
- Add regression tests for every fixed defect.
- Validate fragmented and malformed WebSocket frames, invalid UTF-8/JSON, oversized messages, duplicate hello, disconnect races, slow readers, reconnect storms, and shutdown.
- Validate determinism with fixed-seed replay fixtures and cross-runtime state hashes.
- Run network impairment and load/soak tests before competitive release.
- Profile representative physical Android/iOS devices for frame-time percentiles, CPU/GPU, memory, GC, thermal behavior, battery, input, and network.
- A CI green result is necessary but not sufficient for release. Require security review, real device evidence, ingress validation, identity/auth and abuse-control decisions, observability, and human release approval.

## Documentation discipline
- Keep `docs/DECISIONS.md` as the only architecture decision file.
- Keep the roadmap in `docs/IMPROVEMENT_ROADMAP.md`, operational procedures in `docs/RUNBOOK.md`, security requirements in `docs/SECURITY.md`, and dated evidence in `docs/PHASE_LOG_*.md`.
- Do not create duplicate ADR directories or competing decision documents.
- Record assumptions, unresolved risks, owners/roles, acceptance criteria, and evidence. Never fabricate specialist approval.


## ChatGPT-connected developer integrations

- Use docs/INTEGRATIONS.md as the registry for the supported developer-side tool families and their boundaries. The tool inventory is a session snapshot, not proof of provider authentication or account-level authorization.
- Select only the provider that matches the task. Do not call every available plugin or distribute the same data across multiple providers.
- Use GitHub as the repository source of truth. Re-read the target branch, PR comments/reviews, and exact-head Actions results before writing.
- Coding agents may receive only a narrow, testable task and an authorized branch. Treat generated code as untrusted; inspect the complete diff, run applicable checks, and preserve the PR review gate.
- Research providers may receive public technical questions and sanitized non-sensitive context. Verify primary sources, versions, license terms, and dates; never upload secrets, player records, private logs, or credentials.
- Design, 3D, and media tools are authoring aids only. Check asset provenance, licensing, export format, performance budget, and Unity import results before committing assets.
- Airtable, Coda, Todoist, Fireflies, and Automations are optional project-management aids, not game data stores or autonomous release authorities. Use external workspaces only after their exact access and permissions are verified.
- Render, Vercel, Supabase, WebsitePublisher, and similar platforms are not approved production game infrastructure under the current ADRs. Do not create services, change infrastructure, deploy, or add runtime SDKs without a new approved ADR and explicit human authorization.
- API-key setup, OAuth-scope changes, email sending, external publishing, purchasing, and host-machine commands require explicit task-specific authorization. Never write secrets into the repository, Unity assets, prompts, logs, or artifacts.

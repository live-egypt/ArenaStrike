# ArenaStrike — Agent and Plugin Capability Matrix

**Status:** orchestration plan; capability inventory only  
**Repository:** `live-egypt/ArenaStrike`  
**Target integration branch:** `automation/phase3-ops-baseline` (PR #15)  
**Runtime authority:** `docs/DECISIONS.md`  
**Last reviewed:** 2026-12-11

## 1. Purpose and operating model

This document assigns connected ChatGPT agents, plugins and specialist tools to bounded ArenaStrike work packages. It is not a claim that every named provider has been invoked, that every account is connected, or that any generated output has passed acceptance.

The manager maintains one backlog and one evidence ledger. Tools are selected by task relevance; they are not all run on every change. Parallel assignments are allowed only when outputs have stable interfaces and do not contend for the same files, scene, prefab, rig, schema or Unity project.

**Source of truth**
- Architecture and boundaries: `docs/DECISIONS.md`
- Agent roles and permissions: `docs/ASSET_AGENT_ROLES.md`
- Asset lifecycle: `docs/ASSET_PRODUCTION_PIPELINE.md`
- Roadmap: `docs/IMPROVEMENT_ROADMAP.md`
- Security: `docs/SECURITY.md`
- Phase evidence: dated `docs/PHASE_LOG_*.md`

If a plugin suggestion conflicts with these documents, the repository contract wins. A new runtime dependency, networking framework, external service, renderer change, or simulation change requires an ADR before implementation.

## 2. Assignment and permission model

| Tier | Permission | Deliverable | Prohibited |
|---|---|---|---|
| R0 Research | Read-only repository and public-source inspection | Cited findings, risks, proposed tests | Repository writes, secrets, private player data |
| R1 Design | Briefs, diagrams, floor plans, concept images | Versioned design package and approval request | Calling a concept production-ready |
| R2 Generate | Bounded asset generation after cost/schema review | Source output, prompt/model metadata, checksum | Unapproved paid jobs, publishing, Unity import claims |
| R3 Author | Isolated assigned asset/code paths on a temporary PR branch | Editable source and reproducible exports | Main writes, unrelated files, architecture changes |
| R4 Integrate | Disposable Unity project/scene and local validation | Import report, prefab/scene candidate, build evidence | Core/server authority changes from asset work |
| R5 Verify | Independent read-only acceptance | PASS/FAIL/BLOCKED/NOT RUN evidence | Reviewing own output as independent acceptance |
| R6 Release | Human maintainer only | Explicit approval record | Agent merge, release, deploy, infrastructure or secret changes |

Every work package must state: ID, owner, branch/path scope, inputs, dependencies, allowed tools, cost ceiling, outputs, source/license, target platforms, tests, acceptance thresholds, evidence location and rollback.

## 3. Workstream allocation

### A. Project control, repository and engineering agents

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| GitHub | Repository inventory, branch/PR/review/CI evidence, scoped commits and PR updates | Read exact head before work; never merge or modify main directly |
| Manus | Independent research, repository-grounded architecture and implementation plans | Research/blueprints; no fabricated runtime evidence |
| Codelit | Product plan, system architecture, task decomposition and approval gates | Planning artifacts; architecture must conform to ADRs |
| Coder: Websites, Apps & Agents | Build support tools only when an approved project requires them | No new runtime service without ADR |
| Code / Code Assistant | Implementation, debugging, tests, code review and refactoring | Must preserve Core/server/client boundaries |
| CodeAgent Mobile | Supervised coding sessions and mobile build/test task tracking | Human approval for consequential actions |
| Codex / Codex Browser Recorder / Codex TestFlight Release | Reproducible coding/browser workflows and release-readiness checklists | TestFlight/release is gated; no submission without explicit authorization |
| Code Tutor | Explain code, teach maintainers and produce onboarding notes | No independent acceptance authority |
| Testkube Skills | Test orchestration design and repeatable test plans where compatible | Does not replace repository CI or Unity/device tests |
| AI Detector by AI GPT Zero | Optional editorial signal for documentation provenance | Never use as proof of authorship or correctness |

### B. 3D environment, modeling, CAD and geometry

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| Build 3D Game Rooms | End-to-end gameplay-room concept, function/form/runtime gates | Room design and acceptance contract; Unity remains runtime truth |
| Tripo 3D | Candidate mesh generation for approved props/environment modules | Record model, settings, license, scale and checksum |
| Thrixel | Editable multi-part props, sculpted assets, mesh inspection/optimization | Check account/cost first; no paid generation without budget approval |
| fal | Concept image/video/audio/3D generation and media transformations | Inspect endpoint, schema and price before paid work |
| Spline | Interactive 3D concepts and presentation prototypes | Not a substitute for production Unity assets |
| Topview 3D Builder | Scene blocking, staging and offline 3D composition | Export must pass geometry and Unity validation |
| WebCAD | Parametric mechanical parts and exportable STEP/STL | Only fictional/non-operational game props; dimensions and export checks required |
| Flatma | Modular furniture and interior fixtures | Use for non-authoritative dressing only |
| 3D CAD Converter (both listed entries) | CAD format conversion and interoperability | Deduplicate as one capability; preserve source and validate units/axis |
| to3D | 2D-to-3D reference conversion | Treat output as a draft mesh, not approved topology |
| Contour3D | Contour/shape reconstruction and geometry support | Validate manifoldness, scale and normals |
| Polymend | Mesh repair/cleanup candidate | Compare before/after; never overwrite editable source |
| QtMesh Cloud | Mesh scans, findings, quality gates and report review | Scan evidence only; resolve findings independently |
| MolViewer | Molecular/small-molecule 3D visualization | Research-only unless a specific scientifically grounded game asset is approved |
| Anatomy / atlas | Human anatomy structure exploration | Reference/research only; no medical claims or automatic rig acceptance |
| WalkMyPlan — Floor Plans in 3D | Room/facility layout and spatial blocking | Floor plan must be reconciled with Arena dimensions and combat routes |
| 3DPACK.ING | Cargo/container/pallet packing calculations | Production logistics only, not gameplay geometry |
| AI Expert for 3DCP | 3D concrete-printing process research | Not a game asset runtime dependency |
| Aholo Lux3D | 3D visualization/asset workflow candidate | Capability and export contract must be confirmed before assignment |
| Parallax Card | 2.5D/parallax presentation assets | UI/presentation only; not 3D collision geometry |
| Circular Frame Simulator | Circular framing/presentation preview | Art review only |
| Mojulo | 3D workflow candidate | Validate actual connected capability before task allocation |
| AutoQuote3D | 3D-print quote/order/catalog workflows | Fabrication quote only; no order without explicit approval |
| Hardware API | Physical fabrication and shipping quotes | Never order or submit without explicit approval |
| PrintNexus Toolbox | Lithophane/print preparation utilities | Optional physical-output work, not game runtime |
| NameSTL | 3D text/sign/keychain generation | Optional marketing/physical merchandise only |
| Cartoon Yourself | Stylized avatar concepts | Concept-only unless rights and game art direction approve |
| Polytweaks | AR review and sharing of 3D assets | Review channel; not acceptance by itself |
| 3D CAD Converter (duplicate mention) | Consolidated under one CAD conversion capability | Do not create duplicate tasks or integrations |

### C. Visual design, animation and media

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| Figma | UI/UX, HUD, menus, diagrams, design systems and review comments | UI source and tokens; no simulation authority |
| Animation Maker | Animation plans, keyframes, rigs and clip specifications | Animation cannot decide hit, damage, ammo or match outcome |
| Descript | Audio/video editing, voiceover and localization workflows | Use licensed/consented media; preserve source and edit provenance |
| Write For Me | Technical docs, release notes, briefs and communications | Technical facts must be verified against source evidence |
| Wix / WebsitePublisher | Public project site or documentation portal if approved | No public launch without maintainer approval |
| Game App Builder / Mobile App Builder | Standalone companion/prototype applications | Not the ArenaStrike game client unless architecture review approves |
| Cartoon Yourself | Stylized character concept exploration | No direct production import without art/rights review |

### D. Research, browsing and knowledge

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| Firecrawl | Public documentation/site extraction and structured research | Cite source, date and license; respect access limits |
| TinyFish | Browser research and user-directed web workflows | No account changes or submissions without approval |
| Browser Use | Public web navigation and approved multi-step browser tasks | No publishing, purchasing or infrastructure actions |
| Parallel | Evidence-based web research, source fetching and decision support | Deliver claims with source citations and freshness |
| Consensus | Peer-reviewed literature search and synthesis | Research support, not engineering test evidence |
| Life Sciences Databases | Scientific reference lookup when relevant | Research only; likely out of scope for ordinary gameplay assets |
| Fireflies | Meeting transcript, decisions and action extraction | Do not expose private meeting data outside authorized workspace |
| Dropbox / Dropbox Dash | Find and retrieve approved project files and knowledge | Respect source permissions; never expose secrets |
| Evernote / Basic Memory Cloud | Durable project notes, decisions and research records | Repository docs remain canonical for architecture and release |
| Coda / Airtable / monday.com | Backlog, work-package, asset-catalog and evidence tracking | Repository IDs and statuses must remain synchronized |
| Todoist | Personal task/reminder tracking for approved work packages | Not the canonical engineering backlog |
| joblet.ai — AI Job Search | Recruit specialist roles if the owner explicitly requests hiring | No hiring or outreach without approval |

### E. Backend, hosting, observability and operations

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| Supabase | Evaluate or manage backend services only after an ADR and explicit approval | Not a default game backend; no project creation or migration by assumption |
| Render | Server hosting, logs, metrics and deployment investigation | Read-only diagnostics by default; deploy/infra changes require approval |
| Vercel | Web tooling/documentation portal deployment and diagnostics | Not the authoritative game server by default; no deploy without approval |
| Remote Desktop Commander | Authorized workstation inspection, local Unity/Blender runs and device-side diagnostics | User-owned machine only; review commands before destructive actions |
| 3DPACK.ING | Physical shipment packing optimization | Logistics only |
| Traslochi Milano by Decorato | Physical moving/transport service information | Not a software engineering capability |

### F. Security, quality, supply chain and assurance

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| Security Advisory Scout | CVE/GHSA/OSV, EPSS and CISA KEV triage | Version-specific evidence and remediation plan |
| Endor Labs Agent Kit | SAST finding triage and exploitability evidence | No suppressions without proof and approval |
| Vibe Code Security Reviewer | AI application, API, database and prompt-injection security review | Independent security gate; not a substitute for specialist review |
| LintCove JS Security Review | JavaScript security pattern review | Only authorized code; findings must be triaged |
| Norton / Malwarebytes / Bitdefender | Suspicious link, file, domain and scam checks | Use only relevant defensive checks; no credentials in inputs |
| Cookie Security Checker | Cookie attributes and browser security configuration review | Only applicable to web surfaces |
| IP Origin Check | Public IP/ASN/reputation investigation | Defensive infrastructure research only |
| AI Detector by AI GPT Zero | Optional document anomaly signal | Not an acceptance gate |
| GitHub Actions / repository scanners | Build, tests, secret scan, dependency review, workflow lint and SBOM | Exact SHA and run IDs required; startup failures remain BLOCKED |

### G. Commercial, procurement and physical production

| Tool / agent | Assigned responsibility | Outputs and limits |
|---|---|---|
| Sales | Vendor/partner evaluation and commercial research | No commitments, outreach or purchases without approval |
| AutoQuote3D | Compare additive-manufacturing quotes | Quote only; no order |
| Hardware API | Fabrication feasibility and shipping quote | No fabrication order |
| Traslochi Milano by Decorato | Physical transport research | Out of core software scope |

## 4. Initial ArenaStrike work-package allocation

The following is the proposed first execution batch. It intentionally separates research/design from paid generation and runtime integration.

| ID | Work package | Lead tools | Required output | Gate |
|---|---|---|---|---|
| AS-ORCH-001 | Repository and PR/CI baseline | GitHub, Code, Manus | Exact branch/SHA/PR/check inventory | R0 |
| AS-ARCH-002 | Arena room architecture contract | Manus, Codelit, Build 3D Game Rooms | Room brief aligned to Core's 40m × 30m arena and four AABB obstacles | R1 |
| AS-ENV-003 | Room layout and route blockout | WalkMyPlan, Figma, Spline, Build 3D Game Rooms | Dimensioned plan, routes, sightlines, spawn and recovery zones | R1 |
| AS-ART-004 | Visual direction and prop manifest | Figma, fal, Cartoon Yourself, Thrixel | Art bible, reference sheet, prop IDs and budgets | R1 approval before R2 |
| AS-MESH-005 | First approved modular prop batch | Tripo 3D or Thrixel; Blender validation | Editable GLB/source, scale, pivots, mesh report, provenance | R2/R3 |
| AS-QA-006 | Mesh and asset quality audit | QtMesh Cloud, Polymend, CAD tools, independent reviewer | Manifold/normals/UV/material/triangle/scale report | R5 |
| AS-UNITY-007 | Disposable Unity import and scene assembly | Unity/Remote Desktop Commander, Code, Animation Maker | Import log, prefab candidate, scene smoke and profiler capture | R4 |
| AS-SEC-008 | Dependency, workflow and asset provenance review | Security Advisory Scout, Endor Labs, Vibe Code Security Reviewer, GitHub | Findings, fixes and unresolved-risk ledger | R5 |
| AS-OPS-009 | Evidence and backlog synchronization | Coda/Airtable/monday.com, Basic Memory, GitHub | Work package statuses and dated evidence links | Continuous |
| AS-RELEASE-010 | Release readiness decision | Human maintainer, specialist reviewers | Explicit signed-off checklist | R6 only |

## 5. Arena-specific design constraints

1. The combat arena remains 40 m × 30 m with the authoritative obstacle/spawn rules owned by `ArenaStrike.Core`. The 3D room is a visual/physical presentation of that contract, not a second rules engine.
2. Unity may own rendering, camera, local presentation, interpolation, VFX and audio. It must not decide damage, hits, kills, ammo, spawn validity or match outcome.
3. Preserve a single authoritative simulation, tick and serializer. No new networking framework, JSON library, SDK or service without an ADR in `docs/DECISIONS.md`.
4. Generated room geometry must not silently redefine Core's collision bounds. Any mismatch is a test failure until explicitly designed and approved.
5. Mobile is a first-class target: geometry density, materials, texture memory, overdraw, lighting, draw calls, shader variants, CPU/GPU frame time, GC, thermal and battery must be measured on physical devices.
6. All generated and third-party assets require source/provenance/license review, checksums, editable sources and reproducible export settings.
7. Do not use realistic operational weapon construction references. Fictional game props must be designed as non-functional visual assets.

## 6. Asset generation cost and data controls

Before any paid generation or model job:
- Check provider account/credits and concurrency.
- Inspect the exact model/endpoint schema and output format.
- Estimate total cost for the complete batch, not one item.
- Obtain explicit human approval for the cost ceiling.
- Submit one small pilot asset first; inspect the returned geometry and metadata before batching.
- Store prompts, model/version, settings, timestamps, source references, provider submission IDs, output checksums and human edits.
- Never send repository secrets, tokens, private player information, unpublished credentials or proprietary source code to generation providers.

A tool being connected does not imply that its service is free, licensed for commercial use, or suitable for shipping.

## 7. Validation and evidence rules

Every task result is classified:
- **PASS** — command/test executed and evidence is linked to the exact source SHA or asset checksum.
- **FAIL** — executed and failed; include logs and root-cause hypothesis separately from confirmed facts.
- **BLOCKED** — could not run due to a stated dependency, permission, license, device or service blocker.
- **NOT RUN** — not attempted. Never imply success.

For 3D assets, acceptance requires at minimum:
- Correct dimensions, units, origin, orientation and pivots.
- Manifold/watertight status where required; valid normals and no unintended holes.
- UV/material/texture validation and texture-memory budget.
- Triangle and draw-call budget with LOD/culling plan.
- Collision mesh agreement with gameplay contract.
- Camera-scale readability and unobstructed routes/sightlines.
- Import into the pinned Unity editor version.
- Android/iOS build and physical-device performance evidence before mobile acceptance.
- Provenance, commercial-use rights and checksum.

For code and runtime work, acceptance requires the repository's applicable .NET build/tests, invariant checks, real protocol smoke, WebSocket adversarial tests, deterministic replay/state hashes, Unity EditMode/PlayMode, IL2CPP and device/performance matrix. Missing evidence remains BLOCKED or NOT RUN.

## 8. Current status and known blockers

- The connected tool catalog exposes many capabilities, but account-level availability, quotas, licenses, output destinations and provider permissions must be checked before each assignment.
- The Manus research task `WUusqnYNPGmYvJ4SFTiLrQ` completed and recommended extending the existing `Arena.unity` scene as a visual layer rather than creating a second authoritative arena. The preview records Unity `6000.3.30f1`, but the render pipeline and actual Unity scene/runtime status still require direct validation.
- Repository PR #15 is a draft and already carries asset-agent roles/pipeline work. This matrix is a planning artifact; it does not mean the PR is accepted or merged.
- Unity Editor/mobile validation remains blocked until the repository's required Unity activation secrets are configured by an authorized maintainer. No secret values are requested or read here.
- Existing security scanner startup failures, unresolved review threads and ingress deployment blockers remain independent release gates.
- No asset generation, external purchase, fabrication, deployment, merge or release is authorized by this matrix.

## 9. Next actions in strict order

1. Revalidate repository branch, PRs, review threads and exact-head CI.
2. Close the repository governance/agent-policy PR gates before broad agent authoring.
3. Confirm the room brief and dimensioned layout against Core's actual arena contract.
4. Obtain human approval for the visual direction, first asset list and generation cost ceiling.
5. Generate one pilot prop; inspect, validate and document before scaling the batch.
6. Integrate only in a disposable Unity project/scene and run the available editor checks.
7. Resolve all technical, rights, security and performance findings before marking assets approved.
8. Require specialist human review for simulation, networking, security, Unity/mobile and competitive QA changes.
9. Keep merge, publishing, deployment and release behind explicit human approval.


## 10. Verified ChatGPT tool routing snapshot — 2026-12-11

This section supersedes older namespace-count snapshots above. It records callable tool families exposed in the current ChatGPT session, not provider account entitlement, successful authentication, a dispatched job, or acceptance of output. The repository and PR metadata were read through the GitHub connector. No other provider was invoked in this audit.

### 10.1 Exposed tool families and routing

| Workstream | Exposed tool family | Route tasks here | Important boundary |
|---|---|---|---|
| Source control / CI | GitHub | Repository, branch, commit, PR, review-thread, workflow-run and artifact evidence; authorized branch-scoped docs/code changes | Source of truth; no merge or main write without explicit approval |
| Coding / implementation | CodeAgent Mobile, Coder, Lovable, Codelit, GitHub | Scoped implementation plans, coding-agent supervision, app/tool prototypes, code changes | Must work from exact SHA and approved paths; independent review required |
| Design / visual production | Figma, Spline, Thrixel, fal, Topview 3D Builder, WalkMyPlan, WebCAD, Flatma, to3D, Polytweaks, QtMesh Cloud | UI, room blockouts, concept assets, CAD-like fictional props, conversion, mesh review and quality evidence | No production acceptance without provenance, license, geometry, Unity import and mobile-budget checks |
| 3D / science visualization | MolViewer, atlas, Anatomy | Reference visualization and anatomy/structure research | Reference-only unless a specific game-art task is approved; not a gameplay authority |
| Physical prototyping | AutoQuote3D, Hardware API, 3DPACK.ING, PrintNexus Toolbox, NameSTL, Traslochi Milano by Decorato | Quotes, packing calculations, lithophane/text assets and physical logistics research | No purchase, fabrication, order or shipment without explicit approval |
| Security / assurance | Security Advisory Scout, LintCove JS Security Review, Vibe Code Security Reviewer, Cookie Security Checker, IP Origin Check, Malwarebytes, Bitdefender, Norton | Advisory triage, authorized JS review, AI/API security, cookie checks, public IP reputation and defensive link/file checks | Use only relevant tools; findings need evidence and human/security review |
| Backend / hosting / ops | Supabase, Render, Vercel, Remote Desktop Commander | Read-only diagnostics, approved local workstation checks, future platform evaluation | No new runtime service, infrastructure change or deploy without ADR and explicit approval |
| Research / browser | Firecrawl, Parallel, Consensus, TinyFish, Browser Use | Public-source research, page extraction, evidence synthesis and approved browser navigation | Cite sources; no credentials or private project secrets in research prompts |
| Work / knowledge systems | Airtable, Coda, monday.com, Todoist, Basic Memory Cloud, Dropbox, Dropbox Dash, Evernote, Fireflies, Gmail, Google Calendar | Backlog/evidence indexes, project notes, approved file/meeting/email/calendar retrieval | Repository docs remain canonical; do not expose private records beyond their permissions |
| Media / communication | Descript, Wix, WebsitePublisher, Write For Me skill, Animation Maker skill, Cartoon Yourself | Video/audio editing, optional public site, writing and animation planning, stylized concept work | No public publishing or media rights assumptions; not a runtime dependency |
| Automation / plugin administration | Automations, Plugin Creator, Plugin Management | Reminders and private-plugin authoring/permission metadata where supported | No general plugin-directory search/install/connect action is exposed in this session |
| Additional utilities | Equation.io, joblet.ai | Math/geometry analysis and specialist hiring research when requested | Not a substitute for simulation tests; no recruiting/outreach without approval |

### 10.2 User-mentioned entries not exposed as callable tools in this session

The following names were not found as callable tool namespaces or installed skill entries in the session inventory checked on 2026-12-11: Tripo 3D, Build 3D Game Rooms, Parallax Card, Circular Frame Simulator, Mojulo, Polymend, Aholo Lux3D, Contour3D, AI Expert for 3DCP, Code Ontology Companion, Testkube Skills, Codex TestFlight Release, Codex Browser Recorder, Codex Material Themes, Code Tutor, Endor Labs Agent Kit, MECE/OpenCode, Life Sciences Databases, and Mobile App Builder as a distinct tool. This means **NOT EXPOSED HERE**, not that the products do not exist. The two user mentions of 3D CAD Converter are deduplicated as one requested capability. Some capabilities are installed as skills rather than callable provider tools (for example Animation Maker, Write For Me, Code Assistant, Sales and academic writing); use their skill instructions when applicable.

### 10.3 Work package routing rules

| Task ID | Work package | Primary route | Independent acceptance |
|---|---|---|---|
| AS-ORCH | Repository/PR/CI state and change control | GitHub; Documentation Steward | Maintainer checks exact SHA, reviews and CI |
| AS-CORE | Deterministic Core, simulation, spawn, protocol | Code/Coder/CodeAgent for bounded implementation; GitHub for source evidence; Consensus/Parallel for cited research | Deterministic simulation specialist + replay/invariant tests |
| AS-NET | WebSocket lifecycle, ingress, abuse limits | Code/Coder; Security Advisory Scout and Vibe Code Security Reviewer; GitHub Actions | Network/security specialist + real WebSocket adversarial tests |
| AS-SEC | CVE, dependency, workflow, secret and AI-feature security | Security Advisory Scout, LintCove, Vibe Code Security Reviewer, defensive scanners, GitHub | Independent security reviewer; exact finding and remediation evidence |
| AS-UNITY | Unity import, client integration, mobile builds | CodeAgent Mobile, Remote Desktop Commander only on authorized workstation, GitHub Actions; Figma for UI | Unity/mobile specialist; EditMode/PlayMode, Android IL2CPP, iOS export and device evidence |
| AS-ROOM | Room geometry and gameplay readability | WalkMyPlan, Spline, Figma, Topview; Thrixel/fal only after cost gate | Gameplay designer + technical artist; Core bounds and route/sightline acceptance |
| AS-MESH | Mesh authoring and asset QA | Thrixel, Spline, WebCAD, Flatma, to3D, QtMesh Cloud, Polytweaks | Independent technical artist; geometry, pivots, UVs, budgets, provenance and Unity import |
| AS-ANIM | Animation, sound and media | Animation Maker skill, Descript, fal, Cartoon Yourself | Unity technical artist/audio reviewer; no gameplay authority |
| AS-OPS | Hosting/observability and workstation diagnostics | Render/Vercel/Supabase only for approved read-only evaluation; Remote Desktop Commander for user-authorized machine | SRE/security reviewer; ADR and explicit approval for changes |
| AS-DOC | Documentation, backlog, decision/evidence traceability | Write For Me skill, Coda/Airtable/monday.com/Basic Memory; GitHub docs | Documentation Steward verifies against repository and run evidence |

### 10.4 Dispatch and evidence protocol

- A row in this matrix is a routing rule, not a dispatched assignment. Record a provider job/session ID before describing work as started.
- Before every provider call, inspect its current tool schema, account connection, permission, license, quota, data handling, export format and cost. Default budget remains USD 0 until a numeric ceiling is approved.
- Use one lead producer and a different independent reviewer. Do not fan out identical prompts to multiple tools or let a producer approve its own output.
- For source changes, record base SHA, head SHA, branch, allowed paths, commit, exact CI run IDs and review status.
- For assets, record provider/model/version, prompt/settings, source and commercial rights, export settings, checksum, mesh report and Unity/device acceptance.
- Classify every check PASS / FAIL / BLOCKED / NOT RUN. A tool being callable is not evidence that its task ran.
- Keep the game runtime free of ChatGPT/plugin SDKs and external services unless an ADR explicitly approves a measured product requirement.

### 10.5 Plugin connection limitations

The current Plugin Management tools expose permission inspection/update, dependency metadata and uninstall operations; they do not expose a general marketplace search or install/connect operation. Plugin Creator creates private plugins and is not a general-purpose installer for third-party apps. Therefore no additional plugin was connected in this task. The owner can connect additional apps from the ChatGPT plugin/app directory; after connection, re-inventory the exact exposed tool schemas before assigning work.


### 10.6 Live connector verification — 2026-12-11

This is a read-only capability check from the current ChatGPT session. It updates tool state, not game runtime state.

| Capability | Observed result | Classification / limit |
|---|---|---|
| GitHub | Repository read access confirmed; PR #15 remains open/draft at `d0a7d8f30fcd299b7172c8e40d703d16118c0cf9`. Exact-head CI run `48829231621` succeeded. | VERIFIED for read-only repository/CI inspection; no merge or release action taken. |
| Spline | Connected account reports Free plan and 0 tool calls today. Dashboard opened; no scene was created or edited. | CONNECTED + AVAILABLE; no project asset output. |
| Thrixel | Connected free account; 500 cubes shown, 0/2 jobs running, monthly operation quotas available. | CONNECTED + AVAILABLE. No generation submitted; project cost ceiling remains USD 0. |
| QtMesh Cloud | ArenaStrike project exists, owner role; latest scan is `no-data`, zero files scanned, no scan timestamp. | CONNECTED + AVAILABLE; no mesh-quality evidence exists. No scan submitted. |
| CodeAgent Mobile | Managed agents are listed as available; no sessions exist. Wallet balance is USD 0.50. | AVAILABLE, but no agent task dispatched. No wallet-backed task authorized. |
| Security Advisory Scout | OSV version checks for NUnit 5.0.0, NUnit3TestAdapter 6.3.1, Microsoft.NET.Test.Sdk 18.12.0 and NUnit.Analyzers 4.15.0 returned zero advisories. | VERIFIED for these four supplied versions only; OSV fuzzy version matching and no-result limitations apply. |

**No dispatch / no asset acceptance:** No Spline/Thrixel generation, QtMesh scan, CodeAgent task, Figma edit, Unity import, build or device test was performed. A connected account or exposed tool is not proof of authorization or accepted output. Do not spend Thrixel cubes or CodeAgent wallet funds while the approved cost ceiling is USD 0.


## Live callable-tool verification — 2026-12-13

This addendum records only tool calls actually performed in the current ChatGPT session; it does not imply every installed app is connected or that every capability is approved for use.

| Tool / skill | Observed state | Task result / boundary |
|---|---|---|
| GitHub connector | CALLABLE; repository metadata confirms admin/maintain/push permissions | Read current repo, PRs, reviews, branches/compare data, workflow runs/jobs/logs and files. Documentation writes were limited to PR #15 branch; no main write/merge. |
| Security Advisory Scout + `advisory-triage` skill | CALLABLE + skill loaded | Four NuGet version queries completed: NUnit 5.0.0, NUnit3TestAdapter 6.3.1, Microsoft.NET.Test.Sdk 18.12.0, NUnit.Analyzers 4.15.0; no advisory records returned. OSV fuzzy version matching applies; this is not a clean bill of health. |
| Vibe Code Security Reviewer + `ai-application-security` skill | SKILL LOADED; no separate callable reviewer tool found | Used as review guidance only; no external code review was dispatched or completed. |
| QtMesh Cloud | CALLABLE; ArenaStrike project found, owner role | Latest scan `no-data`; 0 files/models scanned, no geometry/texture/animation/performance ratings based on project assets. No scan or quality-gate mutation performed. |
| CodeAgent Mobile | CALLABLE; managed agents listed, no linked agent or active session returned | Managed agents are wallet-backed. No task/review was dispatched and no credits were spent. |
| Plugin Management | Available permission/dependency administration only | No general marketplace install/connect action was exposed; no app was installed or permission scope changed. |
| 3D production tools | Not invoked in this audit | USD 0 cost ceiling, no approved production brief/pilot and no source provenance package; no asset generation or production import. |

### Evidence interpretation
- A callable tool is not proof of account authorization for every action, a completed task, or accepted output.
- Scanner execution PASS is not the same as zero findings. Preserve scan artifacts and open findings for review.
- No advisory result is limited to the queried package/version and source semantics.
- Asset QA cannot pass while no assets have been scanned.

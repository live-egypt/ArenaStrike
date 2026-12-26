# ArenaStrike Plugin Capability Matrix

**Date:** 2026-12-14  
**Purpose:** Match tools to bounded workstreams without assuming every integration is connected.

| Workstream | Primary capabilities | Candidate tools | Acceptance owner | Prohibited shortcut |
|---|---|---|---|---|
| Repository governance | Branch/PR/commit/Actions inspection and scoped documentation writes | GitHub connector | Maintainer | Direct main writes, automatic merge |
| Core simulation | C# review, deterministic tests, replay/hash comparison | GitHub, code tools, Security Advisory Scout | Simulation engineer + QA | Letting a plugin redefine authoritative rules |
| Server/networking | WebSocket lifecycle, ingress, protocol fuzzing, load tests | GitHub Actions, security tools, Browser Use for public docs | Network/security engineer | Adding networking framework or hosted relay without ADR |
| Unity/mobile | Editor tests, IL2CPP, Android/iOS export, device profiling | Unity Cloud/Actions, CodeAgent Mobile, Remote Desktop Commander where authorized machine exists | Unity mobile engineer + QA | Treating Editor startup as successful mobile build |
| Security/supply chain | SAST, secret scanning, dependency review, workflow analysis, SBOM | Security Advisory Scout, GitHub Actions, LintCove, Malwarebytes/Bitdefender/Norton as relevant | Independent security reviewer | Suppressing findings or equating scan execution with clean results |
| UI/UX and brand | HUD, menus, iconography, design tokens and visual review | Figma, design skills, image/media tools | Art director + UX reviewer | Importing unapproved designs directly into runtime |
| Environment design | Dimensioned room layout, routes, cover and sightline concepts | Build 3D Game Rooms, WalkMyPlan, Spline, Mojulo | Level designer + gameplay reviewer | Violating deterministic arena bounds or gameplay visibility |
| 3D asset authoring | Editable source, mesh generation/repair, conversion and optimization | Tripo 3D, Aholo Lux3D, Thrixel, Contour3D, WebCAD, 3D CAD Converter, to3D, Polymend, QtMesh | Technical artist + rights reviewer | Accepting generated mesh without source, provenance and QA |
| Animation/VFX/audio | Rigging, animation clips, VFX and original audio | Animation Maker, Descript, approved media tools | Technical artist/audio reviewer | Letting animation/VFX decide hit or damage |
| Research | Official docs, source extraction, peer-reviewed research | Firecrawl, Parallel, Consensus, TinyFish, Browser Use | Relevant engineering lead | Unsourced claims or stale instructions |
| Work tracking | Tasks, asset metadata and evidence | Coda, Airtable, monday.com, Todoist | Repository orchestrator | Splitting canonical backlog across unsynchronized systems |
| Operations | Hosting/logs/metrics and deployment diagnosis | Render, Vercel, Supabase | SRE + security reviewer | New service/deployment without ADR and approval |
| Physical output | Quotes, print readiness and fabrication logistics | AutoQuote3D, Hardware API, PrintNexus, NameSTL | Owner | Purchases or fabrication without approval |

## Workstream gates

### Code and simulation
- Preserve one simulation authority, one tick and one serializer.
- Core gameplay math remains integer-only and cross-runtime deterministic.
- Client-side code cannot decide final combat outcomes.
- New runtime dependencies require an ADR and compatibility/performance evidence.

### Unity and assets
- A concept image is not a mesh; a mesh is not a Unity-ready asset; a successful import is not device QA.
- Every asset needs stable ID, editable source, exported file, dimensions/units, pivot, topology, UV/material report, source/license and SHA-256.
- Android IL2CPP, iOS export and physical-device tests are separate gates.
- No paid generation or fabrication under the current USD 0 ceiling.

### Security
- Scanner execution PASS means only that the scanner ran.
- Findings must be triaged against exact source and version.
- No continue-on-error, suppression, weakened assertion or permission broadening to obtain green CI.
- Exact-head run IDs and unresolved review threads must be recorded.

### Acceptance
- Producer and reviewer must be different roles.
- Each deliverable is marked PASS, FAIL, BLOCKED or NOT RUN.
- Merge, release, deployment and infrastructure changes remain human-approved operations.

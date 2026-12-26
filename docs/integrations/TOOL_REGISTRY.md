# ArenaStrike Tool and Provider Registry

**Reviewed:** 2026-12-14  
**Repository baseline:** 4625e41ffaae3d8071335fe8cc454e3e9f2ff800  
**Registry owner:** Repository Orchestrator  
**Cost ceiling:** USD 0 until explicitly changed by the owner.

## 1. Evidence model
| State | Meaning | Minimum evidence |
|---|---|---|
| DISCOVERED | Tool/provider capability identified | Current tool catalog, provider docs or user evidence |
| INSTALLED | App/plugin/skill package exists in active ChatGPT environment | Current installed catalog/skill listing |
| CONNECTED | Provider account/session is connected | Provider connection status or authenticated read |
| AUTHORIZED | Required scopes/permissions are granted | Permission metadata or successful least-privilege check |
| CALLABLE | Concrete tool/schema can be invoked now | Current callable tool definition; does not prove provider-account authorization |
| TASK_VERIFIED | Bounded ArenaStrike task completed and output independently checked | Exact task, inputs, output IDs/SHAs, tests and reviewer disposition |

A provider can be CALLABLE in ChatGPT while its external account is not CONNECTED or AUTHORIZED. Never collapse these states.

## 2. Verified current-session facts
| Integration | Capability | Current evidence | State | Restriction |
|---|---|---|---|---|
| GitHub connector | Repository, branches, PRs, files, commits, Actions, reviews and scoped writes | Read repository/PRs/branches/files; created isolated documentation branch during this phase | CALLABLE; TASK_VERIFIED for repository inspection and scoped documentation operations | No merge or main write; use PR boundary |
| Skills catalog | Read installed skill instructions | Current skill catalog queried; relevant Superpowers skills loaded | INSTALLED; TASK_VERIFIED for instruction retrieval | A skill is guidance, not external agent or approval |
| Security Advisory Scout | CVE/GHSA/OSV, EPSS and CISA KEV triage | Prior bounded NuGet version queries returned no advisory records | CALLABLE; TASK_VERIFIED for those queries only | Not proof of complete dependency security |
| QtMesh Cloud | 3D project scans and quality gates | ArenaStrike project visible; latest scan reported no-data and zero scanned files/models | CALLABLE; project visibility observed; TASK_VERIFIED for project lookup only | No asset quality pass; no gate changed |
| CodeAgent Mobile | Supervised coding-agent sessions | Tool callable; only managed wallet-backed agents visible; no linked active session | CALLABLE; dispatch NOT RUN | No task accepted or credits spent |
| Vibe Code Security Reviewer | AI application security review skill | Skill instructions loaded; no separate callable reviewer tool evidenced | INSTALLED skill; external review NOT RUN | Not specialist approval |
| GitHub Actions | CI/security workflow execution | Exact-head PR #40 runs retrieved | TASK_VERIFIED for run retrieval; individual checks mixed | Results apply only to exact SHA and workflow |

## 3. Callable tool families discovered in this ChatGPT environment
These families were present in the current tool catalog. This is capability discovery, not proof every provider account is connected or authorized.

| Family | Relevant use | State at this layer |
|---|---|---|
| GitHub | Source, PR, CI and governance | CALLABLE; repository task verified |
| Security Advisory Scout | Advisory triage | CALLABLE; bounded queries verified |
| Supabase | Potential backend evaluation | CALLABLE only; runtime addition requires ADR |
| Render | Hosting/operations diagnostics | CALLABLE only; no deployment authority |
| Vercel | Web tooling/portal research | CALLABLE only; not authoritative game server by default |
| Browser Use / TinyFish | Public research and approved browser workflows | CALLABLE only; no account mutation/submission without approval |
| Firecrawl / Parallel / Consensus | Public technical and academic research | CALLABLE only; cite source/date |
| Dropbox / Dropbox Dash / Evernote / Basic Memory | Project file and knowledge retrieval | CALLABLE only; repository docs remain canonical |
| Airtable / Coda / monday.com / Todoist | Backlog and asset/evidence tracking | CALLABLE only; avoid duplicate source of truth |
| Figma | UI/UX and design-system work | CALLABLE only; no design task verified here |
| Spline / WebCAD / Flatma / to3D / Thrixel / fal | 3D and media authoring | CALLABLE only; no production asset accepted in this phase |
| Animation Maker / Descript | Animation and media workflows | CALLABLE only; no production output accepted |
| WalkMyPlan / Build 3D Game Rooms / Mojulo | Spatial blockout and room concepts | CALLABLE only; no production scene accepted |
| Malwarebytes / Bitdefender / Norton / LintCove / Cookie Security Checker / IP Origin Check | Defensive security checks | CALLABLE only; task-specific evidence required |
| Remote Desktop Commander | Authorized local workstation diagnostics | CALLABLE only; no desktop workstation assumed available |
| Hardware API / AutoQuote3D / PrintNexus / NameSTL | Physical fabrication and quoting | CALLABLE only; purchases/fabrication require approval |

## 4. Providers requiring fresh proof
Names below appeared in earlier user reports or repository planning. Their account connection and current task-callability are NOT VERIFIED by this registry:
Tripo 3D, Aholo Lux3D, Polymend, Contour3D, Parallax Card, Circular Frame Simulator, Mojulo, AI Expert for 3DCP, 3D CAD Converter, Cartoon Yourself, Codex TestFlight Release, Codex Browser Recorder, Codex Material Themes, Endor Labs Agent Kit, MECE → OpenCode, and Unity MCP.

For each, run a task-specific capability and permission check before assignment. Do not infer GitHub write access from a Marketplace listing or a Unity Cloud PAT.

## 5. Tool selection rules
1. Prefer the smallest relevant tool set.
2. Use read-only operations first.
3. Never send repository secrets, license keys, tokens, credentials or private player data to external tools.
4. Check price, quota, export format, rights, data retention and account scopes before generation.
5. A producer cannot independently approve its own output.
6. Store provider/action/date/source SHA/input references/output IDs/checksums/test result/reviewer in the phase log or asset record.
7. If unavailable, record BLOCKED; do not silently substitute an unverified provider.

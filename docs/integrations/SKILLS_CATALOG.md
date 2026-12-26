# ArenaStrike Specialist Skills Catalog

**Reviewed:** 2026-12-14  
**Source:** Current installed ChatGPT skill catalog and skills read during this task.  
**Important:** Skills are task instructions and workflow knowledge. They are not standalone agents, provider authorization, repository permissions or specialist approval.

## 1. Engineering process skills loaded for this phase
| Skill | Use | Status |
|---|---|---|
| Superpowers: using-superpowers | Route work through relevant installed skills before action | Read in this task |
| Superpowers: brainstorming | Clarify design and scope before novel work | Read in this task |
| Superpowers: writing-plans | Produce bounded implementation plan | Read in this task |
| Superpowers: executing-plans | Execute work incrementally and track evidence | Read in this task |
| Superpowers: verification-before-completion | Require fresh verification before success claims | Read in this task |
| Superpowers: test-driven-development | RED→GREEN for behavior changes | Installed; load before code changes |
| Superpowers: systematic-debugging | Root-cause analysis for failures | Installed; load before debugging |
| Superpowers: requesting-code-review | Independent review request and finding triage | Installed; load before review |
| Superpowers: receiving-code-review | Evidence-based review response | Installed; load when review arrives |
| Superpowers: finishing-a-development-branch | Final branch/PR disposition | Installed; load before branch completion |
| Superpowers: writing-skills | Author or revise skill files | Installed; load before skill authoring |

## 2. Relevant specialist skill families discovered
| Skill family | Relevant use | Notes |
|---|---|---|
| Coder / AI Coder | App/web/agent implementation planning | Runtime changes follow repository ADRs |
| Supabase | Database/auth/edge-function work | Not approved as ArenaStrike v1 runtime |
| Vercel deployments/CI | Deployment and CI troubleshooting | No deployment authorization |
| Security Advisory Scout | CVE/GHSA/OSV/EPSS/CISA KEV triage | Version-specific evidence required |
| Vibe Code Security Reviewer | AI feature/API/database/prompt-injection security | Skill load is not completed review |
| Animation Maker: 2D frame animation | Sprite/frame animation planning | Client presentation only |
| Animation Maker: 3D Blender animation | Rigging, keyframes, camera and rendering | Does not alter simulation authority |
| Animation Maker: AI animation prompts | Text/image-to-video prompt construction | Verify rights and outputs |
| Figma use/create/generate/library/design-to-code | UI design, design systems and handoff | Follow mandatory prerequisites |
| Aholo Lux3D | Generate/process 3D assets and offline previews | Require source/export/provenance evidence |
| Build 3D Game Rooms | Room design, Blender assembly and geometry audits | Keep dimensions consistent with game rules |
| WalkMyPlan | Spatial/floor-plan design | Concept/blockout until Unity validation |
| WebCAD / 3D CAD Converter / Contour3D | Parametric modeling, conversion and mesh refinement | Check units, axes, manifoldness and source preservation |
| Polymend | Image-to-print and print-ready mesh repair | Physical printing is not authorized |
| Spline | Interactive 3D scenes, materials, animation and optimization | Not a replacement for Unity validation |
| Testkube | Test discovery and test workflow orchestration | No CLI/agent install without approval and environment |
| Write For Me: academic writing | Research/technical documentation support | Verify factual claims and citations |
| Dropbox: find/inspect/organize | Approved file retrieval and organization | Respect connected account permissions |

## 3. Skill invocation policy
1. Read the skill's current skill.md before using it; do not rely on remembered instructions.
2. Follow mandatory prerequisite skills. Examples: Figma skills before Figma operations, Spline use skill before Spline code operations, Supabase skill before any Supabase work.
3. Read only the relevant specialist skill for the assigned task; do not load unrelated skills.
4. Skills cannot grant access to a provider account or authorize writes.
5. Record skill URI, date, task ID and resulting evidence for substantial work.
6. Do not copy proprietary skill source files into game runtime. This catalog references the installed skill ecosystem; repository-specific instructions remain canonical.

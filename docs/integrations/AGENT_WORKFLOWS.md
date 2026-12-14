# ArenaStrike Agent Workflows and Handoffs

**Date:** 2026-12-14  
**Architecture authority:** docs/DECISIONS.md.

## 1. Roles
| Role | Owns | Cannot approve |
|---|---|---|
| Repository Orchestrator | Current SHA/branch/PR/CI inventory, work queue and evidence links | Its own high-risk code/security changes |
| Simulation Engineer | Core rules, deterministic math, replay and invariants | Network deployment or Unity visual acceptance |
| Network Engineer | WebSocket lifecycle, ingress, rate limits and protocol tests | Production security release alone |
| Unity Mobile Engineer | Unity Editor, IL2CPP, Android/iOS and device profiling | Gameplay outcome authority |
| Security Engineer | Threat model, workflow/dependency findings and remediation | Its own fix as independent review |
| Technical Artist | Source assets, geometry, materials, rig/export budgets | Rights acceptance or own final QA |
| Rights Reviewer | Provenance, license and attribution | Technical mesh/performance acceptance |
| QA Engineer | Test design, reproduction, device/scenario results | Human release authorization |
| SRE/Operations Engineer | Observability, capacity, incident and recovery evidence | Infrastructure changes without owner approval |
| Human Maintainer | PR approval, merge, release and production authorization | Cannot replace missing technical evidence |

These are accountability roles, not claims that an external person or agent accepted an assignment.

## 2. Work-package contract
Every assignment must specify:
- Unique ID and priority.
- Exact repository SHA and target branch.
- Allowed paths and forbidden paths.
- Inputs and upstream dependencies.
- Tool/skill names and current capability states.
- Cost ceiling, provider quota and data-handling restrictions.
- Expected output format and checksums where applicable.
- Test commands, acceptance criteria and rollback.
- Independent reviewer role and approval evidence.

## 3. Standard workflow
BASELINE → DESIGN/ADR CHECK → BOUNDED ASSIGNMENT → IMPLEMENT/GENERATE → SELF-TEST → INDEPENDENT REVIEW → EXACT-SHA CI → ACCEPT/REJECT → HUMAN PR DECISION

- One owner per mutable file/scene/prefab/asset manifest at a time.
- Parallel work only for non-overlapping paths and stable interfaces.
- All generated assets and code are untrusted until verified.
- Agent output must be read back from repository or provider artifact store.
- Failed checks remain FAIL or BLOCKED; never hide them to advance a phase.
- Producer cannot be independent acceptance reviewer.
- Merge/release/deploy are not autonomous steps.

## 4. Permission tiers
| Tier | Allowed | Not allowed |
|---|---|---|
| R0 Research | Read repository and public sources | Writes, secrets, private user data |
| R1 Design | Specs, diagrams, briefs and concepts | Claim production acceptance |
| R2 Generate | Approved generation within cost limit | Paid work beyond approved budget, publishing |
| R3 Author | Scoped branch/path edits | Main writes, unrelated changes, architecture changes |
| R4 Integrate | Disposable Unity import and validation | Change authoritative simulation from asset task |
| R5 Verify | Independent read-only checks | Approve own output |
| R6 Release | Human maintainer action only | Agent merge, deployment, secret rotation or gate bypass |

## 5. Work queue seed
| ID | Priority | Workstream | Current state | Next evidence |
|---|---|---|---|---|
| AS-INT-001 | P0 | Integration registry and capability states | IN PROGRESS | PR exact-head docs checks and maintainer review |
| AS-SEC-002 | P0 | PR #40 Unity workflow security remediation | BLOCKED | Diagnose exact-head Security and OSV failures; Unity Mobile separately |
| AS-SEC-003 | P0 | Remaining zizmor findings across workflows | NOT RUN in this phase | Exact finding inventory and independent security review |
| AS-NET-004 | P0 | WebSocket lifecycle/ingress adversarial tests | Open PRs exist; exact-head acceptance not established here | Review #17/#14/#13 current diffs and exact-head CI |
| AS-UNITY-005 | P0 | Unity Editor/mobile reproducibility | BLOCKED | License preflight, package/module state, EditMode/PlayMode, Android/iOS |
| AS-ASSET-006 | P1 | Asset pipeline and first production pilot | BLOCKED | $0-cost approved pilot brief, editable source, rights and technical QA |
| AS-OPS-007 | P1 | Production observability/incident readiness | NOT RUN | ADR, deployment topology and owner approval required |
| AS-REL-008 | P0 | Release readiness | BLOCKED | All release gates plus explicit human authorization |

## 6. External agent dispatch
Before dispatch:
1. Discover exact callable tool and schema.
2. Confirm provider account is connected and requested scope authorized.
3. Confirm task cost is within approved ceiling.
4. Send only minimum required repository data; never send secrets.
5. Capture provider job/session ID and status.
6. Fetch output and verify independently.
7. Record no dispatch if tool only exposes a wallet/agent catalog and no linked session.

A tool listing or proposed role is not evidence of dispatch, acceptance or completion.

# ArenaStrike Skills Registry

**Canonical source:** `.agents/skills/*/SKILL.md`  
**Architecture authority:** `docs/DECISIONS.md`  
**Policy authority:** `AGENTS.md`

## Capability and routing matrix

| Workstream | Required skills | Responsible role | Evidence required |
|---|---|---|---|
| Core simulation / rules | deterministic-simulation, tdd-systematic-debugging, verification-before-done | Simulation engineer | Unit/property/invariant tests, replay corpus, per-tick or checkpoint hashes |
| Server / WebSocket | websocket-protocol-security, tdd-systematic-debugging, verification-before-done | Network engineer | Real Kestrel/WebSocket integration tests, lifecycle/race/limit tests, exact-head CI |
| Security / supply chain | ci-supply-chain-security, websocket-protocol-security, verification-before-done | Security engineer | Threat model, scanner logs/findings, dependency/action provenance, independent review |
| Unity Editor / mobile | unity-mobile-validation, performance-profiling, verification-before-done | Unity mobile engineer | EditMode, PlayMode, Android IL2CPP, iOS export, device evidence separately |
| Performance | performance-profiling, deterministic-simulation where Core is involved | Performance engineer | Reproducible baseline, percentile metrics, device/runtime/config details |
| Bots / gameplay | gameplay-ai-qa, deterministic-simulation, tdd-systematic-debugging | Gameplay/AI engineer | Scenario tests, fairness/invariant checks, deterministic seeds and replay |
| Any change | verification-before-done | Task owner + independent reviewer | Changed paths, test classifications, commit SHA, unresolved risks |

## Capability state model

Track each skill/provider separately; never collapse these states:

- **DISCOVERED** — source or documentation found.
- **REVIEWED** — source, license, maintenance and compatibility examined.
- **ADOPTED** — approved as a project instruction/reference.
- **AVAILABLE** — present in the current agent environment.
- **CALLABLE** — required tools and permissions are actually callable now.
- **TASK_VERIFIED** — completed a bounded task and produced retrievable evidence.
- **REJECTED / DEFERRED** — not suitable now, with reason and revisit condition.

A repository skill can be ADOPTED without an external agent, plugin, Unity editor, device, or provider being available. Never claim external connectivity from a skill file.

## Agent role boundaries

| Role | Owns | Must not self-approve |
|---|---|---|
| Orchestrator | Baseline, scope, branch/PR inventory, assignment and evidence links | Its own sensitive changes |
| Core engineer | Rules, deterministic math, replay and invariants | Server operations or Unity visual acceptance |
| Network/security engineer | Protocol, ingress, lifecycle, abuse and workflow security | Its own remediation as independent review |
| Unity/mobile engineer | Editor, input, IL2CPP, platform export and device behavior | Authoritative combat outcomes |
| QA/performance engineer | Independent scenarios, measurements and regression evidence | Producer's claims without rerun |
| Human maintainer | PR approval, merge, release and production authorization | Cannot waive missing technical evidence |

## Assignment contract

Every agent assignment must state: task ID; exact base SHA; branch; allowed and forbidden paths; dependencies; applicable skills; tools actually available; cost ceiling; data restrictions; expected artifacts; reproducible commands; acceptance thresholds; rollback; and independent reviewer role.

Use one writer per mutable file/scene/prefab. Parallelize only non-overlapping work with stable interfaces. Agent output is untrusted until read back and verified.

## Adoption ledger

| Skill | Project status | External dependency | Next verification |
|---|---|---|---|
| deterministic-simulation | ADOPTED (repo instruction) | .NET/Unity test environments for runtime proof | Replay parity on .NET and IL2CPP |
| websocket-protocol-security | ADOPTED (repo instruction) | Real server and network test runner | Adversarial WebSocket matrix |
| ci-supply-chain-security | ADOPTED (repo instruction) | GitHub Actions source, zizmor, OSV and artifact tooling | Review workflow trust boundaries and scanner findings |
| tdd-systematic-debugging | ADOPTED (repo instruction) | Test runner appropriate to changed layer | Reproduce-before-fix audit |
| verification-before-done | ADOPTED (repo instruction) | GitHub exact-head CI and local/runtime tools | Confirm every report cites evidence |
| unity-mobile-validation | ADOPTED (repo instruction) | Licensed Unity Editor, Android/iOS toolchains, devices | Resolve license and platform blockers |
| performance-profiling | ADOPTED (repo instruction) | Profiler and physical target devices | Establish baseline before optimization |
| gameplay-ai-qa | ADOPTED (repo instruction) | Deterministic test harness and scenario runner | Bot scenario coverage |

No third-party skill pack is vendored or executed by this change. External candidate packs require source, license, maintenance, security, runtime compatibility and tool-permission review before adoption.

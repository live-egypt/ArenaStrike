# Agent Execution Workflow and Engineering Gates

**Status:** Proposed operating workflow for review; not a release authorization.  
**Owner:** Repository maintainers, with workstream-specific technical reviewers.  
**Canonical authorities:** `AGENTS.md`, `docs/DECISIONS.md`, `docs/IMPROVEMENT_ROADMAP.md`, `docs/SECURITY.md`, and `docs/RUNBOOK.md`.

## 1. Operating model

Use one canonical integration branch: `main`. Task branches are short-lived review workspaces, not competing long-lived development lines. Every change reaches `main` only through a focused pull request, required checks, qualified review where applicable, and an authorized human merge. After integration, delete the task branch only after verifying the merge commit and confirming no dependent PR still uses it.

Do not attempt a mass merge, branch deletion, rebase, or force-push to achieve a visually clean branch list. First build a dependency graph, identify duplicate/conflicting changes, preserve required review history, and integrate one dependency-safe slice at a time.

## 2. End-to-end execution flow

```mermaid
flowchart TD
    A[Request / defect / roadmap item] --> B[Repository preflight]
    B --> C{Preflight complete?}
    C -- No --> X[BLOCKED with missing evidence]
    C -- Yes --> D[Inspect ADRs, roadmap, security, runbook]
    D --> E[Inspect open PRs, diffs, reviews, CI and ownership]
    E --> F[Classify risk, size, dependencies and reviewer]
    F --> G{Scope approved and paths unowned?}
    G -- No --> X
    G -- Yes --> H[Create isolated task branch]
    H --> I[Implement smallest testable change]
    I --> J[Run targeted tests and static checks]
    J --> K[Read back diff; verify exact SHA]
    K --> L[Run exact-head CI and security checks]
    L --> M{All required checks pass?}
    M -- No --> N[Fix root cause; retain failing evidence]
    N --> I
    M -- Yes --> O[Independent specialist review]
    O --> P{Review accepted?}
    P -- No --> N
    P -- Yes --> Q[Human maintainer approval]
    Q --> R[Merge via protected main]
    R --> S[Verify main, CI, artifacts and branch cleanup]
    S --> T[Update roadmap, phase log and evidence]
```

### Mandatory preflight checklist

1. Read current `main` SHA, target branch SHA, latest commits and working-tree status.
2. Read `AGENTS.md`, the relevant ADR sections, roadmap, runbook and security requirements.
3. Inventory open PRs, changed paths, stacked dependencies, review threads and latest comments.
4. Retrieve Actions runs for the exact candidate SHA; inspect failed job steps/logs rather than relying on workflow titles.
5. Verify tool/provider access, repository permissions, secrets availability by presence only (never read values), and required runner/device availability.
6. Record acceptance criteria, scope, risk class, allowed paths, rollback and reviewer role before editing.
7. Stop if the target changed unexpectedly, ownership is ambiguous, a mandatory source is inaccessible, or the change exceeds its approved scope.

## 3. Workstream lanes and gates

```mermaid
flowchart LR
    CORE[Core: integer deterministic rules] --> CTEST[Unit + invariants + replay hashes]
    SERVER[Server: authority + lifecycle + ingress] --> STEST[Real WebSocket + adversarial protocol tests]
    UNITY[Unity: input + rendering + prediction] --> UTEST[EditMode + PlayMode + IL2CPP]
    SECURITY[Security + supply chain] --> SECTEST[Threat review + scanners + provenance]
    PERF[Performance + QA] --> PTEST[Repeatable workload + device metrics]
    CTEST --> GATE[Exact-head evidence gate]
    STEST --> GATE
    UTEST --> GATE
    SECTEST --> GATE
    PTEST --> GATE
    GATE --> REVIEW[Independent specialist review]
    REVIEW --> HUMAN[Human merge approval]
```

| Lane | Required evidence before acceptance | Specialist role |
|---|---|---|
| Core simulation | .NET tests, integer-only invariant, deterministic replay corpus, cross-runtime state hashes | Deterministic simulation/gameplay engineer |
| Server/network | Real Kestrel/WebSocket tests; fragmentation, malformed UTF-8/JSON, size/rate limits, duplicate hello, races, slow readers, reconnect and shutdown | Network/backend security engineer |
| Unity/mobile | Editor compile, EditMode, PlayMode, Android IL2CPP build, iOS export; physical-device tests recorded separately | Unity/mobile build engineer |
| Security/supply chain | Threat model, Gitleaks, zizmor, dependency review, SBOM/provenance, ingress tests and finding dispositions | Application security / DevSecOps engineer |
| Performance/QA | Reproducible workload, p50/p95/p99, CPU/GPU, frame time, GC, memory, thermal, battery and network impairment evidence | Performance engineer and independent QA |
| Release operations | Identity/auth, abuse controls, monitoring, incident/rollback runbook, load/soak and human go/no-go | SRE/operations and release owner |

A passing .NET suite does not imply Unity, device, security, load or release acceptance. Each lane is reported separately as PASS, FAIL, BLOCKED or NOT RUN.

## 4. PR backlog and branch convergence

### 4.1 Inventory before consolidation

Create a live table for every open PR with: PR number, head/base SHA, branch, draft state, changed paths, owner, dependencies, merge conflicts, latest exact-head CI, review decision, specialist role, and disposition. Do not infer the current inventory from an old roadmap snapshot.

### 4.2 Dependency graph

```mermaid
flowchart TD
    INV[Inventory all open PRs] --> OWN[Map changed paths and owners]
    OWN --> DEP[Build dependency / stack graph]
    DEP --> DUP[Identify duplicate or superseded changes]
    DUP --> CON[Resolve conflicts on a designated integration candidate]
    CON --> TEST[Re-run exact-head CI]
    TEST --> REV[Obtain independent review]
    REV --> APPROVE[Maintainer approves one PR]
    APPROVE --> MERGE[Merge into main]
    MERGE --> REBASE[Rebase or recreate only dependent PRs]
    REBASE --> VERIFY[Verify tree and tests; close superseded PRs]
    VERIFY --> NEXT{Any open PRs remain?}
    NEXT -- Yes --> INV
    NEXT -- No --> CLEAN[Delete obsolete task branches after verification]
```

### 4.3 Safe merge ordering

- Merge foundational CI/security policy work before PRs that depend on its workflows, after the exact merge-result is clean and independently reviewed.
- Merge Core changes in dependency order; do not merge a stacked follow-up without its prerequisite or an explicitly reviewed combined tree.
- Merge Server changes only after lifecycle/input-slot dependencies are reconciled and real protocol tests pass.
- Merge Unity changes only after the selected Unity activation/test lane is stable and exact-head EditMode/PlayMode evidence exists.
- Merge documentation/roadmap consolidation after its source PRs and ownership conflicts are resolved.
- Recompute the graph after every merge. Merges change base SHAs and can invalidate approvals or CI evidence.

### 4.4 Branch policy

The target steady state is `main` as the only persistent integration branch. Short-lived PR branches remain necessary to preserve review and CI isolation. Never delete a branch merely because it is not `main`; verify its commits are merged, superseded with explicit mapping, or intentionally abandoned with maintainer approval.

## 5. Risk classification and review independence

- **Low:** isolated docs or tests, no sensitive boundary; normal review.
- **Medium:** multi-file coordination or cross-layer interfaces; written plan and reviewer.
- **High:** Core determinism, protocol, server authority, authentication, CI trust boundaries, dependency admission, platform builds or release operations; specialist review required.
- **Critical:** secrets, production infrastructure, identity/anti-abuse architecture, data migration or release gates; explicit owner approval and independent security/operations review required.

The author/implementing agent cannot count its own analysis as independent review. AI-generated review comments are advisory, not human specialist approval. Record reviewer identity, relevant expertise, reviewed SHA, findings, disposition and date. If no qualified reviewer is available, keep the change unmerged and mark the gate BLOCKED.

## 6. Evidence and stop rules

Every phase log records: objective, baseline SHA, scope, files, design decisions, commands, exact outputs/run IDs, PASS/FAIL/BLOCKED/NOT RUN status, reviewer evidence, unresolved risks, acceptance criteria, rollback and next owner.

Stop rather than improvise when:
- a PR or agent owns the target paths;
- a required test runner, Unity license, platform toolchain or physical device is unavailable;
- a security scanner fails before it starts (classify as infrastructure/setup failure, not a clean scan);
- a scanner executes and reports findings (classify as FAIL until findings are fixed or explicitly risk-accepted by an authorized owner);
- a test fails (preserve the failing assertion and reproduce before changing code);
- the candidate SHA changes after evidence collection (rerun affected checks);
- specialist review or human approval is mandatory but absent.

No release is allowed based only on green CI. Production readiness also requires real-device evidence, load/soak, ingress/TLS/Origin policy, authentication and abuse controls, observability, incident response and explicit release approval.

## 7. External review and reference sources

Use primary technical documentation to define review checklists; use specialist communities to discover edge cases, not as substitutes for reproducible tests or qualified approval.

- Agent Skills format: [Microsoft Agent Skills documentation](https://github.com/microsoft/skills/blob/main/.github/docs/skills.md) and [Open-Dot-Agents specification](https://github.com/Open-Dot-Agents/SKILL.md/blob/main/docs/specification.mdx).
- WebSocket security: [OWASP WebSocket Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html).
- Secure development lifecycle: [NIST SP 800-218 SSDF v1.1](https://csrc.nist.gov/pubs/sp/800/218/final).
- GitHub review gates: [Protected branches](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches) and [Rulesets](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets).
- GitHub Actions hardening: [Secure use reference](https://docs.github.com/en/actions/reference/security/secure-use) and [zizmor audit rules](https://docs.zizmor.sh/audits/).
- Unity test separation: [Unity Test Framework — Edit mode vs Play mode](https://docs.unity.com/en-us/engine/6000.3/manual/programming-environment/test-framework-introduction/getting-started/edit-mode-vs-play-mode-tests).

A public documentation page, forum thread, model response or automated scanner is not a specialist sign-off. Human review must be recorded on the actual PR and exact SHA.

# PHASE LOG 2026-12-16 — Repository Consolidation and Execution Plan

## Status snapshot (evidence-based)

| Check | Classification | Evidence |
| --- | --- | --- |
| open PR backlog triaged (43 PRs) | PASS | All open PRs enumerated via GitHub API, heads/CI check-runs read on 2026-12-16 |
| PR #54 exact-head CI (91fa6fe1e73244b2632f53d2603328a3d270fc7a) | PASS | Policy Gate, zizmor, devskim, build-test-verify-smoke all success |
| PR #54 API merge | BLOCKED | 405 "New changes require approval from someone other than the last pusher"; sole collaborator is also sole pusher |
| Unity EditMode/PlayMode tests on open PRs | FAIL (pre-existing) | Fails on unrelated PRs (#14, #39, #43, #50); BLOCKED on missing Unity license secrets, run 49788020028 |
| Main Policy Gate | FAIL (pre-existing) | Run 49111351638: dependency/project-file changes missing docs/DECISIONS.md entry; fixed by PR #48 |
| .NET build/test on this branch | NOT RUN | Docs-only change; CI runs on push |

## Blocking diagnosis

1. **Review rule deadlock.** `main` protection enables "Require approval of the most recent reviewable push".
   The repository has one collaborator (`live-egypt`, admin) who is also the pusher of every agent branch,
   so the rule can never be satisfied in-repo. Documented on PR #54.
2. **Unity CI license secrets missing.** `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` are absent,
   so the Unity EditMode/PlayMode job fails repo-wide and mobile builds stay BLOCKED (run 49788020028).
3. **Main Policy Gate red.** Commit `4625e41` added Unity built-in modules without an ADR entry; PR #48 (ADR-016) fixes it.

## Merge execution order

```mermaid
flowchart TD
    A[main] --> B1[#54 CI consolidation]
    A --> B2[#48 ADR-016 docs]
    B1 --> C1[#44 hello-window fix]
    B1 --> C2[#20 WebSocket frame validation]
    B1 --> C3[#17 ingress hardening]
    B1 --> C4[#39 sim-core review fixes]
    B1 --> C5[#43 determinism soak tests]
    B1 --> C6[#12 flanker detour]
    B1 --> C7[#14 bot aim / timer / spawn]
    B1 --> D1[#46 server determinism]
    D1 --> D2[#52 PlayerId slot mapping]
    B1 --> E1[#47 spawn boundary]
    E1 --> E2[#53 spawn fail-closed]
    B1 --> F1[#29 Unity test compilation]
    F1 --> F2[#30 Android launcher]
    F2 --> F3[#45 mobile identity]
    F2 --> F4[#51 launcher supply chain]
    B1 --> G1[docs PRs: #26 #27 #33 #35 #36 #40 #41 #42]
```

```mermaid
flowchart LR
    M[Merge #54] --> N[Merge #48]
    N --> O[Close #50, #25 superseded]
    O --> P[Close stale dependabot #3, #5-#11 superseded by pinned CI]
    P --> Q[Main CI green gate]
    Q --> R[Wave 2: code fixes #44 #20 #17 #39 #43 #12 #14]
    R --> S[Wave 3: chains #46>#52, #47>#53, #29>#30>#45/#51]
    S --> T[Wave 4: docs PRs]
    T --> U[Delete merged branches -> single main branch]
```

## Human actions required (cannot be automated)

1. Merge PR #54 with admin override, or temporarily uncheck
   "Require approval of the most recent reviewable push" in Settings > Branches > main
   (solo-maintainer mode), merge, then re-enable. See PR #54 comment of 2026-12-16.
2. Add repository Actions secrets: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`.
3. Record specialist review for PR #53 (spawn fail-closed), CI green at `dae3fdbd7a4a6ef4018acfe0809cd01981bbba0a`.

## Branch hygiene target

After each wave, merged branches are deleted and the surviving stack is re-rooted on the updated
`main`, converging the repository to a single canonical branch as required by the maintainer directive
of 2026-12-16 (full delegation recorded in docs/AI_USAGE_LOG.md).

## Checks note

Every status above refers to a recorded run ID or API-verified state on 2026-12-16.
No test that was not executed is reported as passing.

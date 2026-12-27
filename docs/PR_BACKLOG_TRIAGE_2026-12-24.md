# ArenaStrike PR backlog dependency map — 2026-12-24

## Snapshot

| Item | Value |
| --- | --- |
| Repository | `live-egypt/ArenaStrike` |
| Current main | `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` |
| Open PRs | 46 |
| Integration candidate | [PR #75](https://github.com/live-egypt/ArenaStrike/pull/75) |
| PR #75 branch head audited | `4d2575d31eabdedc3a127014710d1df6bc6dc869` |
| PR #75 state | Open / Draft / not merged |

This is a dependency and ancestry map, not merge authorization. File overlap alone does not prove semantic equivalence; compare the actual source patches and exact-head test evidence before closing or superseding a PR.

## A. Integration candidate group

| PR | Relationship | Evidence / disposition |
| --- | --- | --- |
| #75 | Main-targeted integration candidate | Draft; latest exact-head CI and Unity Editor checks pass (NUnit 44/44, EditMode 26/26, PlayMode 1/1); Codacy remains NOT CLEAN/PARTIAL, GHAS Checkov/DevSkim findings remain open, and Android/iOS exports are skipped. |
| #54 | Ancestor of #75 | Compare #54 head `6082352` to #75 head: 30 commits ahead, 0 behind. #75 is a descendant of the CI/security remediation branch. |
| #73 | Divergent Unity asset-store candidate | Compare #73 to #75: 55 ahead / 49 behind at merge base `b8e5c6c`. 39/41 changed paths overlap; the two files not carried are `docs/PHASE_LOG_2026-12-17_UNITY_EDITOR.md` and `docs/superpowers/plans/2026-12-22-unity-generated-asset-store.md`. Patches for Unity mobile workflow, `SetupArenaScene.cs`, EditMode asmdef and `Packages/manifest.json` are identical between #73 and #75. |
| #56 | Divergent Unity CI/mobile pipeline branch based on #54 | Compare #54 to #56: diverged at `b8e5c6c` (46 ahead / 25 behind). PR #75 has identical current Unity workflow, EditMode asmdef and package manifest. PR #75 differs with stronger generated-asset identity/ownership checks and strict `ServerUrlPolicy` URI loopback detection rather than substring `Contains("localhost")`. The only #56 changed path not present in #75 is the historical Unity editor phase log. |

**Integration decision:** #75 is the best single candidate to carry the #54 CI/security base and the validated #73 Unity work, but it is not merge-ready. Keep #54/#73/#56 open until PR #75 passes all gates and a maintainer explicitly confirms which PRs are superseded. Do not merge #54 or #73 separately into main while #75 is being treated as their integration candidate.

## B. Server/Core stacked PRs

| Parent | Child | Ancestry | Required order |
| --- | --- | --- | --- |
| #46 — deterministic input assembly | #52 — monotonic PlayerIds / bounded input slots | #52 is 16 commits ahead of #46, 0 behind | Review and land #46 first; update/revalidate #52 against the resulting main. |
| #47 — spawn fallback / exclusive boundary | #53 — fail closed when no safe spawn exists | #53 is 14 commits ahead of #47, 0 behind | Review and land #47 first; update/revalidate #53 against the resulting main. |

Both parent PRs target current main. Child PRs target their parent feature branches and must not be merged directly to main before their dependency is resolved.

## C. Mobile launcher / identity stack

| PR | Base / state | Risk |
| --- | --- | --- |
| #29 — Unity Editor test compilation | main / closed / not merged | Parent source branch remains the base of #30 despite the PR being closed unmerged. |
| #30 — Android GameActivity launcher | #29 branch | 12 commits ahead of #29; cannot be treated as independent main-targeted work. |
| #45 — persistent mobile identity and app icon | #30 branch at earlier SHA `bb89181` | Compare #30 to #45: 12 ahead / 1 behind at `bb89181`; update/reconcile the parent before child integration. |

**Required action:** reconstruct the #29 source change on a fresh branch from current main, then port #30 and #45 in order, or create one reviewed main-targeted integration PR containing the complete validated result. Do not close or merge child PRs independently while their parent is unresolved.

## D. Main-targeted PRs based on older main snapshots

These base commits are ancestors of current main; compare results show current main is ahead with no behind commits, so these are stale snapshots rather than proven divergent histories.

| PRs | Recorded base SHA | Current main ahead |
| --- | --- | ---: |
| #13, #12, #15, #10, #11 | `7cffd78` | 24 commits |
| #27, #28 | `4696443` | 1 commit |
| #24 | `1bdac65` | 3 commits |

Update these branches to current main (fast-forward/rebase as appropriate), inspect resulting diffs, and rerun exact-head checks before merge consideration. Do not rely on earlier CI from the old base.

## E. Remaining direct-main PRs requiring individual triage

These are not established as descendants of PR #75 or the stacked branches above. Review their current diffs, test evidence, review comments and dependencies individually:

- Core/server/network/gameplay: #17, #39, #44, #57, #69, #43, #64, #70, #46, #47, #13, #12.
- Unity/client/mobile: #58, #59, #60, #63, #71.
- CI, supply chain and dependency updates: #76, #77, #78, #24, #28, #10, #11.
- Documentation, operations, brand and agent workflow: #15, #27, #33, #35, #36, #41, #48, #49, #55, #61, #62, #67, #68, #72.

The lists above include the remaining independent PRs; stacked children and integration candidates are tracked in sections A–D.

## F. Recommended processing order

1. Keep #75 Draft while resolving Codacy's repeated 20 findings / 2 errors and the current GHAS Checkov/DevSkim alerts; account for the seven workflows removed by #75 and prove no required scanner coverage is lost.
2. Obtain independent human Unity/mobile and security review on the exact PR #75 head; build and inspect Android/iOS artifacts before treating mobile delivery as validated.
3. Resolve server/core parent PRs #46 and #47, then update children #52 and #53.
4. Reconstruct the closed-parent mobile stack #29 → #30 → #45 onto current main.
5. Refresh the eight stale-base PRs and rerun their required checks.
6. Triage remaining direct-main PRs by risk: ingress/security, deterministic Core, WebSocket lifecycle, Unity runtime, then docs/brand/operations and dependency bumps.
7. Merge only through reviewed PRs after exact-head checks and explicit human approval. Never merge, auto-merge, close, or delete branches as a cleanup shortcut.

## Safety boundary

No PR was merged or closed, no branch was deleted, and no changes were made to main, production, infrastructure, credentials or secrets by this audit. This document records verified metadata and compare results; it does not claim expert approval or release readiness.


## G. Governance and review gate

The active repository ruleset `Protect main` (ID `29515733`) requires:

- At least one approving review.
- CODEOWNER review.
- Approval of the latest push.
- All review threads resolved.
- Strict required status checks, including `bandit`, `Codacy Security Scan`, `DevSkim`, `Policy Gate`, `Run hadolint scanning`, `build-test-verify-smoke`, `gitleaks` and `scan-pr / osv-scan`.

The current `.github/CODEOWNERS` assigns all paths to `@live-egypt` only. No independent reviewer can satisfy the required CODEOWNER review while that remains the only owner and the PR author cannot approve their own PR. Add a qualified independent reviewer/owner through an authorized human governance change; do not bypass the ruleset.

PR #75 current exact head `4d2575d31eabdedc3a127014710d1df6bc6dc869`:
- CI run 51455894474: PASS (Release build 0 warnings/errors, NUnit 44/44, repository verifier, asset catalog, real WebSocket smoke and Policy Gate).
- Unity run 51455894577: PASS (EditMode 26/26, PlayMode 1/1, failed=0/skipped=0); artifact 17714591544, SHA-256 `77f336bfc81edc5771561d308a5c0f35868b686ab37d3af82d52b47413e36dff`. Android/iOS exports SKIPPED.
- Bandit 1.9.4 workflow: PASS, SARIF uploaded; separate Bandit code-scanning comparison is NEUTRAL due Defender/OSSAR configuration parity.
- Codacy run 51455894501: workflow PASS but scan NOT CLEAN/PARTIAL (20 issues, 2 errors; Checkov 6, Lizard 11, Prospector 2, ShellCheck 1; Semgrep partial + 7 ignored; PMD7 error; ShellCheck 0.9.0 below required 0.11.0).
- GHAS Checkov: FAIL / parity-neutral result (1 error, 1 warning); GHAS DevSkim: FAIL (3 errors, 11 notes); CodeQL: PASS.
- 19 unresolved automated review threads remain. No independent human CODEOWNER, security, Unity/mobile or QA approval is recorded.

The lists in section E repeat some parent/stale-base PR numbers for functional categorization; ancestry and merge order in sections B–D are authoritative.


---

## G. Live inventory correction — 2026-12-26

This addendum supersedes the earlier snapshot counts and earlier merge-readiness wording where they differ.

### Repository and uploaded source

- Live main: 44e4dad43b583edd414f93deef634ba1e07b9d07.
- Uploaded ZIP and Git bundle both represent 4625e41ffaae3d8071335fe8cc454e3e9f2ff800; all 163 tracked file paths and bytes match.
- Live main is three commits ahead of the uploaded commit in history, but its tree differs by only one added file: docs/PRODUCTION_READINESS_MANIFEST.md.

### Open PR count and ancestry

- 47 open PRs: 11 Draft and 36 non-Draft.
- 41 target main; 40 still record base SHA 4625e41 rather than live main 44e4dad. PR #55 is the only main-targeted PR in this inventory already based on 44e4dad.
- Stacked PR bases: #80 targets #75; #56 targets #54; #53 targets #47; #52 targets #46; #45 targets #30; #30 targets the closed, unmerged #29 parent.
- Do not treat a GitHub mergeable=true metadata value as a substitute for exact-head checks, review, or branch ancestry inspection.

### Integration overlap and recommended handling

| Workstream | PRs | Handling |
|---|---|---|
| Unity/CI/security | #73, #75, #80; overlaps #54 and #56 | #80 is the latest combined ingress-on-Unity candidate, but it is a large stack, not approved. Retarget/reconstruct from live main only after exact diff review; do not merge #73/#75/#54 separately. |
| Ingress/WebSocket | #17, #80 | #80 carries the #17 ingress file set; keep #17 as source/evidence until a clean main-targeted integration PR passes and is reviewed. |
| Wire/prediction | #57, #80 | Partial file overlap; #80 does not include every #57 changed path. Reconcile remaining #57 tests and semantics before closing it. |
| Player input mapping | #46, #52, #80 | #46 is parent of #52; #80 contains overlapping GameHost/slot changes but not all #52 phase-log paths. Verify semantics and test coverage; do not merge parent/child independently. |
| Spawn | #47, #53 | Keep parent-child order; #80 does not include the spawn implementation. |
| Simulation | #39, #47, #53 | Shared Simulation/GameConfig paths; compare behavior and deterministic replay before integration. |
| Documentation/agent registry | #41, #55, #61, #68, #72 and others | Resolve overlapping canonical docs first; avoid merging multiple stale copies of roadmap/security/runbook. |

### PR #80 exact-head evidence and caveats

- PR #80 base: integration/phase1-2-unity-ci-convergence-20261222 (PR #75 head 3c275a48...); head before scanner restoration: fdd6477f1c127e54687cd426380ac6ce93c9b4be.
- CI 51944870488 PASS: Release build 0 warnings/errors, NUnit 161/161, verifier, asset catalog, real WebSocket smoke and Policy Gate.
- Unity 51944870458 PASS: Personal activation; EditMode 26/26; PlayMode 1/1; result artifact 17911365190.
- Security 51944870470 PASS: Gitleaks and strict zizmor auditor reported no findings; OSV 51944870895 PASS.
- Android/iOS jobs were skipped because the manual build path is main-only. These are NOT RUN, not passes.
- PR #80 has no submitted human reviews and no inline review threads. PR #75 has 5 unresolved inline threads. The PR #80 run above was not main-targeted, so scanners restricted to PRs against main did not all run.
- PR #80's combined diff against main contains a broad CI, Unity, Core, Server and docs stack. GitHub compare reported 331 commits ahead / 3 behind main at the inspected head. Treat this as a history/stack complexity risk; prefer a clean integration branch from live main over merging a 331-commit stack as-is.

### Scanner coverage correction

- PR #75/#80 originally removed six workflows: CRDA, Debricked, EthicalCheck, Frogbot, MobSF and SecurityCodeScan.
- MobSF was unique mobile source scanning and has been restored on the integration branch as .github/workflows/mobsf.yml with immutable action pins, no persisted checkout credentials, and failing scan semantics (no --no-fail). Commits: 0c0da57334bd76bb0df5fdf8e26e88253d2b9692, b9815e0a3c08f4549c40ed25b87f3a8346ac7e8c.
- CRDA/Debricked are not claimed to have identical OSV coverage; Frogbot's privileged write workflow is replaced by weekly Dependabot; EthicalCheck remains not admitted due unverifiable upstream action source; SecurityCodeScan's legacy manual workflow remains out pending pinned/verified compatibility, with CodeQL as primary C# SAST but no exact parity claim.
- MobSF exact-head run after restoration: NOT RUN / PENDING.

### Merge disposition

No PR was merged, closed, rebased or auto-merged during this inventory. No main, production, infrastructure, credentials or secrets were changed. Merge is blocked by:
1. No independent human review on the network/security-sensitive #80 stack.
2. PR #75's five unresolved review threads.
3. Main-targeted full security workflows have not yet run against the combined integration head.
4. MobSF exact-head scan is pending.
5. Protected GitHub Environment resources, required reviewers, branch restrictions and environment-scoped secret migration remain NOT VERIFIED.
6. Android/iOS artifacts and physical-device validation remain NOT RUN.

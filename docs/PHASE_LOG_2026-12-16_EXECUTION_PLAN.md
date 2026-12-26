# PHASE LOG 2026-12-16 — Repository Consolidation and Execution Plan

## Initial status snapshot (captured at plan creation; superseded by live revalidation below)

| Check | Classification | Evidence |
| --- | --- | --- |
| Initial backlog inventory (43 PRs at capture time) | HISTORICAL | Recounted at 16:00+02: 44 open PRs and 52 branches; see live revalidation below |
| PR #54 initial head `91fa6fe` | HISTORICAL | Superseded by current head `b8e5c6c91f7a6545fd1336a96b172a1738ac2097`; exact-head run IDs are recorded below |
| PR #54 API merge | BLOCKED | 405 "New changes require approval from someone other than the last pusher"; sole collaborator is also sole pusher |
| Unity GameCI lane on open PRs | BLOCKED | Current GameCI preflight reports `UNITY_LICENSE=false`, while `UNITY_EMAIL` and `UNITY_PASSWORD` are present; Buildalon runner-time Personal activation has separate passing evidence on PR #21 |
| Main Policy Gate | FAIL (pre-existing) | Run 49111351638: dependency/project-file changes missing docs/DECISIONS.md entry; fixed by PR #48 |
| .NET build/test on this branch | NOT RUN | Docs-only change; CI runs on push |

## Blocking diagnosis

1. **Review rule deadlock.** `main` protection enables "Require approval of the most recent reviewable push".
   The repository has one collaborator (`live-egypt`, admin) who is also the pusher of every agent branch,
   so the rule can never be satisfied in-repo. Documented on PR #54.
2. **Unity pipeline mismatch.** The current GameCI lane requires `UNITY_LICENSE`, which is absent; `UNITY_EMAIL` and `UNITY_PASSWORD` are present. A Buildalon runner-time Personal activation path passed Unity EditMode/PlayMode on PR #21 without a manually supplied `.ulf`. Prefer consolidating on the Buildalon route in PR #51, then standardize its secret reference to `UNITY_EMAIL`; do not ask the maintainer to create `UNITY_LICENSE` unless the project deliberately retains GameCI.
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
    B1 --> D1[#46 + #52 combined input-slot correction]
    B1 --> E1[#47 + #53 combined fail-closed spawn correction]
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
    R --> S[Wave 3: combine #46+#52 and #47+#53; preserve #29>#30>#45/#51 without unsafe intermediate merges]
    S --> T[Wave 4: docs PRs]
    T --> U[Delete merged branches -> single main branch]
```

## Human actions required (cannot be automated)

1. Obtain an eligible independent reviewer for the latest reviewable push and required code-owner approval. Do not use an admin override, temporarily weaken the ruleset, or bypass required reviews. If the repository has no eligible independent reviewer, keep the PR blocked and ask a repository owner to establish a compliant review path before any merge.
2. Do not request a manually supplied `UNITY_LICENSE` while migrating to Buildalon. Standardize the Buildalon workflow to `UNITY_EMAIL` + `UNITY_PASSWORD`; retain the current GameCI failure as BLOCKED until that migration is merged and validated.
3. Record specialist review for PR #53 (spawn fail-closed), CI green at `dae3fdbd7a4a6ef4018acfe0809cd01981bbba0a`.

## Branch hygiene target

After each wave, merged branches are deleted and the surviving stack is re-rooted on the updated
`main`, converging the repository to a single canonical branch as required by the maintainer directive
of 2026-12-16 (full delegation recorded in docs/AI_USAGE_LOG.md).

## Checks note

Every status above refers to a recorded run ID or API-verified state on 2026-12-16.
No test that was not executed is reported as passing.


## Live revalidation — 2026-12-16 16:00 (+02:00)

This section supersedes the initial snapshot wherever a newer head or run is listed.

### Repository inventory and protection

- Default branch: `main`; current main SHA remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` (latest commit message: "Enable Unity IMGUI, physics and particle system modules").
- Current inventory: **52 branches** and **44 open pull requests**. The earlier 43-PR count is no longer current.
- Active repository ruleset: `Protect main` (ID `29515733`), target `refs/heads/main`.
- Ruleset requires one approving review, approval of the most recent reviewable push, code-owner review, resolution of review threads, strict required status checks, and prohibits branch deletion / non-fast-forward updates.
- Required checks include Codacy Security Scan, DevSkim, Policy Gate, Hadolint, Bandit, build-test-verify-smoke, Gitleaks and OSV.
- The branch-protection endpoint returned 403 to the connected integration; the repository ruleset endpoint was readable and confirms `require_last_push_approval=true`. PR #54 records the 405 merge refusal. Do not weaken or bypass the ruleset automatically.

### Exact-head evidence

| PR / purpose | Head SHA | Evidence and current classification |
| --- | --- | --- |
| #54 CI/security consolidation | `b8e5c6c91f7a6545fd1336a96b172a1738ac2097` | CI/Policy Gate PASS, run `49814279873`; Security PASS, `49814279837`; OSV PASS, `49814280651`; Unity lane FAIL, `49814279871` because `UNITY_LICENSE=false`. |
| #53 fail-closed spawn | `ad2340dfd4ab9e2c417465a40f3d94fd9468757e` | CI PASS, run `49798875383`: 53/53 NUnit tests, verifier PASS, real Kestrel/WebSocket smoke PASS. Security FAIL, `49798875360`, due inherited workflow findings. Unity FAIL, `49798875393`: Core DLL build PASS, license preflight FAIL, Editor tests skipped, Android/iOS skipped. |
| #52 bounded input slots | `0709995bcf806f7947e32694fb1ed8e127ab4e10` | CI PASS, run `49762873423`; Security FAIL, `49762873283`. Stacked on #46. |
| #46 deterministic input collection | `3dacdc7b35b28ed19acc1530f6be9db421920376` | CI PASS, run `49420325090`; Security FAIL, `49420325236`; OSV FAIL, `49420325672`. Its PlayerId-indexed array is not safe for lifetime-monotonic IDs without #52. |
| #47 spawn boundary | `6988034fb4ad6240036d67ebd9584f34891bba13` | CI PASS, run `49419721249`; Security/OSV/Unity FAIL on inherited gates. Its fallback is superseded by #53's fail-closed and separation logic. |
| #49 dependency/license register | `f0c1a0ff560716c25fdb577640f6493f3f98f930` | CI PASS, `49557767738`; Security FAIL, `49557767864`; OSV FAIL, `49557768323`. One DevSkim review thread remains unresolved on the Unity password-secret expression. |
| #50 workflow hardening | `be6e65c29167897f0cf2d3bf3d420a0e204112f7` | CI PASS, `49659587101`; OSV PASS, `49659587954`; Security FAIL, `49659587074`. Its workflow scope is consolidated by #54; close as superseded only after #54 is merged and verified. |
| #51 Unity launcher/supply-chain integration | `a346365ebcf2c8d47c582d15c0489df935831eed` | CI PASS, `49764281230`; OSV PASS, `49764281723`; Security FAIL, `49764281050`. No Unity Mobile exact-head run was returned. Its workflow uses Buildalon but still references `UNITY_USERNAME`; align it with `UNITY_EMAIL`. |
| #55 execution plan | `594fdfdc6a917042ac86f3214e4e9d802fbc3af0` | CI PASS, `49813104351`; Security FAIL, `49813104363`; OSV FAIL, `49813105274`. The plan's earlier PR count and #54 head are stale and are corrected by this update. |

### Unity Personal route — verified alternative

- PR #21 head `24fd3fb0a69c71925e582849263ace7772569d49` has a successful Buildalon runner-time activation workflow: activation run `49087139410`; Unity EditMode/PlayMode run `49087139393`.
- The test log confirms successful Personal activation through the Unity Licensing Client fallback, **EditMode 11/11** and **PlayMode 1/1**, zero failures and zero skips.
- This proves the Buildalon route on PR #21's tested tree; it does **not** prove PR #51 or current main. PR #21 is based on old main SHA `1bdac654...` and is not mergeable as-is. Treat it as implementation evidence, not as a merge candidate.
- Current main's GameCI workflow still requires `UNITY_LICENSE`; its latest observed preflight had `UNITY_LICENSE=false`, `UNITY_EMAIL=true`, `UNITY_PASSWORD=true`. Core DLL build succeeded, but Editor tests and mobile jobs did not execute.
- Preferred consolidation: use the Buildalon runner-time activation already present in #51 for Editor tests and manual Android/iOS builds; standardize the GitHub secret reference to `UNITY_EMAIL` and `UNITY_PASSWORD`; revise #49's register so it no longer claims the final pipeline requires a manually supplied `UNITY_LICENSE`. Keep Android APK and iOS Xcode export manual-dispatch only. Do not claim device or store readiness.

### Merge-order correction — do not merge known-incomplete parents alone

- **Do not merge #46 alone:** its fixed array indexes by PlayerId and drops inputs when lifetime-monotonic IDs exceed `MaxPlayers`. Combine #46 + #52 into one main-targeting review unit, or otherwise ensure the corrected #52 behavior is present before the combined change reaches main.
- **Do not merge #47 alone:** its historical fallback can still fabricate an unsafe point when no unobstructed point exists. Combine #47 + #53 into one main-targeting review unit, preserving fail-closed join/respawn/reset and 300 cm separation.
- #53's CI verifies 53 NUnit tests, repository invariants and real protocol smoke, but it does not measure the worst-case fallback scan. With a 4000 x 3000 cm arena, 10 cm scan step and 50 cm player-radius margins, the fallback visits up to 390 x 290 = **113,100 candidate points per full scan**. Add a bounded worst-case server/tick performance test for crowded and blocked spawn conditions before closing the performance/fairness gate; the existing 16-player 500/1000-tick stress tests do not exercise repeated full fallback scans.
- #52's unit tests validate `PlayerInputSlots`; add a real GameHost lifecycle integration test that joins/leaves/rejoins beyond 16 lifetime IDs and verifies that the newest active player's inputs still reach the simulation.
- #54's current exact-head CI/security/OSV checks pass. Its remaining Unity failure is the separate GameCI secret-path mismatch, not a failure of the CI/security remediation. Human security review and the active main ruleset remain mandatory.
- #48 remains the ADR-016 documentation correction for the Unity built-in module declarations. #49 must be rebased/reconciled with #54 and the Buildalon choice. #21 is evidence only; #51 is the better mobile integration candidate after secret-name and exact-head CI corrections.

### Current human gates

1. Satisfy the active `Protect main` review requirements through an independent eligible reviewer or a maintainer-approved ruleset decision. No automated bypass, merge, or ruleset mutation was performed.
2. Record qualified Core/gameplay specialist review for the combined spawn change and qualified server/network review for the PlayerId slot lifecycle.
3. Integrate and validate the Buildalon Unity path on the current integrated branch. No request to create or share a `.ulf` file is needed for that route.
4. Android APK validation, iOS Xcode export, physical-device tests, deterministic .NET/Unity/IL2CPP replay, load/soak and release gates remain separate and open.

### Actions performed in this revalidation

- Read-only GitHub audit plus this documentation correction on the existing PR #55 branch.
- No changes to `main`, no merge, no branch deletion, no secrets read or changed, no deployment or release.
- No Unity, Android, iOS, or physical-device build was run by this revalidation.

### PR #55 exact-head CI follow-up

- After the audit documentation push, PR #55 head `fe8b3bed2c565f1a950dfa9258d83a10be81cb06` was rechecked.
- OSV-Scanner run `49815886587` **FAIL**: job `153484937469` could not start because the inherited main-branch reusable workflow still references deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`.
- This is consistent with the known main-branch OSV issue addressed in the combined PR #54 tree; it is not evidence of a newly discovered package CVE.
- At recheck, CI, Security, Hadolint and several scanners were still queued/in progress. No PASS is transferred from the previous PR #55 head.



## Live follow-up — 2026-12-16 19:00 (+02:00)

### PR #55 exact-head workflow diagnosis

- Latest PR #55 head at recheck: `b0e0c92536f9260bdddbba413c4e7ecb5c1ce402`; base `main` remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- CI, SBOM, Hadolint, Bandit, DevSkim, Codacy, Bearer, OSSAR, MobSF, PSScriptAnalyzer and Microsoft Defender completed **PASS** on this head.
- OSV-Scanner run `49816284707` failed before scanning: runner setup rejected the inherited `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. This is a workflow bootstrap failure, not a package vulnerability finding.
- Security run `49816283605`: Gitleaks **PASS**; zizmor **FAIL**, exit code 14, reporting 149 findings (29 medium, 32 high, 88 suppressed; 29 unsafe fixes). The log includes actionable unpinned action references, broad permissions and checkout credential-persistence warnings. This is a real workflow-policy failure; it must not be relabelled as a harmless inherited failure or suppressed wholesale.
- PR #54 exact head `b8e5c6c91f7a6545fd1336a96b172a1738ac2097` still has its previously recorded CI/Security/OSV PASS results. Those results apply only to #54's head and do not transfer to #55 or `main`.

### Unity Personal activation secret-name alignment

- Inspected PR #30's inherited Buildalon-based Unity workflow. It activates Personal, runs separate EditMode and PlayMode tests, validates non-empty XML results, and gates Android APK / iOS Xcode export behind explicit manual inputs.
- Updated the three Buildalon credential references in `.github/workflows/arenastrike-unity-mobile.yml` from `secrets.UNITY_USERNAME` to `secrets.UNITY_EMAIL`, retaining `secrets.UNITY_PASSWORD`. Buildalon's documented `username` input expects the Unity account email; the secret name is a repository convention.
- Commit: `7492a8a42cfbf2bb0e9a3dd8b3e5598755b95393`, on PR #30 branch `fix/android-launcher-entry-pr29-20261214`. PR #51 is stacked on this branch and inherits the updated base when GitHub refreshes the comparison.
- Exact-head Unity workflow run `49853581947` completed **PASS** on commit `7492a8a42cfbf2bb0e9a3dd8b3e5598755b95393`. Artifact `17024783526` (`arenastrike-unity-test-evidence`, SHA-256 `9c5c27368bb0e83ce7a9aa4e66ca12023ecc7ebc6efd15176256e2a24022f3e6`) was downloaded and both XML reports inspected: EditMode **13/13 passed**, 0 failed/skipped; PlayMode **1/1 passed**, 0 failed/skipped. Personal activation, Editor installation, result verification and artifact upload all passed. Android APK and iOS Xcode export jobs were intentionally **skipped** because their manual dispatch inputs were not enabled; no mobile artifact or device test is claimed.
- The separate PR #49 Buildalon verification workflow already references `UNITY_EMAIL`; its GameCI mobile lane still requires `UNITY_LICENSE`. Do not conflate the two implementations or claim that PR #49 has migrated its GameCI lane.

### Review and merge safety correction

- The earlier text suggesting an admin override or temporarily unchecking the most-recent-push approval rule is withdrawn.
- The active `Protect main` ruleset remains authoritative. No bypass, ruleset weakening, merge, or branch deletion is authorized or performed. Obtain a qualifying independent review; otherwise leave the affected PRs open and blocked.

### Actions and limitations

- Updated PR #30 workflow file and documentation on PR #30/#51/#49/#55 branches. No source/runtime code, secrets, main branch, deployment or release changed.
- Unity Editor Personal activation and EditMode/PlayMode tests **were executed and passed** as recorded above. Android APK, iOS Xcode export and physical-device validation were not executed.


## Live follow-up — Unity results and cross-PR security gates — 2026-12-16

### Unity Personal activation: exact artifact evidence

- PR #30 head: `7492a8a42cfbf2bb0e9a3dd8b3e5598755b95393`; Unity run `49853581947` completed PASS.
- Job `153619210813`: Editor installation, Personal activation, EditMode, PlayMode, non-empty XML verification and artifact upload all completed PASS.
- Downloaded artifact `17024783526` (`arenastrike-unity-test-evidence`), SHA-256 `9c5c27368bb0e83ce7a9aa4e66ca12023ecc7ebc6efd15176256e2a24022f3e6`.
- Parsed `editmode-results.xml`: **13 passed / 0 failed / 0 skipped**.
- Parsed `playmode-results.xml`: **1 passed / 0 failed / 0 skipped**.
- Android APK and iOS Xcode export jobs were skipped because manual inputs were not requested. This is not a mobile build or device validation.

### Exact-head security / OSV results

- PR #30 head `7492a8a...`: CI PASS; Unity PASS; Security FAIL. zizmor reports 125 findings (25 medium, 24 high, 76 suppressed; 22 unsafe fixes). Gitleaks PASS.
- PR #51 head `9d8384f...`: CI PASS; OSV PASS; Security FAIL. zizmor reports 82 findings (5 high; 77 suppressed), including unpinned actions in `.github/workflows/crda.yml` and `.github/workflows/debricked.yml`. These legacy workflows are removed in PR #54's consolidation tree; their clean result must be revalidated after #54 is integrated. Do not dismiss the current failure as a pass.
- PR #49 head `545cef5...`: CI, SBOM, MobSF, PSScriptAnalyzer, DevSkim, Bearer, Hadolint, Bandit, OSSAR, Codacy and Microsoft Defender PASS; OSV fails at setup due deprecated `actions/upload-artifact` v3; Security fails (27 high, 29 medium in zizmor; Gitleaks PASS).
- PR #55 head `7395c15...`: CI and listed static scanners pass; OSV fails at setup for the same deprecated v3 artifact action; Security fails (27 high, 29 medium; Gitleaks PASS).
- GitHub's official notice states that upload-artifact/download-artifact v3 was disabled on GitHub.com from 2025-01-30; upgrade to v4+ is required. Source: https://github.blog/changelog/2024-04-16-deprecation-notice-v3-of-the-artifact-actions/.
- PR #54 exact head `b8e5c6c...` remains the known security/OSV consolidation candidate: CI, Security and OSV PASS. Its Unity GameCI lane fails separately due missing `UNITY_LICENSE`; do not confuse it with the now-passing Buildalon route in PR #30.

### Merge-order and review gates

- PR #30 is stacked on PR #29 (base `fix/unity-editor-compilation-20261213`); PR #51 is stacked on PR #30. Keep the dependency order intact.
- PR #49 is still based on `main`; it is not yet proven clean against the PR #54 security consolidation tree.
- PR #54 must receive independent eligible review and satisfy the active `Protect main` ruleset before integration. Do not bypass review or merge controls.
- No source/runtime changes, secrets access or changes, merge, main-branch mutation, branch deletion, deployment or release occurred in this follow-up.


### PR #55 post-documentation commit verification

- Latest PR #55 head after the Unity evidence update: `8c5a95ae622f5fbb71dc560f6c2919908d3514bc`.
- CI, Codacy, Bandit, OSSAR, Bearer, Hadolint, DevSkim, MobSF and PSScriptAnalyzer: PASS on this exact head.
- Anchore Syft and Microsoft Defender were still running at the latest poll; no final result is claimed for those.
- Security run `49856059314`: Gitleaks PASS; zizmor FAIL with 149 findings (29 medium, 32 high, 88 suppressed; 29 unsafe fixes).
- OSV run `49856060120`: fails at job setup due the same deprecated upload-artifact v3 reference. GitHub's deprecation notice confirms v3 has been disabled on GitHub.com since 2025-01-30.
- This latest result supersedes earlier PR #55 head references for current status; earlier exact-head evidence remains historical only.


## Live revalidation — 2026-12-20 (current GitHub state)

### Repository baseline

- Default branch: `main`; current SHA: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` (commit dated 2026-12-13).
- Open pull requests: **39** (GitHub API, `state=open`, `per_page=100`).
- Branch refs: **65**, including `main` (GitHub API, `per_page=100`). The repository has not converged to the one-branch target.
- Ruleset `Protect main` remains active per the preceding verified snapshot. No bypass, ruleset edit, merge, close, or branch deletion was performed in this revalidation.

### Exact-head PR checks

- PR #54 head `b8e5c6c91f7a6545fd1336a96b172a1738ac2097`, base `main`: 93 commits ahead, 0 behind. CI (`49814279873`), Security (`49814279837`), and OSV (`49814280651`) PASS. Unity Mobile Build (`49814279871`) FAILS at validation of `UNITY_LICENSE`; Android and iOS jobs are skipped. PR has no APPROVED review; the only review state returned is COMMENTED by `github-advanced-security`; one review thread is resolved.
- PR #56 head `0c7ecfc534cf8deba757b5f48b6a13369e71ceff`, base PR #54: 107 commits ahead of `main`, 0 behind. CI (`50110048593`), Security (`50110048702`), and Unity (`50110048706`) PASS. Unity EditMode/PlayMode pass, but Android and iOS jobs are SKIPPED. No human reviews or review threads were returned. Keep #56 stacked on #54 until a deliberate retarget/rebase and exact-head rerun.
- PR #54 removes six scanner workflows: Bandit, CRDA, Debricked, Frogbot, MobSF, and Security Code Scan. Other scanners remain, but this revalidation has not established equivalent coverage for every removed scanner. Treat scanner coverage mapping as an open review gate, not as an assumed consolidation success.
- PR #54 changes Appknox from `workflow_run` to manual `workflow_dispatch`. This avoids a privileged artifact-trigger chain but removes automatic post-build scanning; the manual operating procedure and its owner must be accepted before merge.
- PR #55 remains a documentation-only convergence plan (3 files; 232 additions at the fetched head). Its historical counts (44 PRs / 52 branches) are superseded by this live inventory. This section is the current snapshot; do not rewrite the historical evidence as if it were current.
- PR #17, #57, #59, #52, #53, #69 and #70 remain open at their previously fetched heads. They still require exact-head test/security revalidation and dependency-aware review before merge. In particular, #52 is stacked on #46 and #53 is stacked on #47; do not merge the parent changes alone if the child contains the required correctness fix.

### Convergence policy

- Keep `main` as the only long-lived branch. Integrate accepted PRs in dependency order, preferably with **Squash and merge** when each PR is one logical change and its intermediate commits are not individually valuable. This reduces branch-history noise while retaining the PR discussion and a reviewable logical commit.
- After a PR is merged, delete only its merged head branch when no open PR uses it as a base or head. Never delete an open PR's branch to force convergence.
- Closing a PR is not equivalent to integrating it. Before closing as superseded, prove every required change is present in the accepted successor diff and record the replacement PR.
- GitHub retains PR discussion and commit history associated with the PR; branch cleanup does not erase the audit trail. Do not attempt destructive rewriting of `main` history to make the repository appear to have one commit.
- Final one-branch checkpoint requires: one branch ref (`main`), zero open PRs, all intended changes traceable to merged PRs, green required checks on `main`, reproducible .NET and Unity Editor evidence, explicit Android/iOS build evidence, and a clean clone/build procedure.

### External specialist evidence

- GitHub recommends full-SHA action pins and least-privilege workflow permissions; its workflow dependency lockfile can also lock direct and transitive action dependencies. Review #54 against these controls and confirm scanner coverage before approval: https://docs.github.com/en/actions/reference/security/secure-use and https://docs.github.com/en/actions/concepts/security/workflow-dependency-lockfiles.
- GitHub's branch guidance says branches should be deleted only after merge/closure and that open PR references constrain deletion; squash merging is appropriate when many small commits represent one logical change: https://docs.github.com/en/pull-requests/reference/pull-request-merges and https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-branches-in-your-repository.
- Unity documents that `.meta` files hold asset GUIDs and import settings and must remain with their assets; the current Unity project inventory still needs a dedicated asset/GUID audit before adding scenes or art: https://docs.unity.com/en-us/engine/6000.7/manual/assets-and-media/import-assets/asset-metadata.
- OWASP recommends validating WebSocket Origin against an explicit allowlist, validating every message, setting size limits, rate-limiting, and logging security events without sensitive payloads: https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html.
- Microsoft requires forwarded headers to come from explicitly trusted proxies/networks in current ASP.NET Core versions; deployment-specific proxy values must be verified, never guessed: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0.

### Actions in this revalidation

- Updated this phase log on PR #55's existing branch only. No source/runtime code, workflow, dependency, secret, `main`, ruleset, merge, PR closure, branch deletion, deployment, or release was changed.
- Remaining work is still gated on independent specialist approval for security-sensitive and gameplay/networking changes, exact-head CI, and branch-protection requirements.


## Convergence addendum — 2026-12-20 (commit ancestry, reviewer model, Unity secrets)

This addendum is based on a fresh GitHub API inspection of PR metadata, branch refs, exact-head workflow runs, review records, workflow source, CODEOWNERS, and commit lists. It supersedes no historical evidence; it adds current decisions and blockers.

### Current repository and governance facts

- `main`: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- Open PRs: 39. Branch refs: 65, including `main`.
- Ruleset `Protect main` (ID `29515733`) is active and requires one approval, CODEOWNERS approval, approval of the most recent reviewable push by someone other than that pusher, resolved review threads, and required status checks.
- `.github/CODEOWNERS` currently assigns `*` and the relevant security/Core/Unity paths to `@live-egypt`. The required independent latest-push approval cannot be supplied by the same account that pushed the latest commit. No bypass or ruleset weakening is recommended.
- Required human path: add a qualified, independent reviewer with repository write permission and ensure the reviewer is an eligible code owner for the paths under review. Keep the review approval tied to the exact head SHA; any subsequent push requires revalidation.

### Commit ancestry review and merge method ruling

- PR #54: head `b8e5c6c91f7a6545fd1336a96b172a1738ac2097`; base is current `main`; GitHub compare reports 93 commits ahead and 0 behind. The PR diff contains 31 files, all workflow/configuration/documentation paths (no gameplay source files). GitHub's PR commit endpoint returns 93 commits. Exact-head CI/Policy Gate, Security, and OSV passed (runs 49814279873, 49814279837, 49814280651); Unity workflow failed its `UNITY_LICENSE` preflight (run 49814279871), and Editor tests plus Android/iOS jobs were skipped.
- PR #56: head `0c7ecfc534cf8deba757b5f48b6a13369e71ceff`; base is PR #54's branch; 14 commits and 10 changed files. CI, Security, and Unity Editor passed (runs 50110048593, 50110048702, 50110048706). Exact Unity XML evidence: EditMode 11/11, PlayMode 1/1; artifact 17141882138, SHA-256 `810be26d984ee45e42718548549b56671a09f36cbb8f1a3bfa93b8dbe3edee01`. Android and iOS jobs were skipped, not passed.
- **Ruling:** preserve #54's commit ancestry with a normal merge commit if and when the independent review and all required checks pass. Do not squash #54 while #56 is stacked on it unless the 14 #56 commits are first reconstructed onto the resulting main commit and revalidated. A squash-only merge would not preserve the #54 head as an ancestor of #56 and would make the existing stack unsuitable as-is.
- After #54 is merged, keep its source branch until #56 is retargeted to `main`, merge-base and file diff are rechecked, and exact-head CI is green. Then delete the #54 branch only when no open PR references it.

### Unity credential trust-boundary finding

- PR #56's `.github/workflows/arenastrike-unity-mobile.yml` permits the Unity test job for same-repository `pull_request` events and passes `UNITY_EMAIL` and `UNITY_PASSWORD` to the Buildalon Personal activation action. Its fork guard skips fork PRs, but does not exclude same-repository PRs.
- This is a **potential credential exposure path for future write-capable contributors**, not evidence that a credential was stolen or that the current workflow was exploited. GitHub documentation distinguishes fork PRs (secrets withheld) from same-repository branch PRs (which can access repository secrets).
- Review comment recorded on PR #56 (comment 7888221055). Before adding write-capable contributors or transferring the repository to an organization, require one of these designs:
  1. dedicated protected GitHub Environment for Unity credentials, with an eligible independent required reviewer, self-review prevented, and explicit review of PR code before releasing environment secrets; or
  2. keep PR checks secret-free and run credentialed Unity activation only on a trusted post-merge `push` or an explicitly authorized manual workflow.
- Do not implement either path in the overlapping workflow file until #54/#56 ownership and base sequencing are coordinated. Verify the account/plan can use the required environment protection rules before selecting option 1.

### Scanner coverage and exact-head review gates

- PR #54 deletes Bandit, CRDA, Debricked, Frogbot, MobSF, and SecurityCodeScan workflow files. Its remaining checks pass on the exact head, but this alone does not establish one-for-one replacement coverage. Security-owner review must accept the scanner-to-control coverage matrix and the reduced Appknox trigger (manual scan of a validated main APK rather than automatic PR artifact scanning).
- PR #55's own prior Security failure is caused by zizmor findings in the inherited main workflow set, and OSV fails at job setup on the deprecated upload-artifact v3 reusable workflow in the old base. Do not use those old failures as evidence against the consolidated #54 tree; equally, do not call them fixed until the updated PR #55 head reruns the checks after its base is updated.
- PR #46+#52 and #47+#53 stay as coupled dependency pairs. Review exact head, check-run output, and source diffs together before any retarget or merge.

### Ordered convergence workflow

```mermaid
flowchart TD
  A["Independent reviewer and CODEOWNERS path"] --> B["Review PR #54: workflow pins, permissions, scanner coverage"]
  B --> C{"Independent approval + all required checks?"}
  C -->|No| D["BLOCKED; preserve PR and branches"]
  C -->|Yes| E["Merge #54 preserving ancestry"]
  E --> F["Retarget #56 to main; recheck diff and merge base"]
  F --> G["Resolve Unity secret trust boundary"]
  G --> H["Run Editor tests and explicit Android/iOS jobs"]
  H --> I{"Exact-head checks and specialist reviews pass?"}
  I -->|No| J["Fix root cause on a focused branch and rerun"]
  J --> H
  I -->|Yes| K["Integrate coupled Core/Server and gameplay PR pairs"]
  K --> L["Revalidate remaining PRs and close only proven superseded work"]
  L --> M["Delete only branches with no open PR references"]
  M --> N["Verify one branch: main"]
  N --> O["Create and verify source archive for local checkout"]
```

### External specialist references reviewed

- GitHub protected branch rules and most-recent-push / CODEOWNERS review requirements: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches
- GitHub Actions secure use and the risk of secrets in same-repository PR contexts: https://docs.github.com/en/actions/reference/security/secure-use and https://docs.github.com/en/actions/concepts/security/compromised-runners
- GitHub Environments, required reviewers, and environment-scoped secrets: https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments
- Unity guidance on committing each asset's `.meta` file because it carries GUID and import settings: https://unity.com/how-to/organizing-your-project and https://unity.com/blog/author-scenes-and-prefabs-with-verson-control
- Current community evidence: GameCI issue #336 reports Personal-license activation failures under Unity 6.3 / GameCI v4 in October 2026; this supports keeping the already validated Buildalon route under exact-head verification rather than reverting blindly to GameCI: https://github.com/game-ci/unity-test-runner/issues/336
- Unity Discussions 2026 thread on UI links missing after Git pulls independently reinforces that new Assets entries must be committed with matching `.meta` files: https://discussions.unity.com/t/unity-ui-link-missing-after-github-pull/1711961

### Actions taken in this addendum

- Added a security-review comment to PR #56 (comment 7888221055) describing the Unity secret boundary and safe design alternatives.
- No application source, workflow file, manifest, secret, ruleset, main ref, PR state, or branch ref was changed.
- This addendum is documentation-only and must receive a new exact-head CI run after the commit is made. It is not an approval or merge authorization.


## Audit wave 2 — 2026-12-20 (mobile, brand, Termux and CI helper tooling)

This section records the later PR reviews and the new hygiene PR. It does not convert any review comment into approval or authorize a merge.

### Live inventory
- `main` remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` (2026-12-13).
- Open PRs: **40**.
- Branches: **66** (including `main` and the new PR #71 branch).
- The active `Protect main` ruleset remains unchanged. No independent code-owner/latest-push approval was recorded on the reviewed PR set.

### Unity generated-output hygiene — PR #71
- Created branch `chore/ignore-unity-generated-assets-20261220` from current main and opened PR #71.
- Commit: `191b07f8205929c4f191388bbd4258c3495c98fe`.
- One-file change: ignore `UnityClient/Assets/Branding/` and `UnityClient/Assets/Generated/`, which the Editor scripts recreate; retain the editable SVG source under `docs/brand/masters/`.
- Exact-head CI / Policy Gate / Release build / NUnit / verifier / Kestrel-WebSocket smoke: PASS, run `50638784517`.
- Gitleaks PASS, Security/zizmor FAIL due 149 inherited findings in main workflows, run `50638784409`.
- OSV FAIL before scanner startup because of inherited deprecated `actions/upload-artifact` v3, run `50638784813`.
- DevSkim, PSScriptAnalyzer, Hadolint, Bearer, Bandit, Syft, Codacy, MobSF, OSSAR and Microsoft Defender: PASS on the exact head.
- PR #71 remains open; do not merge until the common CI/security workflow base and independent review are satisfied. This housekeeping change does not create Unity `.meta` files for tracked assets.

### AssetCoroner — PR #28 is not merge-ready
- Exact PR head: `0101d3224a809210c8ba830c4aa438d1bb3982e5`; 10 files / 266 additions; base is one commit behind current main.
- Exact workflow log `49238211712` / job `151478105105` shows `GITHUB_PR_NUMBER` empty and logs **“Running push/audit engine”** on the PR merge SHA `d0d619140fef99b4858eac56f11b523dfa7793ba`. The action therefore did not run PR review or Unity GUID scan. The workflow must pass `github.event.pull_request.number` to the action's `pr-number` input and verify the PR engine path.
- Upstream action revision `8cb7b0bacf19913dc65faed7cf7c2accf6865bed` calls nested `actions/setup-dotnet@v4` by mutable tag and is unsigned/unverified according to GitHub's commit-verification object. The consumer pin alone does not pin nested dependencies.
- Upstream `AuditEngine` measures Git tree blob sizes and guesses LFS pointers from a 100–200 byte size range; it does not parse the actual LFS pointer's declared object size in the scheduled audit. Large LFS objects are therefore undercounted, and small non-LFS blobs can be misclassified.
- `ScanConfig.WarnOnOrphanedMeta` is declared and enabled in `.github/assetcoroner.yml`, but the inspected `ScanEngine` does not call the orphan-meta helper; the option has no effect in this revision.
- The weekly stale workflow marks at 30 days and closes 14 days later. Drafts are exempt; roadmap PRs are not explicitly exempt. Require maintainer acceptance of the policy before enabling it.
- Review comment with exact findings: PR #28 comment `7888800793`.
- Exact-head CI pass does not validate the missing PR engines. Security/OSV remain inherited baseline failures (runs `49238211647` and `49238212012`).

### Termux import safety — PR #62
- Exact head `b439e2f6cecb2f27d288d39eb01ebc3b50eff1d7`, one-file change.
- The new default `BRANCH=main` conflicts with `git switch -c "$BRANCH" origin/main` because clone already creates local `main`.
- If fixed without changing the later push logic, the script explicitly invites a direct push to protected `main`; this violates the repository's PR-only policy.
- Required design: use a temporary import/review branch by default, hard-refuse `BRANCH=main` before commit/push, handle existing local/remote branches, and keep the final PR-to-main flow. Exact-head CI PASS `50428020114`; Security FAIL `50428020103`; OSV bootstrap FAIL `50428020424`.
- Review comment: PR #62 comment `7888812710`.

### Unity activation runbook — PR #67
- Exact head `9e8de1d5158e9f0be18683bf80cf095e7075db11`; one documentation file.
- GameCI's current Personal activation guide still describes a locally activated ULF from Unity Hub; its current troubleshooting guide warns that the old manual Personal ALF portal flow is no longer supported. The `unity-license-activate` CLI repository describing ALF-to-ULF automation does not establish that the legacy portal flow is currently supported.
- Buildalon documents runner-time Personal activation using the Unity Licensing Client/CLI and Unity credentials. PR #56 proved Editor tests on its own open stacked head (EditMode 11/11, PlayMode 1/1, run `50110048706`), but not Android/iOS.
- Keep Buildalon as the preferred migration candidate for this phone-only workflow (pending #54/#56 review and merge), not as a feature already on main. Keep GameCI/ULF as a clearly labelled current-main/legacy route until migration is accepted.
- Review comment: PR #67 comment `7888815511`.
- External references: https://game.ci/docs/github/activation/ ; https://game.ci/docs/troubleshooting/common-issues/ ; https://www.buildalon.com/docs/actions/activate-unity-license

### Branding and source provenance — PR #33
- Large Draft PR: 21 files, +1,498 lines, 122 commits; explicit human approval and independent brand/IP/security review required before further integration.
- DTCG validation passed (27 tokens) and 17/17 contrast pairs passed 4.5:1 in run `49228445890`.
- The source ZIP `docs/brand/source/QARAR_Full_Brand_Kit.zip` is absent; the workflow emits a notice and skips the source archive validation. The overall workflow's green result does not mean source provenance or original artwork was verified on this PR head.
- `verify_brand_assets.py` records size/hash mismatch but continues to open the archive and read entries. Harden by failing immediately on mismatch before ZIP processing and applying per-entry/total uncompressed-size limits. It does not extract paths to disk; the current Bearer path alert is not, on its own, evidence of a Zip Slip write.
- DevSkim hits on long SHA-256 strings and DTCG token names appear likely false-positive classes, but must receive a narrow documented disposition; never suppress the rule globally. Keep Bearer resource-amplification review separate.
- Rights/ownership for QARAR source and ArenaStrike/CostOfStaying derivatives remain unverified; checksum is integrity evidence, not proof of authorship/licensing.
- PR #45's C# icon generator and the SVG master are different sources; designate one canonical editable source and obtain brand-owner approval.
- Review comment: PR #33 comment `7888757835`.

### Unity platform release gates carried forward
- PR #45 uses `AndroidApiLevelAuto`, which is runner-SDK-dependent. Pin an explicit Google Play compliant target (API 36+ under the August 2026 policy) and keep minimum API 31 separate.
- PR #45 uses `UNITY_USERNAME` while #54/#56 use `UNITY_EMAIL`; standardize one canonical secret name, without reading or copying secret values.
- `AppIdentityInitializer.cs` lacks a committed Unity `.meta` file; generate it with the actual Editor.
- Adaptive icon configuration success is not APK build, install, launcher, signing, or device QA. PR #45's APK and iOS jobs were skipped.
- Same-repository PR jobs can access repository secrets; the fork guard alone is insufficient before adding more write-capable collaborators. Use an independently reviewed protected Environment or run credentialed Unity jobs only on trusted post-merge/manual workflows.

### Actions in this wave
- Added review comments to PRs #28, #33, #45, #56, #62 and #67, plus the prior comments recorded in their PR threads.
- No PR was merged, no branch deleted, no source or workflow file modified in these reviews, and no secrets or rulesets were accessed or changed.
- This section is a documentation-only update. Its exact-head CI/Security/OSV results must be fetched after commit; no result from the previous PR #55 head may be reused.


## Live revalidation — 2026-12-21

This section supersedes previous inventory counts and head-status snapshots where they differ.

### Repository state
- Default branch: `main`.
- Main SHA remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`; the latest main commit remains dated 2026-12-13.
- Live inventory: **40 open PRs and 66 branch refs**.
- Active ruleset: `Protect main` (#29515733), with one required approval, CODEOWNERS review, approval of the latest reviewable push by someone other than that pusher, required review-thread resolution, and required status checks.
- Do not disable these safeguards or use the available bypass path to force convergence.

### New / updated PR exact-head evidence

| PR | Exact head | CI / test evidence | Remaining blockers |
| --- | --- | --- | --- |
| #69 bot evade-cover fix | `d3a4b7f1eb15d6d21ca28a71bcb3ccaf89f0d87a` | Policy Gate and build-test-verify-smoke PASS, run `50676378558`; NUnit **47/47 PASS**; repo verifier and real Kestrel/WebSocket smoke PASS. | Security/zizmor FAIL, run `50676378566`; OSV fails before scanner startup, run `50676379034`; Unity license preflight fails, Editor tests skipped, Android/iOS skipped, run `50676378583`. No submitted review recorded. |
| #71 Unity generated-output ignore | `191b07f8205929c4f191388bbd4258c3495c98fe` | CI + Policy Gate PASS, run `50638784517`; Bandit and the other listed static scanners PASS. | Security/zizmor FAIL, run `50638784409`; OSV fails before scanner startup, run `50638784813`; common main workflow defects. The four-line .gitignore change does not introduce these failures. |
| #56 Buildalon Unity pipeline | `0c7ecfc534cf8deba757b5f48b6a13369e71ceff` | CI PASS `50110048593`; Security PASS `50110048702`; Unity EditMode/PlayMode PASS `50110048706`. | Android APK and iOS export jobs were SKIPPED; PR remains Draft and stacked on #54. |
| #54 workflow consolidation | `b8e5c6c91f7a6545fd1336a96b172a1738ac2097` | CI/Policy Gate PASS `49814279873`; Gitleaks/zizmor PASS `49814279837`; OSV PASS `49814280651`. | Unity GameCI license preflight FAIL `49814279871`; no eligible human approval is recorded. Scanner coverage trade-off review remains open. |
| #55 execution plan | `74e0b17e228b3e415af1d9d584fdcd2615cd2b1a` (before this update) | CI + Policy Gate PASS `50640222410`; Gitleaks PASS in `50640222407`. | zizmor FAIL in `50640222407`; OSV fails at setup in `50640222694` because the inherited workflow references deprecated `actions/upload-artifact` v3. |

### Unity asset identity audit

The current `main` Git tree contains 28 non-`.meta` files under `UnityClient/Assets`, but only 4 sibling `.meta` files are tracked. **24 existing Assets files lack sibling metadata**, including runtime scripts, Editor scripts, test scripts, the Android manifest, and catalog/documentation assets.

This is a pre-existing project-integrity gap; PR #71 does not create it and its new ignore patterns do not ignore `.meta` files. Unity metadata must be generated/imported by the pinned Editor, preserved with the asset, and checked into source control. Do not fabricate GUIDs manually or regenerate identifiers for assets that already have stable references.

The tracked `UnityClient/Assets/Scenes` path currently contains a README rather than a committed `.unity` scene. Confirm with the Unity specialist whether the editor setup script intentionally generates the runtime scene and whether the generated scene must be persisted for deterministic local opening/builds.

### Review notes posted in this wave
- PR #69: focused code review found no blocking defect in the current evade diff; the 30 cm candidate safety check is conservative relative to maximum 28 cm/tick sprint speed. This is an AI-assisted comment, not a human specialist approval. Comment `7920029109`.
- PR #71: documented the 24 missing sibling .meta files and the required Unity metadata migration. Comment `7920028224`.
- These review notes do not satisfy the repository's independent human review or CODEOWNERS requirements.

### Updated integration and convergence sequence
1. Obtain an eligible independent reviewer and domain reviews for CI/security, server/networking, Core/gameplay, and Unity/mobile. Do not merge through a bypass.
2. Resolve the PR #54 scanner-to-control coverage matrix and Appknox artifact-scan trigger decision; validate required status contexts on the exact candidate head.
3. After #54 is approved and merged through the ruleset, rerun all required workflows on the resulting main SHA. Retarget/rebase #56 and #71 onto the accepted main, then rerun their exact-head checks.
4. Run explicit Android APK and iOS Xcode export jobs on the validated Buildalon path. Device installation, launch, performance, and thermal checks remain separate acceptance gates.
5. Generate and commit Unity .meta files through the pinned Unity Editor; verify GUID stability, serialized references, and the actual startup scene.
6. Integrate #46+#52 and #47+#53 as inseparable dependency pairs, with fresh exact-head tests and qualified server/Core review.
7. For each remaining PR, compare its unique commits and file changes against the newly validated main. Merge, close as superseded, or archive with a documented reason; delete a branch only after its content is confirmed integrated or intentionally retained elsewhere.
8. Keep `main` as the only surviving branch only after all required work is merged and all non-main branch references are safely disposable. Preserve Git history and PR records; do not rewrite commits or attempt to delete PR records.

### External specialist references rechecked
- GitHub secure-use guidance: https://docs.github.com/en/actions/reference/security/secure-use
- GitHub secure `pull_request_target` guidance: https://docs.github.com/en/actions/reference/security/securely-using-pull_request_target
- GitHub protected-branch and latest-push approval rules: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches
- Unity asset metadata and GUID documentation: https://docs.unity.com/en-us/engine/7000.0/manual/assets-and-media/import-assets/asset-metadata
- Unity project organization guidance: https://unity.com/how-to/organizing-your-project

### Scope and limitations
This is a documentation-only audit update. No application code, workflow, dependency, secret, ruleset, production setting, or `main` ref was changed. No PR was merged or closed and no branch was deleted. Android/iOS builds and physical-device testing remain NOT RUN. Independent human specialist approval remains BLOCKED until a qualified reviewer is added and records approval.


## Branch convergence audit — 2026-12-21

Live comparison against `main` was performed for all 25 branch refs that had no matching open PR at the time of the inventory. The results below are a cleanup classification, not permission to discard unique commits.

### Safe no-op candidates (verify then delete only after owner confirmation)
- `docs/agent-capability-matrix-20261213`: **0 ahead / 1 behind**, no unique commits or changed files.
- `fix/android-launcher-entry-20261214`: **0 ahead / 0 behind**, exactly the current main commit, no unique commits or changed files.

These are the only two unmatched branches proven to contain no commits ahead of main in this comparison. The GitHub connector available for this task did not expose a branch-delete action, so neither was deleted.

### Stale one-commit dependency branches
- `ci/unity-license-pin-fix-20261212`: 1 ahead / 18 behind; changes only `.github/workflows/unity-license.yml`.
- `dependabot/github_actions/codacy/codacy-analysis-cli-action-4.4.7`: 1 ahead / 24 behind; changes only `.github/workflows/codacy.yml`.
- `dependabot/github_actions/microsoft/setup-msbuild-3.0.0`: 1 ahead / 24 behind; changes only `.github/workflows/securitycodescan.yml`.
- `dependabot/github_actions/nuget/setup-nuget-3.1.0`: 1 ahead / 24 behind; changes only `.github/workflows/securitycodescan.yml`.

These should be closed/deleted only after confirming the dependency updates are obsolete or represented by current workflow versions. The last two both target the same old workflow and require a single coordinated disposition.

### Unique work that must not be deleted without integration or archival
- `automation/dxf-acis-manifold-verifier`: 2 ahead / 26 behind; unique DXF workflow.
- `brand/production-system-2026-12`: 7 ahead / 0 behind; brand system, asset manifest, production readiness and verifier.
- `ci/asset-coroner-20261214`: 67 ahead / 3 behind; broad CI/security and asset-coroner history.
- `ci/pin-actions-fix-recurring-20261212`: 75 ahead / 0 behind; broad workflow consolidation and CI remediation history.
- `ci/unity-personal-license-activation`: 63 ahead / 3 behind; Unity license, asmdef, test, package and docs work.
- `docs/phase-execution-control-20261214`: 15 ahead / 0 behind; execution control and phase docs.
- `docs/qarar-brand-handoff`: 7 ahead / 0 behind; QARAR/brand handoff docs.
- `docs/unity-module-admission-adr`: 3 ahead / 0 behind; Unity module admission ADR and decision log.
- `fix/round-spawn-invariants-20261211`: 24 ahead / 24 behind; Core spawn/world rules/BotBrain/Wire/tests.
- `fix/unity-editor-compilation-20261213`: 27 ahead / 0 behind; Unity asmdefs, metadata, Editor and test setup.
- `fix/websocket-frame-validation-20261211`: 18 ahead / 0 behind; server connection manager and smoke test.
- `integration/unity-launcher-supply-chain-20261216`: 77 ahead / 0 behind; combined Unity build, supply-chain and CI work.
- `maintenance/remove-unused-workflows-20261212`: 16 ahead / 3 behind; workflow removals and integration docs.
- `security/unity-release-cache-hardening`: 5 ahead / 0 behind; Unity cache/release hardening.
- `security/workflow-supply-chain-hardening-20261215`: 14 ahead / 0 behind; workflow supply-chain changes.
- `vibe/bot-aim-round-timer-46354e`: 53 ahead / 0 behind; bot/gameplay/Core/server changes plus inherited CI history.
- `vibe/docs-ci-accuracy-56548c`: 1 ahead / 0 behind; CI and Termux documentation.
- `vibe/docs-workflow-names-56548c`: 1 ahead / 0 behind; roadmap/security documentation.
- `vibe/phase0-evidence-log-43e2dc`: 1 ahead / 1 behind; evidence log and AI usage log.

Several large ahead counts are inherited branch history, not a count of unique source files. In particular, branches with similar workflow file lists may be ancestors, descendants, or superseded alternatives; compare merge-base, exact PR ancestry, and per-commit diffs before selecting a canonical integration path.

### Integration rules
1. Do not delete the 19 unique-work branches above based on branch age or naming.
2. Resolve overlapping CI/Unity work through the #54 → #56 candidate stack and compare it against the orphan branches before closing any of them.
3. Resolve brand work through the open brand PR and compare both brand branches; preserve unique handoff documents and design-system content.
4. Integrate Core/server changes only after dependency-aware review of the related open PRs and branch commit graphs.
5. For each stale Dependabot branch, record whether its proposed version is already present, superseded, or still needed before deletion.
6. After the final integration, re-run all required checks on the resulting main SHA, then delete only branches whose unique commits are integrated or intentionally archived. Preserve PR and commit records.

### PR #55 current exact-head CI status
At head `b09708373f32327e91ed81e91c567f98e3ae4bc3`:
- CI + Policy Gate: **PASS**; NUnit **44/44 PASS**; repo verifier and smoke checks completed successfully (run `50853364068`).
- Gitleaks and several scanners: PASS.
- zizmor: **FAIL**, 149 findings (29 medium, 32 high, 88 suppressed; 29 unsafe fixes) (run `50853363368`). One explicit finding is unpinned `buildalon/unity-action@v4` in `.github/workflows/unity-license.yml:55`.
- OSV-Scanner: **FAIL before scan startup** because the inherited workflow resolves deprecated `actions/upload-artifact` v3 (run `50853364644`). This is not a clean dependency result.

No branch was deleted, no PR was closed, and no history was rewritten during this audit.


### PR #55 exact-head CI closure — 2026-12-22

Revalidated commit `44942793ec8e4bf955dc0037bbeb5dde5b09c5b8` after all queued workflows completed:

- CI: **PASS** (run `50908161641`).
- Microsoft Defender, Bearer, Hadolint, OSSAR, Codacy, MobSF, DevSkim, Bandit, Anchore Syft SBOM, and PSScriptAnalyzer: **PASS** (runs `50908161524`, `50908161540`, `50908161656`, `50908161721`, `50908161614`, `50908161517`, `50908161558`, `50908161710`, `50908161418`, `50908161519`).
- Security workflow: Gitleaks **PASS**, zizmor **FAIL** (run `50908161607`). The zizmor job reports 149 findings: 29 medium, 32 high, 88 suppressed, and 29 unsafe fixes. Confirmed examples include unpinned actions in `.github/workflows/securitycodescan.yml` and `.github/workflows/unity-license.yml`, plus checkout credential-persistence warnings. The correct remediation is to pin or retire every affected active workflow and apply least-privilege permissions; do not suppress or weaken the scanner.
- OSV-Scanner: **FAIL before scanner startup** (run `50908162190`). GitHub rejected the workflow because it resolves deprecated `actions/upload-artifact` v3. This is an infrastructure/workflow failure, not a clean vulnerability scan and not evidence of a vulnerable dependency.
- No Unity/mobile build result is implied by this documentation PR.

The phase log now records the exact-head results. Remaining blockers are repository-wide workflow supply-chain remediation and restoring OSV execution. Human review and CODEOWNERS approval remain required; no merge, branch deletion, secret change, ruleset change, or main-branch update was performed.


### Security workflow forensic findings — 2026-12-22 (PR #55 merge-ref evidence)

The failed zizmor job was inspected from raw job logs for merge ref `b44e615072dc2ab7be3177eb98ffcd1c8bd232dc` (PR #55 head `44942793ec8e4bf955dc0037bbeb5dde5b09c5b8` merged with main `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`). The log contains **61 emitted findings**: 28 `unpinned-uses`, 26 `artipacked`, 3 `cache-poisoning`, 3 `excessive-permissions`, and 1 `dangerous-triggers`. The earlier 149 total reported by the tool includes 88 suppressed findings; it is not the count of active emitted findings.

Confirmed high-priority locations:
- `appknox.yml:4`: active `workflow_run` trigger remains in the main-based merge ref and is flagged `dangerous-triggers`. The workflow receives Actions read and Security Events write permissions, uses an Appknox secret, checks out the completed workflow's `head_sha`, and downloads an artifact using the triggering run ID. This is a privileged cross-workflow trust boundary. Do not re-enable or preserve it without a documented threat model, strict source-branch/workflow identity checks, artifact provenance validation, and specialist review. Note: PR #54's proposed manual-trigger change is not present in this PR #55 merge ref; do not report that proposal as already applied to main.
- `arenastrike-unity-mobile.yml:34,93,143`: three `cache-poisoning` findings on Unity Library cache use in jobs reachable from pull requests. Treat caches as untrusted build inputs. Review event trust, cache key isolation, restore prefixes, and whether privileged release jobs can consume caches written by untrusted PR contexts before changing the cache design.
- `osv-scanner.yml:26`: `security-events: write` is granted at workflow scope although only the reusable scanning path needs it. Narrow permission scope where reusable workflow contracts allow.
- `securitycodescan.yml:15-35`: job-level permissions are not declared narrowly; checkout and setup actions are not SHA-pinned; CodeQL SARIF upload is tag-pinned. Workflow is manual-only, so it is not a required per-PR security gate.
- `unity-license.yml:27,32,40,48,55`: checkout, setup-dotnet, Buildalon setup/license activation/editor actions are tag-pinned. Unity license activation is credential-bearing and must be isolated from untrusted PR execution; pinning must be verified against upstream release commits before editing.
- Unpinned references also appear in `bandit.yml`, `codacy.yml`, `crda.yml`, `debricked.yml`, `defender-for-devops.yml`, `devskim.yml`, `frogbot-scan-and-fix.yml`, `ossar.yml`, and `scorecard.yml`. Do not replace tags with guessed hashes. Resolve every action/reusable-workflow reference against its official upstream release/tag and verify the commit identity before pinning.
- `artipacked` findings identify checkout steps that do not set `persist-credentials: false` across multiple workflows. These are low-confidence warnings, not proof of credential exfiltration; disable persistence wherever later git operations do not require it, and document justified exceptions.
- OSV failure is confirmed from setup logs: GitHub rejects the reusable workflow's dependency on deprecated artifact action commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32` (upload-artifact v3) before any scan starts. The repository's top-level `osv-scanner.yml` pins the reusable workflow at `1f1242919d8a60496dd1874b24b62b2370ed4c78`; inspect that exact upstream reusable workflow revision and upgrade to a supported revision only after verifying inputs, SARIF permissions, and PR/push behavior. Do not label this as a vulnerability finding or clean scan.

This is a forensic finding record, not a remediation. The required remediation spans more than ten workflow files and is therefore a **Large** change under repository policy. Split it into bounded, reviewable PRs: (1) pinning and checkout credential persistence, (2) Unity cache trust-boundary redesign, (3) Appknox trigger/artifact provenance decision, and (4) OSV reusable workflow migration plus least-privilege permissions. Each PR needs exact-head CI, zizmor, OSV, and independent workflow/security review. No workflow, application code, dependency, secret, ruleset, main ref, or PR state was changed in this audit.


### Follow-up workflow remediation branch comparison — 2026-12-22

Rechecked the current tips of the three existing workflow-remediation branches against `main`; this was a read-only comparison and did not merge or modify any of them.

- `security/workflow-supply-chain-hardening-20261215` (tip `be6e65c29167897f0cf2d3bf3d420a0e204112f7`, 14 commits ahead): its OSV workflow now references the upstream reusable workflows at `32d3cd482bdadfb38b186c0ad1b031902d55d932` (v2.7.1), separates scheduled and PR jobs, and scopes `security-events: write` to the jobs that need it. Exact-head OSV **PASS** (run 49659587954). Its Unity mobile job still **FAILS** at the secret-preflight step because the required Unity activation secrets are not all configured (run 49659587329); Android/iOS are skipped. Its Security workflow still **FAILS** in zizmor (run 49659587074); raw log summary: 130 findings, 90 suppressed, 20 medium, 20 high. Examples include unpinned references and checkout credential-persistence warnings in workflows outside the files changed by this branch.
- `ci/pin-actions-fix-recurring-20261212` (tip `6b3b8e34536bb030eb6c54631a6e7a20e9d1acc6`, 75 commits ahead): contains the same OSV v2.7.1 reusable-workflow pin and a manual Appknox design. Appknox validates a successful Unity build run on `main`, checks out the exact source SHA, and downloads the APK using the recorded run ID. This avoids the current privileged `workflow_run` trigger, but makes the scan manual and therefore does not preserve automatic post-build scanning. Exact-head OSV **PASS** (run 49351920201) and Security **PASS** (run 49351919368); Unity Mobile **FAIL** at the missing-secret preflight (run 49351919522), with mobile builds skipped.
- `security/unity-release-cache-hardening` (tip `b31b3c2103d4250979847db681050779d182befd`, 5 commits ahead): changes Unity cache usage to avoid cache restore on tag builds and uses cache restore rather than save in the inspected workflow. This reduces cache-write exposure, but is not by itself proof of complete PR/main cache isolation. Exact-head OSV **FAILS before scanner startup** due to inherited deprecated `actions/upload-artifact` v3 in the reusable workflow (run 49272660851); Security/zizmor **FAILS** (run 49272659817); Unity Mobile **FAILS** at the same missing-secret preflight (run 49272659659).

#### Integration conclusion
1. Prefer the v2.7.1 OSV reusable-workflow migration already present in the supply-chain and CI branches as the candidate fix for the old artifact-v3 startup failure; do not copy it into a new branch without first resolving overlap and verifying the exact upstream workflow contract.
2. The CI branch currently has the strongest observed combination for OSV and Security (both PASS), but it is a broad 75-commit branch with 28 workflow/document paths changed in the main comparison. It is not a safe direct merge candidate without ancestry/overlap review and independent security approval.
3. The focused supply-chain branch has OSV PASS but still fails zizmor due to remaining workflow findings outside its edited files. It is not a complete repository-wide supply-chain remediation.
4. The cache branch has not demonstrated passing OSV or zizmor on its tip. Cache hardening must be reviewed against untrusted PR events, restore prefixes, cache scope, and release-job consumers before acceptance.
5. Missing Unity activation secrets are a separate environment/configuration blocker, not a source-code failure. No secret value was read or changed.
6. No workflow, source code, dependency, secret, ruleset, PR state, branch ref, or `main` ref was changed during this comparison. No PR was merged or branch deleted. Independent human review remains required.


### Exact-head CI refresh — PR #54 and PR #55 — 2026-12-22

Requeried workflow runs using the current PR head SHAs and inspected failing job logs. This supersedes earlier status snapshots where a newer run is available.

**PR #54** — head `b8e5c6c91f7a6545fd1336a96b172a1738ac2097`, base `main`:
- CI: **PASS** (run 49814279873).
- Security: **PASS** (run 49814279837).
- OSV-Scanner: **PASS** (run 49814280651).
- Microsoft Defender, DevSkim, Anchore Syft SBOM, Bearer, Codacy, PSScriptAnalyzer, Hadolint, and OSSAR: **PASS** (runs 49814279952, 49814279911, 49814280056, 49814280038, 49814280001, 49814279958, 49814279860, 49814279823).
- Unity Mobile: **FAIL at secret preflight** (run 49814279871). The safe boolean-only log output shows `HAS_UNITY_LICENSE=false`, `HAS_UNITY_EMAIL=true`, and `HAS_UNITY_PASSWORD=true`. Thus the observed missing input is specifically the repository Actions secret named `UNITY_LICENSE`; the other two names were present at that run. No secret value was accessed or printed. EditMode/PlayMode did not run and Android/iOS were skipped. This is an account configuration blocker, not evidence of a Unity source compilation failure.

**PR #55** — head `656b06fc7bb3a249d1d9ac915215c3fbe6937bb1`, base `main`:
- CI: **PASS** (run 50927025371).
- OSSAR, Bandit, PSScriptAnalyzer, Bearer, Hadolint, MobSF, DevSkim, Codacy, Anchore Syft SBOM, and Microsoft Defender: **PASS** (runs 50927025436, 50927025375, 50927025614, 50927025390, 50927025334, 50927025507, 50927025539, 50927025591, 50927025409, 50927025416).
- OSV-Scanner: **FAIL before job execution** (run 50927026217). The job setup log explicitly rejects deprecated `actions/upload-artifact` v3 dependency commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`; no vulnerability scan ran. This remains an inherited main workflow issue, not a dependency-clear result.
- Security: Gitleaks **PASS**, zizmor **FAIL** (run 50927025461). The raw log confirms 149 total findings (88 suppressed, 29 medium, 32 high, 29 unsafe fixes). Concrete examples include unpinned `github/codeql-action/upload-sarif@v3` in OSSAR/Scorecard, workflow-level `security-events: write` in OSV, missing `persist-credentials: false` in PowerShell and Unity license checkout steps, and unpinned checkout/setup/buildalon actions in `securitycodescan.yml` and `unity-license.yml`. These findings remain in the PR #55 merge ref because PR #55 targets main, not PR #54.
- No Unity job was run for this docs-only PR.

#### Integration implications
- PR #54 is the strongest existing CI/security/OSV candidate among the inspected PRs, but remains blocked by the missing `UNITY_LICENSE` secret and human approval. Do not copy the ancestor CI branch into it; GitHub comparison shows the CI branch is 18 commits behind PR #54 with zero commits ahead.
- PR #55's failures are current on its latest documented head. A docs-only PR should not be used to fix the repository workflow estate; OSV migration and workflow pinning require separate bounded workflow PRs with exact upstream SHA verification.
- No secret was read or changed. No workflow, source, dependency, main ref, PR review state, merge, or branch deletion was changed by this recheck.


---

# Live repository revalidation — 2026-12-26

## Scope and baseline

- Repository: live-egypt/ArenaStrike.
- Default branch: main.
- Exact main SHA inspected: 44e4dad43b583edd414f93deef634ba1e07b9d07.
- Exact source commit: merge of PR #79, Unified Production Readiness & Hardening.
- GitHub reports main as protected; active ruleset Protect main (ID 29515733) was read directly.
- Repository inventory: 73 branches and 46 open pull requests (GitHub REST open-pulls endpoint, 100-item page).
- This phase is a read-only audit plus documentation update on this existing PR branch. No source, workflow, Unity project, secret, infrastructure, main ref, merge state, or branch deletion was changed.

## Branch and PR inventory

- 46 distinct branch heads are associated with the 46 open PRs.
- 26 non-main branches have no currently open PR using them as the head.
- Of those 26 branches, 23 match heads of closed PRs; three have no matching closed PR head in the retrieved closed-PR inventory:
  - docs/agent-capability-matrix-20261213
  - feature/production-readiness-final
  - fix/android-launcher-entry-20261214
- These are candidates for content/ancestry investigation only, not deletion approval. A branch not used as an open PR head can still contain unreconciled commits or be referenced as a base by another PR.
- Five base refs are used by open PRs besides main: vibe/ci-zizmor-consolidation-0b70ac, vibe/spawn-boundary-a5d174, vibe/gamehost-determinism-a5d174, fix/android-launcher-entry-pr29-20261214, and fix/unity-editor-compilation-20261213.
- Open PR base distribution: 41 target main; five target stacked branches. This is not a single-branch integration state.

## Protect-main ruleset and review governance

Ruleset Protect main (ID 29515733) is active and applies to refs/heads/main. Its configured rules include:

- One required approving review.
- Required CODEOWNER review.
- Approval of the most recent reviewable push.
- Dismissal of stale approvals on new pushes.
- Resolution of all review threads.
- Strict required status checks.
- Branch deletion and non-fast-forward updates are prohibited.

The required status-check contexts currently configured are:

- Codacy Security Scan
- DevSkim
- Policy Gate
- Run hadolint scanning
- bandit
- build-test-verify-smoke
- gitleaks
- scan-pr / osv-scan

.github/CODEOWNERS currently assigns the repository, workflows, Core, Security policy, and Android manifest to @live-egypt only. The reviewed PRs do not show an independent human approval that satisfies the active CODEOWNER/last-push requirements. PR #17 contains a maintainer-authored COMMENTED review, not an APPROVED review. PR #75 has automated security comments and CodeRabbit explicitly says the Draft PR was not reviewed. The governance gap is therefore unresolved: an eligible independent reviewer/owner must be arranged without bypassing the rule.

The direct branch-protection endpoint returned HTTP 403 for this connection; this does not invalidate the separately readable active ruleset. No ruleset was changed.

## Integration candidates and overlap

Comparisons below use the inspected main SHA above. Ahead/behind counts are GitHub compare results against that exact SHA, not merge approval:

| PR | Head | Ahead | Behind | Changed files | Assessment |
|---|---|---:|---:|---:|---|
| #75 | 3c275a48bc40109e700088a2e05034d487a78d14 | 160 | 3 | 54 | Aggregate candidate; broad and requires revalidation |
| #73 | a02099a9f6842623071e80a3a0ab33fc27378248 | 142 | 3 | 41 | Substantial overlap with #75; candidate for supersession after content comparison |
| #54 | 608235297eb04524fba45f94de20efb37a3f7282 | 118 | 3 | 35 | CI/security stack largely incorporated into #75 |
| #46 | 3dacdc7b35b28ed19acc1530f6be9db421920376 | 4 | 3 | 3 | Must be integrated with #52 |
| #52 | 0709995bcf806f7947e32694fb1ed8e127ab4e10 | 20 | 3 | 8 | Stacked on #46; do not integrate alone |
| #47 | 6988034fb4ad6240036d67ebd9584f34891bba13 | 2 | 3 | 5 | Must be integrated with #53 |
| #53 | ad2340dfd4ab9e2c417465a40f3d94fd9468757e | 16 | 3 | 5 | Stacked on #47; do not integrate alone |
| #17 | c6291841c18cad94ddf6a2a099eed687778b9897 | 44 | 3 | 22 | Ingress/security change; exact-head Security workflow failed |
| #13 | 3439122c2e47f338ff95227e4f5534cfefce3091 | 25 | 27 | 13 | Stale base; exact-head Security and OSV failed |

File-overlap comparison:
- #75 and #54 share 35 changed paths.
- #75 and #73 share 40 changed paths.
- #75 adds Unity client URL policy/WebSocket/test files and newer phase evidence beyond the shared CI/security estate.
- Do not merge #54 and #75 independently. First reconcile the single intended source for every overlapping workflow/document.
- PR #73 should not be closed as superseded until every unique change is compared with #75 and the owner confirms no required work is lost.

## Exact-head CI evidence

### main — 44e4dad43b583edd414f93deef634ba1e07b9d07

- PASS: Release build, 44/44 NUnit tests, repository verification and live Kestrel/WebSocket smoke (run 51868560966).
- PASS: Policy Gate and several static/security scanners, including OSV scheduled scan.
- FAIL: Security workflow (run 51868561085): Gitleaks and zizmor jobs failed. The Gitleaks log could not resolve the historical comparison commit/range; it is not a successful secret scan. Zizmor reported workflow findings and suppressed findings that still require triage.
- FAIL: Unity Mobile workflow (run 51868560997): Unity activation failed because UNITY_LICENSE was absent; EditMode/PlayMode and platform jobs did not execute.
- FAIL: Frogbot workflow (run 51868560967): required JF_URL configuration missing.
- PASS: a later Microsoft Defender run on the same main SHA, run 51883879494.
- Android APK, iOS export, physical-device, cross-runtime replay, and load/soak validation remain NOT RUN or NOT VERIFIED.

### PR #75 — 3c275a48bc40109e700088a2e05034d487a78d14

- PASS: CI, Security, OSV, and listed scanner workflows on exact head; run set created 2026-12-23.
- PASS: Unity EditMode and PlayMode job using runner-time Personal activation (run 51456722774).
- SKIPPED: Android ARM64 IL2CPP APK and iOS IL2CPP Xcode export jobs in that same workflow run.
- NOT APPROVED: 19 inline review threads are present; automated findings include workflow key/token-pattern warnings, workflow-dispatch input policy warnings, and localhost references in test/URL-policy code. These need contextual disposition, not blanket suppression.
- CodeRabbit's top-level comment explicitly states the Draft PR was not reviewed automatically. No independent human CODEOWNER approval is recorded.

### PR #54 — 608235297eb04524fba45f94de20efb37a3f7282

- PASS: CI, Security, OSV and several scanners.
- FAIL: Codacy and Unity EditMode; PlayMode was skipped after EditMode failure.
- SKIPPED: Android and iOS jobs.
- These results belong to this exact SHA only and are not evidence for later or aggregate heads.

### PR #17 and PR #13

- PR #17: CI/OSV and several scanners passed on its old head; Security failed. Its review record contains maintainer comments marked COMMENTED, not approval. Production proxy addresses and real deployment origins remain environment-specific.
- PR #13: CI passed on the inspected old head; Security and OSV failed. Its comments correctly identified that a paused-reader test does not prove outbound queue saturation. Earlier fixes to UTF-8 fragment reassembly and process timeout are recorded in the PR discussion, but the current exact head is stale and must be revalidated.

## Immediate integration decisions

1. Keep main unchanged and protected.
2. Keep #75 as the preferred aggregate candidate only for further investigation; do not mark it merge-ready.
3. Reconcile #75 with the current main tip and review its 19 findings. Rerun exact-head CI after any update.
4. Compare #73 unique content against #75 before any supersession/closure decision.
5. Do not merge #54 separately while its workflow changes are already represented in #75.
6. Preserve #46 + #52 as one server input-lifecycle unit; preserve #47 + #53 as one transactional spawn-safety unit.
7. Treat #17 as a separate ingress/security change; require exact-head CI and qualified network/security review.
8. Do not delete any branch until its commits, tree changes, open-PR base usage, and inclusion in main or another accepted PR are proven.
9. Arrange independent CODEOWNER review before attempting any protected merge.

## Validation and limitations

- Repository metadata, branches, open/closed PR inventories, ruleset, diffs, review threads, and Actions run/job records were read through GitHub.
- The current phase did not execute local builds or tests.
- No branch, PR state, review, ruleset, secret, infrastructure, or main reference was mutated.
- This documentation update is being applied to the existing PR #55 branch only. Its current base is stale by three commits and its previous exact-head Security and OSV runs failed; new exact-head CI is required.
- No specialist human review is claimed.

## Acceptance criteria for Phase A

- [x] Current main SHA recorded.
- [x] Open PR and branch counts recorded.
- [x] Active ruleset and CODEOWNERS state inspected.
- [x] Stacked dependencies and major integration overlap identified.
- [x] Exact-head evidence distinguished from historical evidence.
- [ ] All 46 open PRs classified with content/ancestry disposition.
- [ ] Every non-open-head branch classified for retained work and safe archival/deletion.
- [ ] Independent reviewer/CODEOWNER arrangement resolved.
- [ ] Integration branch rebased/reconciled and exact-head gates green.

Phase A remains OPEN. The checked items above are inventory progress, not authorization to merge or delete.


---

# Open PR file-scope classification — 2026-12-26

This is a first-pass classification from GitHub PR titles, base/head metadata, and changed-file lists for all 46 open PRs. It is not a substitute for reading every code diff, reviewing every finding, or validating every exact-head workflow.

| PR | Primary scope | Stack / overlap disposition |
|---|---|---|
| #78 | NuGet analyzer dependency | Shares Directory.Packages.props with #10 and #11; consolidate dependency edits carefully |
| #77 | API security scanner action update | Same workflow file is included in aggregate #75; reconcile before merge |
| #76 | CodeQL/scanner workflow action updates | Six workflow paths overlap the CI estate in #75/#54 |
| #75 | Aggregate CI/security + Unity client/tests/docs | Main aggregate candidate; overlaps #54, #73, #56, #59, #76, #77 |
| #73 | Aggregate CI/security + Unity asset-store plan | Older candidate; 40 of its 41 paths overlap #75 |
| #72 | Agent skills registry and workflow documentation | Documentation-only/agent enablement; verify skills are executable and versioned before adoption |
| #71 | Unity-generated asset ignore rules | Independent .gitignore change; verify no source assets or required metadata are ignored |
| #70 | Core input validation tests | Focused test-only change; inspect boundary coverage and exact-head CI |
| #69 | Bot evade steering | Core BotBrain + tests; overlaps AI movement area touched by #12 |
| #68 | Documentation accuracy consolidation | Competing roadmap/readme/security documentation; compare canonical docs before acceptance |
| #67 | Unity CI activation runbook | Documentation-only; reconcile with the chosen Buildalon/GameCI route |
| #64 | Multi-agent obstacle invariant test | Test-only; coordinate with spawn and obstacle invariants in #47/#53 |
| #63 | Unity client watchdog | Focused Unity runtime/test change |
| #62 | Termux import default | Tooling-only; verify behavior against current import branch workflow |
| #61 | Architecture/protocol/testing/security docs | Adds root SECURITY.md while canonical security policy is docs/SECURITY.md; resolve duplicate policy source |
| #60 | Unity procedural audio cleanup | Focused Unity resource-lifecycle change |
| #59 | Unity input latch + repository verifier | Overlaps #75 in UnityWebSocketClient.cs and tools/verify-repo.py |
| #58 | Arabic localization/bidi | Focused Unity localization and EditMode tests |
| #57 | Core wire codec, validation, prediction replay | Overlaps #17 on Wire.cs; protocol review required |
| #56 | Unity Personal activation and EditMode/PlayMode pipeline | Stacked on #54; substantially represented by Unity portions of #75 |
| #55 | Phase execution plan and repository governance docs | This documentation PR; currently being updated with the live inventory |
| #54 | CI/security workflow consolidation | 35 paths; 35-path overlap with #75; do not merge in parallel |
| #53 | Fail-closed spawn correction | Stacked on #47; preserve as one integration unit |
| #52 | Bounded PlayerId slot mapping | Stacked on #46; preserve as one server input-lifecycle unit |
| #49 | Dependency source/licensing policy | Overlaps #75 on Unity workflow/docs and #48/#27 on DECISIONS.md; needs licensing review |
| #48 | ADR-016 Unity built-in modules | DECISIONS.md overlap with #27/#49; verify policy-gate result at current head |
| #47 | Spawn fallback and arena boundary | Core Simulation/Vec2 + tests; pair with #53 and coordinate with #39/#64 |
| #46 | Deterministic server input assembly | GameHost + tests; pair with #52 |
| #45 | Unity mobile identity/app icon | Stacked on the Android launcher branch from #30; overlaps MobileBuild.cs and app build configuration |
| #44 | Server hello-window lifecycle | ConnectionManager + lifecycle tests; overlaps server lifecycle coverage in #13 |
| #43 | Core determinism soak/replay tests | Test-only; coordinate with replay/lifecycle suite in #13 |
| #41 | Integration/specialist workflow registry | Documentation-only; check against current .agents registry in #72 |
| #39 | Core match timer/event capacity/diagonal speed | GameConfig/Simulation changes; overlaps #17, #47 and #12 in Core |
| #36 | Trial-release execution plan | Documentation-only; reconcile with canonical roadmap and release gates |
| #35 | Docker Compose runbook | Documentation-only; verify values against current Compose and RUNBOOK sources |
| #33 | Brand design system and visual QA | Brand docs, workflow and validators; preserve as separate content-production gate |
| #30 | Android GameActivity launcher and explicit APK build | Stacked on closed PR #29's Unity compilation branch; #45 is based on this launcher branch |
| #28 | AssetCoroner and repository workflow tooling | CI/tooling addition; verify license, action pinning, output scope and workflow duplication |
| #27 | Proposed commercial licensing ADR-017 | DECISIONS.md overlap with #48/#49; proposed policy is not approved merely by being open |
| #24 | Dependency Review / CodeQL setup | CI workflow and docs; compare with #76 and existing default CodeQL configuration |
| #17 | Ingress Origin/trusted-proxy hardening + hot-path guards | Overlaps #46 GameHost.cs, #57 Wire.cs and #39 GameConfig.cs; security/network specialist review required |
| #15 | Agent work queue and phase/asset tooling plan | Broad docs plus optional workflow; check for duplicate execution-plan sources |
| #13 | WebSocket lifecycle, replay, adversarial tests | ConnectionManager/test harness; overlaps #44 lifecycle handling; old base and failed Security/OSV evidence |
| #12 | Integer-only Flanker obstacle detour | BotBrain/GameConfig + tests; overlaps #69 BotBrain and #39 GameConfig |
| #11 | NUnit3TestAdapter dependency | Shares Directory.Packages.props with #10/#78 |
| #10 | Microsoft.NET.Test.Sdk dependency | Shares Directory.Packages.props with #11/#78 |

## File-scope collision groups requiring explicit reconciliation

1. **CI/Unity aggregate:** #54 → #56 stack, #73 older aggregate, #75 current aggregate, plus #76/#77 Dependabot workflow updates and #49 licensing workflow changes. #75 is not authorized to absorb them blindly; compare exact final file content and action SHAs.
2. **Unity input/build:** #75 and #59 both modify UnityWebSocketClient.cs; #75 and #59 both modify tools/verify-repo.py. #30 and #45 both touch MobileBuild.cs, with #45 stacked on the launcher branch.
3. **Core movement/game rules:** #12 and #69 touch BotBrain; #17/#39/#47 touch overlapping Core configuration/simulation/wire files; #64 adds an invariant test that must agree with the final spawn model.
4. **Server lifecycle:** #13 and #44 both touch ConnectionManager/lifecycle tests; #17 changes Connection.cs and GameHost.cs; #46/#52 change input assembly and slots.
5. **ADR/licensing:** #48, #27 and #49 all touch DECISIONS.md and/or licensing policy. Resolve one canonical decision trail; proposed ADR-017 must remain proposed until approved.
6. **Package manifest:** #10, #11 and #78 all edit Directory.Packages.props. Combine only after confirming current versions, compatibility and one coherent dependency update.
7. **Canonical documentation:** #61 introduces root SECURITY.md while docs/SECURITY.md already exists. #68 adds alternate README/ROADMAP files while docs/IMPROVEMENT_ROADMAP.md is canonical. Avoid parallel policy/roadmap authorities.

## Exact-head CI checkpoint for PR #55

On documentation commit 9d3f2530d9849a54e413b70bbc1815d7efbac8a2:

- PASS: CI build, 0 warnings / 0 errors; NUnit 44/44; repository verifier and real Kestrel/WebSocket smoke. Run 51890413760.
- PASS: Gitleaks found no leaks in the PR diff range. Job 160430287302 within Security run 51890413712.
- FAIL: zizmor. Job 160430287592 reported 149 findings: 32 high, 29 medium, 88 suppressed, and 29 unsafe fixes. Confirmed unpinned action references remain in .github/workflows/unity-license.yml, including actions/setup-dotnet@v4 and Buildalon @v3/@v4 references.
- FAIL: OSV-Scanner before scan startup because the inherited reusable workflow tries to download deprecated actions/upload-artifact v3 (job 160430289152, run 51890414140).
- PASS: Codacy run 51890413705, PSScriptAnalyzer run 51890413713, Hadolint run 51890413730, DevSkim run 51890413751, and Bandit run 51890413714.
- OSSAR and Microsoft Defender were still in progress at the last poll; no result is claimed.
- CodeRabbit check was skipped. No independent human review is recorded.
- This exact-head evidence is invalidated by any subsequent commit; the next head must rerun all required checks.

## Phase A status after file-scope classification

- [x] All 46 open PRs classified by title and changed-file scope.
- [x] Major path collisions and stacked base dependencies identified.
- [ ] All 46 diffs and review comments adjudicated at code level.
- [ ] Exact-head CI verified for every candidate intended for integration.
- [ ] Independent CODEOWNER/reviewer arrangement resolved.
- [ ] Every non-open-head branch's unique work reconciled.
- [ ] Single integration path selected and validated.

This classification is a triage map, not an approval list. No PR is approved for merge and no branch is approved for deletion.


---

# Closed-PR and retained-branch disposition — 2026-12-26

## Closed pull-request inventory

GitHub returned 29 closed PRs: four merged and 25 closed without merge. The merged PRs in this result set are #79, #19, #18 and #4. The other 25 must not be assumed integrated merely because they are closed.

Of the 26 non-main branch refs with no currently open PR as head:
- 23 correspond to closed, unmerged PR heads.
- Three have no matching closed PR head in the retrieved inventory.
- One closed-PR branch, fix/unity-editor-compilation-20261213, remains the base of open PR #30 and must be retained until that stack is reconciled.

## Comparison of non-open-head branches against main

Ahead/behind counts below compare each branch head with main SHA 44e4dad43b583edd414f93deef634ba1e07b9d07. They indicate ancestry divergence, not whether the branch's content has been superseded.

| Branch | Closed PR | Ahead | Behind | Current disposition |
|---|---:|---:|---:|---|
| automation/dxf-acis-manifold-verifier | #3 | 2 | 29 | Compare its workflow with #75 before retirement |
| brand/production-system-2026-12 | #34 | 7 | 3 | Compare with open brand PR #33 |
| ci/asset-coroner-20261214 | #38 | 67 | 6 | Compare with #28 and #75; retain pending content reconciliation |
| ci/pin-actions-fix-recurring-20261212 | #25 | 75 | 3 | Large workflow history; compare with #54/#75 |
| ci/unity-license-pin-fix-20261212 | #23 | 1 | 21 | Old license workflow branch; compare with #75 |
| ci/unity-personal-license-activation | #21 | 63 | 6 | Personal activation history; compare exact files with #75 |
| dependabot/github_actions/codacy/codacy-analysis-cli-action-4.4.7 | #6 | 1 | 27 | Old dependency branch; verify replacement version |
| dependabot/github_actions/microsoft/setup-msbuild-3.0.0 | #5 | 1 | 27 | Old dependency branch; verify replacement version |
| dependabot/github_actions/nuget/setup-nuget-3.1.0 | #8 | 1 | 27 | Old dependency branch; verify replacement version |
| docs/agent-capability-matrix-20261213 | none | 0 | 4 | No unique commits ahead of main; cleanup candidate, not deleted |
| docs/phase-execution-control-20261214 | #32 | 15 | 3 | Compare with current #55 execution plan |
| docs/qarar-brand-handoff | #31 | 7 | 3 | Compare with open brand PR #33 |
| docs/unity-module-admission-adr | #42 | 3 | 3 | Compare with #48 ADR-016 |
| feature/production-readiness-final | none | 0 | 55 | No unique commits ahead of main; cleanup candidate, not deleted |
| fix/android-launcher-entry-20261214 | none | 0 | 3 | No unique commits ahead of main; cleanup candidate, not deleted |
| fix/round-spawn-invariants-20261211 | #16 | 24 | 27 | Core history diverged; compare with #47/#53/#39 |
| fix/unity-editor-compilation-20261213 | #29 | 27 | 3 | RETAIN: base branch of open PR #30 |
| fix/websocket-frame-validation-20261211 | #20 | 18 | 3 | Compare with #13 and #17 before retirement |
| integration/unity-launcher-supply-chain-20261216 | #51 | 77 | 3 | Large Unity/CI history; compare with #75 |
| maintenance/remove-unused-workflows-20261212 | #22 | 16 | 6 | Compare workflow deletions with #54/#75; do not transplant blindly |
| security/unity-release-cache-hardening | #40 | 5 | 3 | Separate cache hardening; prior review found no safe broad transplant |
| security/workflow-supply-chain-hardening-20261215 | #50 | 14 | 3 | Compare with #54/#75 and current action pins |
| vibe/bot-aim-round-timer-46354e | #14 | 53 | 3 | Large Core/server history; compare with #39/#12/#69 and current main |
| vibe/docs-ci-accuracy-56548c | #65 | 1 | 3 | Compare with #68 documentation corrections |
| vibe/docs-workflow-names-56548c | #66 | 1 | 3 | Compare with canonical workflow names in #68 |
| vibe/phase0-evidence-log-43e2dc | #26 | 1 | 4 | Compare evidence against current #55 and main |

## Safe cleanup candidates — evidence only

The three branches below have zero commits ahead of current main, are not used as the head or base of an open PR, and have no matching closed PR head in the retrieved inventory:

- docs/agent-capability-matrix-20261213 — 0 ahead / 4 behind.
- feature/production-readiness-final — 0 ahead / 55 behind.
- fix/android-launcher-entry-20261214 — 0 ahead / 3 behind.

Their tips are ancestors of current main, so deleting the refs would not remove unique commits from main's reachable history. They remain undeleted pending maintainer confirmation and a final live reference check.

## Retention and supersession rules

- Keep any branch used as the base of an open PR, regardless of its closed originating PR.
- A closed, unmerged PR branch can be retired only after its unique file changes are proven present in main or a retained open PR.
- For large branches, compare both the full changed-file list and the actual blob contents. Similar PR titles or matching filenames are not proof of equivalent implementation.
- A branch with zero commits ahead of main is a cleanup candidate only after confirming it is not an open PR base, release ref, deployment ref, or externally consumed integration ref.
- Do not force-push, delete, or rewrite a branch during this audit.

## Phase A branch gate

- [x] All 73 branch refs enumerated.
- [x] All 46 open PR heads mapped.
- [x] All 26 non-open-head branches compared with main.
- [x] Closed PR merge state counted: 4 merged / 25 unmerged.
- [x] Three zero-ahead, unreferenced branch cleanup candidates identified.
- [ ] Unique changes from 23 closed-unmerged PR branches reconciled.
- [ ] Retained branch dependencies reduced to an approved integration graph.
- [ ] Cleanup of the three candidates explicitly approved and rechecked.

No branch deletion or PR closure was performed.


---

# Retained-branch tree comparison — 2026-12-26

## Method

For each of the 26 non-main branches without an open PR head:
1. Compare the branch tip to main at 44e4dad43b583edd414f93deef634ba1e07b9d07.
2. Enumerate changed paths from GitHub's compare API.
3. Compare each branch-tip blob SHA for those paths with the corresponding main tree blob SHA.
4. Record path equality separately from commit ancestry. Equal blobs are evidence that the file content is already present in main; they do not prove that every semantic intent, generated artifact, or external reference is resolved.

## Results

| Branch | Ahead/behind | Changed paths | Paths differing from main | Disposition |
|---|---:|---:|---:|---|
| automation/dxf-acis-manifold-verifier | 2/29 | 1 | 1 | Workflow content differs; compare with #75 |
| brand/production-system-2026-12 | 7/3 | 6 | 0 | All changed file blobs match main; content-superseded candidate |
| ci/asset-coroner-20261214 | 67/6 | 29 | 26 | Substantial workflow/tooling delta; compare with #28 |
| ci/pin-actions-fix-recurring-20261212 | 75/3 | 28 | 27 | Substantial workflow delta; compare with #54/#75 |
| ci/unity-license-pin-fix-20261212 | 1/21 | 1 | 1 | Unity license workflow differs; compare with #75 |
| ci/unity-personal-license-activation | 63/6 | 12 | 10 | Unity activation/test delta; compare with #56/#75 |
| dependabot Codacy action branch | 1/27 | 1 | 1 | Workflow blob differs; compare with current #76 |
| dependabot setup-msbuild branch | 1/27 | 1 | 1 | Workflow blob differs; compare with current #76 |
| dependabot setup-nuget branch | 1/27 | 1 | 1 | Workflow blob differs; compare with current #76 |
| docs/agent-capability-matrix-20261213 | 0/4 | 0 | 0 | No changed paths and no commits ahead; cleanup candidate |
| docs/phase-execution-control-20261214 | 15/3 | 4 | 2 | README and roadmap blobs differ; compare with #55/#68 |
| docs/qarar-brand-handoff | 7/3 | 7 | 0 | All changed file blobs match main; content-superseded candidate |
| docs/unity-module-admission-adr | 3/3 | 3 | 2 | DECISIONS and AI usage log differ; compare with #48 |
| feature/production-readiness-final | 0/55 | 0 | 0 | No changed paths and no commits ahead; cleanup candidate |
| fix/android-launcher-entry-20261214 | 0/3 | 0 | 0 | No changed paths and no commits ahead; cleanup candidate |
| fix/round-spawn-invariants-20261211 | 24/27 | 13 | 11 | Significant Core/world-rules delta; compare with #47/#53/#39 |
| fix/unity-editor-compilation-20261213 | 27/3 | 14 | 12 | Significant Unity test/asmdef/workflow delta; retain as base for #30 |
| fix/websocket-frame-validation-20261211 | 18/3 | 4 | 3 | ConnectionManager/smoke delta; compare with #13/#17/#44 |
| integration/unity-launcher-supply-chain-20261216 | 77/3 | 40 | 35 | Large Unity/CI delta; compare with #75 |
| maintenance/remove-unused-workflows-20261212 | 16/6 | 7 | 6 | Workflow removal delta; compare with #54/#75 |
| security/unity-release-cache-hardening | 5/3 | 3 | 2 | Cache policy delta; preserve until explicit decision |
| security/workflow-supply-chain-hardening-20261215 | 14/3 | 8 | 7 | Action/workflow hardening delta; compare with #54/#75 |
| vibe/bot-aim-round-timer-46354e | 53/3 | 41 | 38 | Large Core/server + workflow delta; compare with #39/#12/#69/#17 |
| vibe/docs-ci-accuracy-56548c | 1/3 | 3 | 3 | Documentation delta; compare with #68 |
| vibe/docs-workflow-names-56548c | 1/3 | 2 | 2 | ROADMAP/SECURITY documentation delta; compare with #68 |
| vibe/phase0-evidence-log-43e2dc | 1/4 | 2 | 1 | AI usage log delta; compare with #55 |

## Branch cleanup findings

- The three no-PR branches with zero commits ahead of main also have zero changed paths. They are technically safe from unique Git-content loss if their refs are removed, but remain undeleted pending maintainer confirmation and a final reference check.
- brand/production-system-2026-12 and docs/qarar-brand-handoff have changed paths whose blob content exactly matches main. Their closed PR branches are content-superseded candidates, but retain until PR #33's full scope and asset provenance are accepted.
- fix/unity-editor-compilation-20261213 must remain because it is the base of open PR #30.
- Large branches with many differing blobs must not be deleted or closed based on title similarity. They require file-level comparison with their proposed successor PRs.

## Remaining Phase A work

- [x] Compare all 26 non-open-head branch tips with main.
- [x] Record branch-tip blob equality for every changed path returned by compare.
- [ ] Compare all differing blobs against candidate successor PRs (#75/#54/#28/#33/#68/#48/#47/#53/#39/#13/#17/#12/#69).
- [ ] Confirm whether each unmerged closed PR's unique behavior is preserved by main or a retained open PR.
- [ ] Obtain maintainer approval before deleting any branch ref.
- [ ] Finish exact-head CI for the main-synced PR #55 branch.


---

# PR #55 post-sync exact-head checkpoint — 2026-12-26

- Current PR head at checkpoint: 2284ba974d3b4f7fd76dcdf2d58772fb973b7693.
- PR base is current main 44e4dad43b583edd414f93deef634ba1e07b9d07; GitHub compare reports 31 commits ahead / 0 behind. The PR diff remains documentation-only: AI_USAGE_LOG.md, IMPROVEMENT_ROADMAP.md, and PHASE_LOG_2026-12-16_EXECUTION_PLAN.md (3 files).
- PASS: Gitleaks job in Security run 51891154609.
- FAIL: zizmor job in the same Security run; 149 findings remain (32 high, 29 medium, 88 suppressed, 29 unsafe fixes). The current branch still inherits the main workflow set, including unpinned action references in unity-license.yml.
- FAIL: OSV PR scan run 51891154936 before scanner startup because the inherited reusable workflow requests deprecated actions/upload-artifact v3.
- CI run 51891154649 was still in progress at the last poll. No current-head build/test result is claimed from that run.
- Codacy, Bandit, Bearer, Hadolint, MobSF, and Syft had passed; DevSkim, Defender and OSSAR were still running at the last poll.
- This confirms the documentation PR is synchronized with main but remains blocked by repository-wide Security/OSV workflow failures. Do not merge until required checks pass and independent review requirements are satisfied.
- No source/workflow change was made to fix these failures in this documentation PR; workflow remediation belongs in the dedicated CI integration path and must be validated there.
---

## Exact-head validation update — 2026-12-26 (post-sync current head)

This checkpoint supersedes the earlier pending status for the documentation-only PR #55 head recorded immediately above. It does not alter runtime or workflow code.

### PR #55 — exact current head before this documentation append

- Head: `d0b562aade0c4c5b2e1cec8cfe57b9c47a2e48cf`; base/main: `44e4dad43b583edd414f93deef634ba1e07b9d07`.
- **PASS — .NET CI / Policy Gate:** run [51891254277](https://github.com/live-egypt/ArenaStrike/actions/runs/51891254277). Release build: 0 warnings / 0 errors; NUnit: 44/44; repository verifier, asset catalog validation, real Kestrel/WebSocket smoke and Policy Gate all passed.
- **FAIL — Security:** run [51891254234](https://github.com/live-egypt/ArenaStrike/actions/runs/51891254234). Gitleaks passed; zizmor failed with exit code 14 and 149 findings (32 high, 29 medium, 88 suppressed, 29 unsafe fixes). Findings include unpinned action references (including `.github/workflows/unity-license.yml`), `artipacked` credential-persistence warnings and broad workflow permissions. Do not apply the unsafe auto-fixes or suppress the audit wholesale.
- **FAIL — OSV-Scanner:** run [51891254614](https://github.com/live-egypt/ArenaStrike/actions/runs/51891254614) failed during runner setup, before the scan, because the reusable workflow references deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. This is a workflow bootstrap failure, not a reported package vulnerability.
- **PASS at workflow/job level, NOT CLEAN as an analysis:** Codacy run [51891254264](https://github.com/live-egypt/ArenaStrike/actions/runs/51891254264) completed green, but its log shows analyzer failures because Docker API client 1.39 is below the runner's minimum 1.40; multiple analyzer containers failed, and two documentation paths referenced by the scanner were absent. Do not call this a clean Codacy scan.
- **PASS — other completed scanner workflows:** Bandit 51891254251; Syft 51891254319; Hadolint 51891254199; PSScriptAnalyzer 51891254253; Bearer 51891254207; MobSF 51891254304; OSSAR 51891254344; DevSkim 51891254225; Microsoft Defender 51891254282.
- Unity EditMode/PlayMode, Android APK and iOS export were **NOT RUN on this documentation-only PR head**; no Unity workflow run was returned for this SHA. Do not transfer Unity evidence from another PR.

### PR #75 — refreshed exact-head evidence and review state

- Live PR metadata still identifies head `3c275a48bc40109e700088a2e05034d487a78d14`, Draft, base `main`.
- **PASS — CI / Policy Gate:** run [51456722957](https://github.com/live-egypt/ArenaStrike/actions/runs/51456722957); Release build and NUnit 44/44, repository verifier, real server/WebSocket smoke and Policy Gate passed.
- **PASS — Unity Editor:** run [51456722774](https://github.com/live-egypt/ArenaStrike/actions/runs/51456722774); EditMode 26/26 and PlayMode 1/1, failed=0/skipped=0. Android ARM64 IL2CPP APK and iOS Xcode export jobs were skipped; no device validation is established.
- **PASS — Security and OSV workflow runs:** Security 51456722782 (Gitleaks and zizmor jobs passed); OSV 51456723384 passed.
- **Review remains BLOCKED:** the PR has 19 inline review threads, 16 unresolved and 3 resolved/outdated. The unresolved findings include three DevSkim token/key detections on Unity workflow secret expressions, two Checkov findings on `workflow_dispatch` inputs, and eleven DevSkim localhost detections in URL-policy test cases. Each requires contextual disposition; do not delete test coverage or silence scanners to reduce the count.
- **Documentation inconsistency found:** `docs/PR_BACKLOG_TRIAGE_2026-12-24.md` on the PR #75 branch reports current main `4625e41...` and PR #75 head `4d2575d...`, while current live PR metadata reports main base SHA `44e4dad...` and PR head `3c275a...`. Treat the embedded snapshot as stale and correct it before relying on that file as the current inventory.
- PR #75 remains Draft and is not merge-ready. The active CODEOWNERS file names only `@live-egypt`; no independent human CODEOWNER/security/Unity approval is evidenced.

### Actions and limits

- This is an exact-head revalidation and documentation follow-up only. No source/runtime code, workflows, dependencies, secrets, infrastructure or `main` were changed by this checkpoint.
- No PR was merged or closed, no branch was deleted, and no release/deployment was performed.
- Remaining work: remediate zizmor and OSV at the approved CI integration source; repair Codacy tool compatibility and missing paths; resolve the 16 current review threads with evidence; correct the stale PR #75 audit snapshot; obtain independent qualified reviews; run mobile platform exports and device/network/performance validation.
---

## Source-level integration dependencies and exact-head revalidation — 2026-12-26

### Current PR #55 exact-head gate

- Head: `055425cad2a7c3ef0b1e2f30b6d3bbc80fb2aac6`; base/main: `44e4dad43b583edd414f93deef634ba1e07b9d07`; 3 changed files, documentation only.
- **PASS — CI / Policy Gate:** run [51892034763](https://github.com/live-egypt/ArenaStrike/actions/runs/51892034763); build/test/verify/real WebSocket smoke and Policy Gate completed successfully.
- **FAIL — Security:** run [51892034741](https://github.com/live-egypt/ArenaStrike/actions/runs/51892034741); Gitleaks PASS, zizmor FAIL with 149 findings (32 high, 29 medium, 88 suppressed, 29 unsafe fixes).
- **FAIL — OSV bootstrap:** run [51892035010](https://github.com/live-egypt/ArenaStrike/actions/runs/51892035010); job did not start because inherited reusable workflow uses deprecated `actions/upload-artifact` v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. This is not a package-vulnerability result.
- **Codacy: NOT CLEAN despite green job:** run 51892034706 completed success, but its log shows many analyzer containers failing because Docker client API 1.39 is below runner minimum 1.40; the log also includes `MalformedInputException` during SARIF processing. Do not treat the green job as a valid clean analysis.
- Other completed PR #55 scanners in this run set: OSSAR, Bearer, MobSF, Bandit, Hadolint, PSScriptAnalyzer, Syft, DevSkim and Microsoft Defender all completed success.
- No Unity/Android/iOS run is associated with this documentation-only head.

### PR #52 — exact-source evidence and current rerun

- Latest head after evidence documentation: `e9ea71d4435e1bc623c64c98dfa1e38e2846d521`; Draft, stacked on PR #46 head `3dacdc7b35b28ed19acc1530f6be9db421920376`.
- The code/test head immediately before the documentation-only follow-up, `bb7ec8aeda929c0e807cf6e35ba0a9a6120565fa`, passed CI run [51894587744](https://github.com/live-egypt/ArenaStrike/actions/runs/51894587744): Release build 0 warnings/errors; NUnit 51/51; repository verifier, asset catalog, Policy Gate and real Kestrel/WebSocket smoke PASS. The smoke explicitly proved PlayerId 62 (>16) moved authoritatively from (935,2392) to (955,2392) after real WebSocket inputs.
- On the current docs-only head `e9ea71d...`, CI run 51894889448 is still **IN PROGRESS** at this checkpoint; Policy Gate PASS. Security run 51894889381: Gitleaks PASS, zizmor FAIL. Do not label the current head CI-complete until the active job finishes.
- OSV is still **NOT RUN** for this stacked branch because the scan trigger does not include the PR #46 base branch. Unity/IL2CPP replay and device checks remain NOT RUN.
- The completed smoke on `bb7ec8a...` also records a non-failing server warning: the flood-test client closes without replying to the server close frame, causing an incomplete WebSocket close-handshake exception. Add a close acknowledgement in the test harness before considering that log clean.

### Source-level integration map — do not merge the candidates independently

| Work item | Source overlap / ordering constraint | Current evidence / blocker |
| --- | --- | --- |
| PR #17 ingress + drain-close | Touches `GameHost.cs`, `Connection.cs`, `Wire.cs`, `GameConfig.cs`, `Program.cs` and ingress policy. It overlaps PR #52's GameHost slots and PR #57's Wire codec. Preserve all three feature sets in one reconciled patch; do not merge stale versions over one another. | Head `c6291841...`, 44 ahead / 3 behind current main. CI/Policy Gate PASS (49419315875); Gitleaks PASS / zizmor FAIL (49419315886); OSV PASS (49419316122); Unity preflight FAIL due missing `UNITY_LICENSE` (49419315781), Android/iOS skipped. Production origins and proxy addresses must be configured from real topology; no values are invented. |
| PR #13 WebSocket lifecycle/replay + PR #44 hello window | Both modify `ConnectionManager.cs`. #13 adds strict UTF-8 decoding and live lifecycle/load/replay tests; #44 disarms the hello timeout immediately after a valid hello has been accepted and queued. Combine these changes and tests in one ConnectionManager integration review; neither branch may overwrite the other's behavior. | #13 head `3439122c...` is 25 ahead / 27 behind current main; CI PASS (49234280507), Gitleaks PASS / zizmor FAIL (49234280519), OSV failed at job setup (49234280781). #44 head `7b268278...` is 12 ahead / 3 behind; CI PASS (51066677168), Security FAIL (51066676554), OSV failed at setup (51066677483). |
| PR #46 + PR #52 input assembly | #46 replaces dictionary enumeration with PlayerId-indexed arrays, but that representation fails for monotonic IDs greater than MaxPlayers. #52 replaces it with bounded active-player slots; retain #52's mapping and its actual movement regression. Keep the pair as one main-targeting integration unit. | #52 previous code head `bb7ec8a...`: 51/51 + real smoke PASS, including PlayerId 62 movement. Current docs head rerun is still in progress; Security zizmor remains failed. |
| PR #47 + PR #53 spawn | #47 contains the unsafe fixed fallback. #53 supersedes it with fail-closed spawn/respawn and transactional round-placement preflight; do not merge #47 alone. #53 also overlaps PR #39's time-reset/event-cap changes in `Simulation.cs` and `GameConfig.cs`. | #53 uses a 10 cm full-arena scan: up to 390 x 290 = 113,100 candidate points per search. A blocked round reset allocates a new `Vec2[MaxPlayers]` and can repeat the full search on later ticks after returning early. No bounded worst-case tick/performance test currently proves this path is safe. |
| PR #39 match timing/diagonal fairness | Adds match-duration reset, MatchReset event capacity and configured diagonal speeds. Combine these semantics with #53's fail-closed spawn preflight; preserve timer boundary behavior and emit the reset event only after all placements are valid. | Same Core files as #53; an isolated merge can lose either the time-reset or fail-closed behavior. |
| PR #17 + PR #57 wire | #17 adds JSON string escaping to `Wire.cs`; #57 adds whole-envelope/root-property validation, duplicate-key rejection, snapshot field bounds and duplicate/out-of-order prediction replay handling. Keep one encoder/parser implementation and retain both behavior sets with combined robustness tests. | #57 head `8291efc...`; CI PASS (51066564225), Security FAIL (51066563749), OSV failed at setup (51066564739), Unity preflight failed (51066563779). |
| PR #12 + PR #69 bot steering | Both touch `BotBrain.cs`; #12 adds the Flanker corner detour and `FindBlockingObstacle` in `GameConfig`, while #69 makes projectile evasion reject blocked perpendicular steps and hold if neither is clear. Integrate both policies and regression matrices; do not accept one by overwriting the other. | #69 head `d3a4b7f...`: CI PASS (50676378558); Security FAIL (50676378566); OSV/Unity failed (50676379034 / 50676378583). |
| PR #75 CI/Unity convergence | This branch changes CI/security workflow and Unity assets/client files; it does not contain the server/Core changes above. Treat it as the separate build-pipeline workstream, not as a full project convergence PR. | Head `3c275a48...` remains Draft, based on stale main `4625e41...` (3 commits behind current main). CI, Security, OSV and Unity Editor tests PASS on that exact head; EditMode 26/26 and PlayMode 1/1; Android APK and iOS export jobs SKIPPED. Review threads: 19 total, 16 unresolved, 3 resolved/outdated. |

### Architecture and release observations

- PR #17's missing-Origin path intentionally permits native WebSocket clients, but this is a transport distinction, not authentication. With no identity/session layer, an arbitrary non-browser client can also omit Origin. This is a release blocker for public competitive play, not a reason to treat Origin as authentication.
- PR #17 production config has an empty `WebSocket:AllowedOrigins`; browser-origin handshakes therefore fail closed until exact deployment origins are configured. Runbook documents this, but its deployment example saying no env vars are required should be reconciled with the deployment-specific proxy/origin values.
- PR #17 currently caps concurrent sockets globally and input rate per joined player; per-IP limits and connection-rate/bandwidth protection depend on the edge proxy, and ping messages have no separate application rate limit. Keep proxy controls and a bounded application-level budget in the release checklist.
- PR #75's mobile fallback visibly selects `Offline AI Trial (3 Agents)` and opens the connection panel when the mobile URL is blank/loopback. It is not an invisible fallback, but ADR-012 should explicitly state that local trial simulation is noncompetitive/local-only and cannot represent an online authoritative match.
- PR #17 puts `DrainCloseAbortAfterMs` in Core's `GameConfig`; consider moving this server transport-lifecycle timeout to Server-owned configuration during integration. It does not add a forbidden API to Core, but its ownership is misplaced.
- No specialist review record was found for the ingress/networking, spawn/performance, deterministic Core or Unity/mobile changes. CODEOWNERS still names only `@live-egypt`; independent CODEOWNER review is a separate human governance blocker.

### Actions and limits

- Re-read exact PR metadata, file patches, CI job summaries and selected job logs for the branches above; performed no runtime-source changes in this documentation checkpoint.
- No PR was merged or closed; no branch was deleted; no main, secrets, infrastructure, release or deployment changes were made.

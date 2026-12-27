# Phase Log — 2026-12-26 Repository Inventory and Merge Reconciliation

## Objective

Reconcile the user-provided source archive and Git bundle with live GitHub state; inventory open PRs and overlapping branches; prepare a safe integration path without merging unreviewed network/security changes.

## Evidence and source identity

- Repository: live-egypt/ArenaStrike.
- Uploaded ZIP: ArenaStrike-main-4625e41.zip.
- Uploaded Git bundle: ArenaStrike-main-only.
- Bundle verification: PASS.
- Bundle ref: refs/heads/main at 4625e41ffaae3d8071335fe8cc454e3e9f2ff800.
- ZIP inventory: 163 files.
- Git tree inventory: 163 tracked files.
- Missing/extra/content-different paths: 0 / 0 / 0.
- Live main: 44e4dad43b583edd414f93deef634ba1e07b9d07.
- GitHub compare: live main tree adds only docs/PRODUCTION_READINESS_MANIFEST.md to the uploaded snapshot.

## Live PR inventory

- 47 open PRs: 11 Draft, 36 non-Draft.
- 41 PRs target main; 40 use stale base SHA 4625e41.
- Stacked chains: #80→#75, #56→#54, #53→#47, #52→#46, #45→#30→closed/unmerged #29.
- Main-targeted independent PRs include dependency bumps (#76–#78, #10–#11), core/server/gameplay (#12, #13, #17, #39, #43, #44, #57, #69, #70), Unity/client/mobile (#58–#64, #71), CI/security (#24, #28, #54), docs/operations/brand/agent registry (#15, #27, #33, #35, #36, #41, #48, #49, #55, #61, #62, #67, #68, #72).

## Overlap findings

- CI/Unity/security: #73/#75/#80 overlap on 40+ workflow, Unity and documentation paths; #80 is the latest integration candidate.
- Ingress: #17 is represented in the #80 file set, but PR #80's branch history and combined diff remain large.
- Wire/prediction: #57 overlaps #80 on Wire.cs, Prediction.cs, wire tests; #80 does not include every #57 path.
- Player input: #46/#52 overlap #80 on GameHost.cs, PlayerInputSlots.cs, input tests and smoke tests; #52 is stacked on #46.
- Spawn: #47/#53 are parent-child and not part of the #80 changed-file set.
- Simulation: #39 overlaps #47/#53 on Simulation.cs; no integration without invariant and deterministic replay validation.
- Docs: #41/#55/#61/#68/#72 and other PRs overlap roadmap, security, runbook and AI usage logs.

## Exact-head verification

At PR #80 head fdd6477f1c127e54687cd426380ac6ce93c9b4be before MobSF restoration:
- CI run 51944870488 PASS: Release build 0 warnings/errors; NUnit 161/161; repository verifier, asset catalog and real WebSocket smoke PASS; Policy Gate PASS.
- Unity run 51944870458 PASS: Unity Personal activation; EditMode 26/26; PlayMode 1/1; result artifact 17911365190.
- Security run 51944870470 PASS: Gitleaks and strict zizmor auditor no findings.
- OSV run 51944870895 PASS.
- Android and iOS jobs SKIPPED by manual main-only conditions.
- PR #80 had no inline review threads or submitted reviews. Base PR #75 retained five unresolved threads.

## Change made

- Restored .github/workflows/mobsf.yml on PR #80 branch because it was the only unique mobile source scan among six deleted workflows.
- Immutable action pins retained; checkout uses persist-credentials: false; removed --no-fail so scanner findings fail the job; SARIF upload runs when a report exists.
- Commits: 0c0da57334bd76bb0df5fdf8e26e88253d2b9692 and b9815e0a3c08f4549c40ed25b87f3a8346ac7e8c.
- Updated INTEGRATIONS, SECURITY, ROADMAP, PR backlog triage and AI usage log with exact evidence and scanner disposition.

## Risks and blockers

- PR #80 branch has a broad combined diff; GitHub compare at pre-restoration head reported 331 commits ahead / 3 behind main. A clean main-based integration branch is preferable to merging this branch history directly.
- Static zizmor/Gitleaks pass does not verify actual GitHub Environment resources, protection reviewers, deployment branch rules or migration of secrets from repository-level to environment-level scope.
- The current PR #80 base is PR #75, so scanners with main-only PR triggers are not guaranteed to run. Full exact-head scan requires a clean main-targeted integration PR.
- PR #75 has five unresolved review threads; no independent human network/security/Unity review is recorded.
- Android/iOS artifacts, physical devices, deterministic cross-runtime replay, load/soak/network impairment and slow-reader saturation remain NOT RUN.

## Acceptance criteria before merge

1. Clean main-based integration PR with only reviewed intended changes.
2. Full required CI and security workflows on its exact head, including MobSF, Checkov, DevSkim, CodeQL, OSV, Gitleaks, strict zizmor and real WebSocket smoke.
3. Resolve all review threads and obtain approving CODEOWNER plus independent security/network and Unity/mobile review.
4. Verify protected GitHub Environments and environment-scoped secrets in repository settings.
5. Android APK and iOS export artifacts inspected; device tests scheduled/completed before release.
6. No PR merge until human approval and branch protection gates pass.

## Current disposition

- PR merges: NOT PERFORMED.
- Main SHA: unchanged at 44e4dad43b583edd414f93deef634ba1e07b9d07.
- New MobSF exact-head CI: NOT RUN / PENDING.
- Production, infrastructure and secrets: unchanged.
- Next: build a clean main-based integration branch from the reviewed tree diff, run the full main-targeted CI matrix, then request qualified independent review.


### Exact-head CI correction — 2026-12-26

On initial clean PR #81 head fbfb531dc879fc64e07ad623a260cd3d919b45dd:
- Policy Gate PASS.
- Release build and NUnit ran: 161/161 tests passed.
- Repository verifier FAIL only because the restored MobSF action SHA lacked a trailing auditable version/provenance comment.
- MobSF workflow PASS; SARIF validation and upload succeeded. The action defaulted to --exit-warning, so no --no-fail behavior was present.
- DevSkim action workflow PASS, but a separate code-scanning status check named devskim reported FAIL and requires alert-level triage.
- Gitleaks, zizmor, OSV, SBOM, Bearer, Hadolint and PSScriptAnalyzer PASS at the initial clean PR head.
- Added a commit-only provenance comment after checking upstream refs: tag v1.2.0 points to parent e48f780d04c4fdd38ec07c1de3d2210513f48ecd; selected pin 27ff864318c5e3bf122295ad2553b441a948a3e3 is a later merge commit. New exact-head CI after this comment is required.

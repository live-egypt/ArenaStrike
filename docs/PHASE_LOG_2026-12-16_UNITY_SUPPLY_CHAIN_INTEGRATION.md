# Phase log — Unity launcher and scanner workflow integration — 2026-12-16

## Objective

Stack a narrowly scoped supply-chain workflow update on the existing Unity launcher follow-up without replacing its verified Buildalon Personal activation, Unity EditMode/PlayMode pipeline, Android GameActivity configuration, or manual-only binary build policy.

## Baseline

- `main`: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- Parent PR #29 head: `ee73957ee4a959f1dc448df98991b1c2e6bf3f38`.
- Parent PR #30 head: `bb8918103efa135cbb90e3c1dfa97d513c532531`.
- This branch is based directly on PR #30, not on `main`.
- PR #30 exact-head evidence before this integration: .NET CI PASS and Unity workflow PASS on run `49175155294` and `49175155271`; Security/zizmor FAIL on run `49175155336`.
- The parent PR #30 Buildalon workflow now uses `UNITY_EMAIL` and `UNITY_PASSWORD` for runner-time Personal activation; Buildalon's `username` input receives the account email. It does not require a manually supplied `UNITY_LICENSE`. Parent workflow update: commit `7492a8a42cfbf2bb0e9a3dd8b3e5598755b95393`.
- Android APK and iOS export jobs are gated behind explicit `workflow_dispatch` inputs. The PR path runs Unity tests only.

## Scope and changes

Copied only two independently scoped scanner workflow hardenings from PR #50 into this stacked branch:

1. `.github/workflows/osv-scanner.yml`
   - Reusable OSV workflows pinned to verified upstream v2.7.1 commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`.
   - Explicit job-level `actions: read`, `contents: read`, and `security-events: write` permissions.
   - Explicit `ubuntu-24.04` runner.
   - Removed obsolete `--skip-git` argument.

2. `.github/workflows/securitycodescan.yml`
   - Explicit `windows-2025` runner and job-level least-privilege permissions.
   - Checkout pinned to `11bd71901bbe5b1630ceea73d27597364c9af683` with `persist-credentials: false`.
   - Setup MSBuild and CodeQL SARIF upload pinned to immutable commits.

## Deliberately preserved

- `.github/workflows/arenastrike-unity-mobile.yml` from PR #30 is unchanged. In particular, Buildalon activation and manual-only APK/iOS gates remain intact.
- No changes to Unity source, game simulation, runtime dependencies, package manifests, secrets, infrastructure, or deployment.
- No changes to PR #29 or PR #30 branches.
- `docs/AI_USAGE_LOG.md` was not edited because it has concurrent open-PR ownership/overlap; this phase log preserves this branch's evidence independently.

## Verification

At the time of this commit, no GitHub Actions run has yet been observed for the new branch head. Therefore:

- Workflow syntax / policy: **NOT RUN** on this branch head.
- OSV-Scanner: **NOT RUN** on this branch head.
- Security/zizmor: **NOT RUN** on this branch head.
- .NET CI: **NOT RUN** on this branch head.
- Unity EditMode/PlayMode: **NOT RUN** on this branch head.
- Android APK and iOS export: intentionally **NOT RUN**; they require explicit manual dispatch.

Historical parent-branch results are reference evidence only and do not validate this new head.

## Risks and open issues

- Security/zizmor has outstanding findings across other workflows; this two-file change is not represented as a complete supply-chain remediation.
- The parent PR #30 security run failed with 125 zizmor findings (25 medium, 24 high, 76 suppressed). Each finding still requires contextual triage.
- Parent PR #29 OSV failed before scanning because its reusable workflow referenced deprecated `actions/upload-artifact@v3`; this branch updates the reusable workflow reference but must prove exact-head execution.
- No qualified security or Unity/mobile specialist review is recorded.
- No physical Android device installation/launch test or iOS export/device test is recorded.

## Acceptance criteria

1. Exact-head OSV reusable workflow completes successfully.
2. SecurityCodeScan workflow lint and execution pass without broad permissions or mutable action references.
3. Full exact-head .NET CI passes.
4. Unity EditMode and PlayMode pass with non-empty results and zero failures/skips.
5. Android APK and iOS export remain manual-only in ordinary PR/push runs.
6. Remaining zizmor findings are separately triaged and remediated without suppressing meaningful findings.
7. Relevant human security and Unity/mobile reviews are recorded before readiness/merge.

## Next step

Run exact-head CI and scanner workflows on this stacked branch, inspect every failure, then address the highest-severity remaining workflow findings in a separate bounded change. Keep all PRs draft and unmerged until the required reviews and gates pass.


## Exact-head revalidation addendum

The first PR-triggered checks for head `bead4af304336574565d5846f77f184092ee705d` completed:

- **PASS** Policy Gate — run [49669875203](https://github.com/live-egypt/ArenaStrike/actions/runs/49669875203).
- **PASS** .NET Release build, NUnit tests, repository verification, asset catalog validation, and real Kestrel/WebSocket smoke — run [49669875203](https://github.com/live-egypt/ArenaStrike/actions/runs/49669875203).
- **PASS** Gitleaks — run [49669875153](https://github.com/live-egypt/ArenaStrike/actions/runs/49669875153).
- **FAIL** zizmor — run [49669875153](https://github.com/live-egypt/ArenaStrike/actions/runs/49669875153): 120 findings (22 medium, 21 high, 77 suppressed, 21 unsafe fixes). Findings remain in other workflows, including dangerous `workflow_run` use in Appknox, unpinned actions, and checkout credential persistence. This is not a clean security result.
- **NOT RUN** OSV on that head: the stacked PR targets PR #30's branch rather than `main`, and the original trigger only selected `main`. The OSV pull-request branch filter was then expanded to include this exact parent branch in commit `1bd72ab12043f7864bdf64cbc25e78a40ec86355`; a fresh run is required.
- **NOT RUN** SecurityCodeScan: it is deliberately `workflow_dispatch` only; no manual dispatch was issued.
- **NOT RUN** Unity tests on this integration head: this branch does not change Unity source or the Unity workflow. The unchanged parent PR #30 Unity run remains reference evidence, not an exact-head rerun.
- Android APK / iOS export remain intentionally skipped unless manually requested.

The phase is still **OPEN**. No finding was suppressed or waived by this integration. The new OSV trigger change requires another exact-head Policy Gate, OSV, CI, and Security run.


## Security follow-up — Appknox trigger hardening

- Commit: `7194fe975f351f72672e32f7e8d19d1991d55667`.
- Replaced the privileged `workflow_run` trigger with explicit `workflow_dispatch`.
- The operator supplies the successful Unity workflow run ID; the workflow downloads only the named `ArenaStrike-Android12-APK` artifact from that run, verifies the APK is non-empty, then invokes the pinned Appknox action.
- Removed the source checkout entirely: this artifact-only scan does not need repository source, so it no longer creates a checkout credential-persistence path.
- Kept explicit read permissions and the minimum `security-events: write` permission for SARIF upload. No Appknox secret value was read or changed.
- Trade-off: Appknox no longer starts automatically after a Unity build. This is intentional until a safer artifact-provenance handoff can be designed and tested. Manual scan requires a successful APK-producing Unity workflow run and configured `APPKNOX_ACCESS_TOKEN`.

### Evidence from the prior exact-head security run

- Security run `49670087600` — **FAIL**; zizmor job `152991557823`.
- The inspected log reports 120 findings: 22 medium, 21 high, 77 suppressed, 21 unsafe fixes.
- Confirmed actionable classes include `dangerous-triggers` in Appknox, `artipacked` on multiple checkout steps, `unpinned-uses` in several scanner workflows, and `excessive-permissions` in Defender for DevOps.
- The Appknox trigger finding and its associated checkout credential finding are specifically addressed by this follow-up. All other findings remain open pending per-file review; no global suppression or broad automated rewriting was used.
- The exact-head checks for this new commit have not yet completed at the time this addendum was written.


## Exact-head validation — commit `22f5f66a6c871525693886289e45af8ad6d84bc3`

- **PASS** Policy Gate — CI run `49672055445`.
- **PASS** .NET Release build — 0 warnings / 0 errors; NUnit **44/44**; repository invariant verifier; asset catalog validator; live Kestrel/WebSocket smoke — CI run `49672055445`.
- **PASS** Gitleaks — Security run `49672055559`.
- **FAIL** zizmor — Security run `49672055559`: **118 findings** (21 medium, 20 high, 77 suppressed, 20 unsafe fixes). Compared with 120 on the previous tested head, the Appknox follow-up removed the `dangerous-triggers` finding and two Appknox checkout-related findings. Remaining findings are concentrated in other workflow files: unpinned action refs, checkout credential persistence, and broad Defender permissions. They remain unresolved.
- **PASS (execution only; coverage incomplete)** OSV-Scanner — run `49672056036`. The reusable workflow now executes, but logs show no `packages.lock.json` / Unity `packages-lock.json` lockfiles; OSV reported zero packages in the scanned project files and no package sources. Therefore this run does **not** establish complete dependency vulnerability coverage. No claim of a clean dependency audit is made.
- **NOT RUN** Unity EditMode/PlayMode on this integration head: no Unity source or Unity test workflow was changed in this phase. Parent PR #30's Unity test result is historical evidence only.
- **NOT RUN** Android APK / iOS export; these remain explicit manual-only jobs. No physical Android or iOS device validation is evidenced.
- **NOT RUN** SecurityCodeScan manual dispatch.
- No human security, Unity/mobile or QA approval is recorded.

### Follow-up required

1. Resolve remaining zizmor findings file-by-file, pinning verified immutable action SHAs and disabling checkout credential persistence only where no authenticated Git operations are required.
2. Fix dependency inventory coverage by generating and committing NuGet and Unity lockfiles through their actual package managers, then rerun OSV against those lockfiles. Do not synthesize lockfile contents.
3. Run Unity EditMode/PlayMode against the final integration head after any Unity or workflow changes.
4. Keep Android APK/iOS export opt-in; perform Android install/launch on a physical device and iOS export/device validation before release.
5. Obtain qualified human security and Unity/mobile review. PR #51 remains draft and stacked on PR #30/#29.


## Security follow-up — Microsoft Defender workflow hardening

- Commit: `b6b90eb62a7f20a89ef081ebba8b67a5e0e91b09`.
- Updated `.github/workflows/defender-for-devops.yml` only.
- Replaced mutable action tags with immutable, verified commits:
  - `actions/checkout` v7.0.1: `3d3c42e5aac5ba805825da76410c181273ba90b1`.
  - `actions/setup-dotnet` v4.3.1: `67a3573c9a986a3f9c594539f4ab511d57bb3ce9`.
  - `microsoft/security-devops-action` v1.12.0: `08976cb623803b1b36d7112d4ff9f59eae704de0`.
  - `github/codeql-action/upload-sarif` v4: `536ab0cf61cdc964bbc218ac93b5274e7c297b2c`.
- Set runner to `windows-2025`; scoped job permissions to `contents: read` and `security-events: write`; set checkout `persist-credentials: false`.
- The Microsoft action was upgraded from v1.6.0 to v1.12.0 to use the current supported action release rather than pinning the older Node 16 implementation. The exact workflow run must validate the compatibility of this upgrade.
- No runtime code, game logic, dependencies, package manifests, secrets, infrastructure, or deployment settings changed.

### Baseline evidence before this follow-up

- PR #51 head before this commit: `ae4230ea0c0d4d64a13b755842d1c5419920c82a`.
- CI / Policy Gate: **PASS**, run [49672247529](https://github.com/live-egypt/ArenaStrike/actions/runs/49672247529).
- Gitleaks: **PASS**, Security run [49672247473](https://github.com/live-egypt/ArenaStrike/actions/runs/49672247473).
- zizmor: **FAIL**, same Security run. Inspected job `152999204968`; visible output contained 20 `unpinned-uses` errors and 21 warning findings, including `excessive-permissions` and `artipacked`. The Defender workflow contributed four unpinned action references and the broad permission finding. This follow-up addresses that file's findings only; other workflows remain open.
- OSV reusable workflow: **PASS (execution only; dependency coverage incomplete)**, run [49672248041](https://github.com/live-egypt/ArenaStrike/actions/runs/49672248041). The previously documented lockfile/package-inventory gap remains unresolved.
- Unity Editor tests, Android/iOS builds, physical-device checks, and manual SecurityCodeScan remain **NOT RUN** on the integration branch.

### Validation status for commit b6b90eb

All exact-head checks are **PENDING** until GitHub Actions reports runs for this commit. Do not reuse the previous SHA's results as validation. Keep PR #51 draft and unmerged.


## Additional scanner workflow hardening — 2026-12-16

### Scope

Applied a second bounded hardening pass across the existing scanner workflows. No workflow was deleted or disabled.

- Pinned the Bandit, Codacy SARIF upload, DevSkim, OSSAR, and Scorecard SARIF action references to immutable commits already used by the prior PR #25 remediation branch.
- Pinned checkout in Bandit and Frogbot; set `persist-credentials: false` for checkouts in those workflows.
- Disabled persisted checkout credentials in the remaining workflows identified by the prior zizmor `artipacked` findings: Anchore Syft, CI, GHCR publish, Security, Bearer, CRDA, Crunch42, Debricked, DXF verifier, Hadolint, MobSF, and PowerShell.
- Pinned the CRDA installer to verified upstream commit `99744decfe48e62f0304d622c34bce5f1d045858`; the CRDA scanner action and Debricked action remain unpinned because their immutable upstream commit SHAs have not yet been verified. They are not silently removed.
- No game runtime, Core, Server, Unity source, package manifest, secret value, infrastructure, or deployment changes.

### Transient validation failure and correction

- The first batch introduced incorrect indentation for the new checkout `with:` block in Codacy, DevSkim, and OSSAR.
- Policy Gate caught the YAML syntax error on the intermediate head; this was not ignored.
- Corrected the indentation in commits:
  - `f4bba88729cbf03f3e6b342d4df881a837c642c0`
  - `cdc1bd8184e06fc7f2a54cb5e6d74527859b7ddb`
  - `2654c5134661bbda9b59ca407a00f7916e87908b`
- Policy Gate then passed on head `2654c5134661bbda9b59ca407a00f7916e87908b` in run [49763855804](https://github.com/live-egypt/ArenaStrike/actions/runs/49763855804). The .NET CI and OSV jobs were still running at the time of inspection; no final conclusion is claimed for that head.

### Current checkpoint

- Latest code/workflow head before this documentation update: `15e5752f5124a0f513dba66c234cbf736bef16ec`.
- This head includes the 18 workflow files listed in the GitHub compare result against `71003fdc862037b5be37679bfe129ff2f582eb29`.
- Exact-head CI, zizmor, and OSV results are **PENDING** for `15e5752f5124a0f513dba66c234cbf736bef16ec`; results from the intermediate head are not substituted.
- Remaining known action-pin blockers: `.github/workflows/crda.yml` (CRDA scan action and openshift installer action beyond the verified installer pin) and `.github/workflows/debricked.yml` (Debricked action). The next step is upstream SHA verification, not suppression or deletion.
- PR #51 remains Draft and unmerged; no specialist review or release approval is recorded.


### Secret-name alignment follow-up — 2026-12-16

- PR #30's parent branch was updated to use `UNITY_EMAIL` consistently in all three Buildalon activation steps; `UNITY_PASSWORD` remains unchanged.
- Buildalon action documentation confirms the `username` input is the Unity account email; `UNITY_EMAIL` is the repository's canonical secret name.
- Parent commit: `7492a8a42cfbf2bb0e9a3dd8b3e5598755b95393`.
- PR #30 Unity workflow run `49853581947` is still in progress at the latest observation: Core DLL build and generated-plugin verification passed; Unity Editor installation was still running. Activation and EditMode/PlayMode results are pending.
- The PR #51 branch remains stacked on PR #30. Do not claim the inherited secret-name change has passed until the relevant exact-head workflow completes.

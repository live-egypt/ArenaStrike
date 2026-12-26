# Phase Log — CI Workflow Remediation — 2026-12-12

## Goal
Repair exact, observed GitHub Actions failures on the existing PR #25 branch without weakening scanner gates or changing the default branch.

## Baseline
- Repository: `live-egypt/ArenaStrike`
- Base: `main` at `1bdac6542387a5df409d60fdf8870ada26c4728f`
- Work branch: `ci/pin-actions-fix-recurring-20261212`
- PR: #25 (Draft, open; no merge)
- PR head at initial evidence capture: `1f2e0e2ed26fd96199c3ce1c45e33037faeb817e`

## Evidence before changes
- CI run [48951466845](https://github.com/live-egypt/ArenaStrike/actions/runs/48951466845): .NET build, tests, repository invariants, asset catalog validation and real Kestrel/WebSocket smoke passed. Policy Gate failed parsing `.github/workflows/ossar.yml` because the `with:` block was indented beneath `uses:`.
- Security run [48951466837](https://github.com/live-egypt/ArenaStrike/actions/runs/48951466837): Gitleaks passed. zizmor found three `cache-poisoning` findings on Unity Library cache entries using a shared restore prefix, plus one workflow-level `security-events: write` permission in OSV-Scanner.
- OSV run [48951467206](https://github.com/live-egypt/ArenaStrike/actions/runs/48951467206): `startup_failure`, no job records. The earlier PR #22 run [48950137293](https://github.com/live-egypt/ArenaStrike/actions/runs/48950137293) passed with the v2.7.1 reusable workflow, explicit runner, and per-job permissions.
- Unity Mobile run [48951466833](https://github.com/live-egypt/ArenaStrike/actions/runs/48951466833): `ArenaStrike.Core.dll` built successfully with zero warnings/errors. Secret preflight then failed: `UNITY_LICENSE=false`, `UNITY_EMAIL=false`, `UNITY_PASSWORD=true`. Unity tests and platform builds were skipped. Secret values were not read.

- Additional workflow review found Appknox had been switched to `workflow_dispatch` while retaining `workflow_run` event expressions, which made the manual job unusable. It now requires a run ID and validates that the source is a successful Unity Mobile workflow run from this repository's `main` branch before downloading the APK and scanning it.

## Changes on this branch
- Fixed the OSSAR checkout `with:` indentation.
- Made Unity Library cache keys include `github.ref` and removed the shared fallback restore prefix, preventing cross-ref cache reuse.
- Scoped OSV `security-events: write` to the two reusable-workflow jobs, added `actions: read` and `contents: read` at job scope, and set `runs-on: ubuntu-24.04` explicitly for both jobs. Upstream reusable workflow remains pinned to v2.7.1 commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`.
- Updated `docs/IMPROVEMENT_ROADMAP.md` and `docs/INTEGRATIONS.md` with observed evidence and remaining blockers.

## Validation
- Before-change .NET CI: PASS (run 48951466845).
- Before-change YAML policy parse: FAIL (OSSAR indentation); corrected in branch.
- Before-change Gitleaks: PASS.
- Before-change zizmor: FAIL (three cache poisoning findings, one broad permission); corrected in branch, rerun pending.
- OSV exact-head after caller correction: PENDING.
- Unity Core DLL build: PASS; Unity license preflight: BLOCKED by missing `UNITY_LICENSE` and `UNITY_EMAIL`; Unity tests, Android and iOS: NOT RUN.
- No local YAML parse/build/test was executed in this tool session; updated files require exact-head CI validation.

## Safety
- `main` was not modified.
- No PR was merged or closed.
- No repository secrets were read, created, changed, or printed.
- No scanner was disabled, suppressed, or configured to ignore findings.
- No deployment, release, infrastructure, or dependency change was made.
- PR #25 remains a draft for human review.

## Acceptance
1. Exact-head Policy Gate parses every workflow YAML and passes repository governance checks.
2. zizmor and Gitleaks complete without new actionable findings; any remaining finding is triaged with evidence.
3. OSV-Scanner starts, completes the scan, and findings are reviewed; execution success alone is not a clean vulnerability assertion.
4. Unity Personal license flow provides a valid supported license to Unity tests/builds without exposing credentials; then EditMode/PlayMode and Android/iOS build checks run.
5. Required human specialist review is recorded before merge.

## Next
Inspect exact-head CI after these commits. Resolve remaining zizmor findings from the logs, investigate OSV if still startup-failing, and keep Unity/mobile blocked until the license path is proven. Do not merge without explicit human authorization.


## Exact-head follow-up — 2026-12-12 09:00 UTC

### Newly reproduced failures on PR #25 head `5e66fd433edb0b63aa140cf5acde40819fffc493`

- Security run [48954949725](https://github.com/live-egypt/ArenaStrike/actions/runs/48954949725): Gitleaks PASS; zizmor FAIL with exactly three high `cache-poisoning` findings at the three Unity Library cache steps. The cache action was still allowed to save runtime artifacts on `pull_request` events. The previous per-ref key isolated PR caches but did not prevent an untrusted PR run from writing its own cache.
- OSV run [48954950013](https://github.com/live-egypt/ArenaStrike/actions/runs/48954950013): FAIL, exit 127. The v2.7.1 CLI rejected `--skip-git` (`flag provided but not defined`) in both baseline and PR scans. This is a scanner invocation error, not a vulnerability finding.
- OSSAR run [48954949789](https://github.com/live-egypt/ArenaStrike/actions/runs/48954949789): FAIL because the OSSAR Guardian executable requires `.NET Core 3.1.2`, which is absent from the Windows runner. No C# finding was produced. Do not install an obsolete runtime or suppress the scanner without a separate compatibility/coverage decision.
- Unity Mobile run [48954949757](https://github.com/live-egypt/ArenaStrike/actions/runs/48954949757): Core DLL build PASS; secret preflight FAIL because `UNITY_LICENSE` and `UNITY_EMAIL` were absent while `UNITY_PASSWORD` was present. Unity tests and platform builds were skipped. Secret values were not read or printed.

### Corrective changes in this follow-up

- Unity Library cache keys now use only the package manifest and exact Unity editor version. For `pull_request` events, `lookup-only: true` prevents cache writes while permitting reads from the trusted base-branch cache. Trusted non-PR runs may populate the cache. No restore-prefix fallback is configured.
- Removed the obsolete `--skip-git` flag from both OSV v2.7.1 reusable-workflow invocations. Recursive scanning remains enabled with `-r ./`.
- No scanner is disabled, no finding is suppressed, and no secret was changed.

### Validation after this follow-up

- Workflow source edits: committed to this PR branch only.
- Exact-head CI after these edits: PENDING; no pass is claimed.
- OSSAR compatibility: BLOCKED pending a supported scanner/runtime path or an evidence-based decision to retire the overlapping scanner.
- Unity Personal activation/build: BLOCKED pending correction of the license workflow contract; do not add `UNITY_LICENSE` or `UNITY_EMAIL` by guessing values. The separate username/password activation path is being investigated in PR #21.



## OSSAR compatibility correction — 2026-12-12

- Exact PR #25 run [48955810211](https://github.com/live-egypt/ArenaStrike/actions/runs/48955810211) failed in OSSAR because the pinned `github/ossar-action@v1.1.0` commit `5871e59f2d6785d1290e82568cbe9e236814adcb` launched `Microsoft.Guardian.Cli.exe` requiring `Microsoft.NETCore.App 3.1.2`, absent from the current Windows 2025 runner. No SARIF findings were produced.
- Comparison with successful OSSAR run [48950137112](https://github.com/live-egypt/ArenaStrike/actions/runs/48950137112) showed that the previously working `github/ossar-action@v1` resolved to immutable commit `786a16a90ba92b4ae6228fe7382fb16ef5c51000`, which runs the Microsoft Security DevOps CLI 0.215.1 and completed successfully on the same hosted runner family.
- Pinned OSSAR to that exact previously successful commit SHA, retaining the scanner and SARIF upload. This is a compatibility rollback based on observed evidence, not a scanner suppression or gate bypass.
- Exact-head OSSAR validation after this pin: PENDING. Do not mark the scanner green until the new run completes.



## Exact-head follow-up — 2026-12-12 09:45 UTC

### Reproduced on PR #25 merge commit `76a780c5ede477fe8b41d520daf1ab8b58808a37`

- Security run [48955993086](https://github.com/live-egypt/ArenaStrike/actions/runs/48955993086): Gitleaks PASS; zizmor FAIL with three high `cache-poisoning` findings on Unity Library cache actions. The earlier dynamic `lookup-only` input was not sufficient to satisfy zizmor's static audit.
- PSScriptAnalyzer run [48955993095](https://github.com/live-egypt/ArenaStrike/actions/runs/48955993095): FAIL before analyzer execution because the hosted PowerShell environment had no registered `PSGallery` repository. This was setup failure, not a PowerShell source finding.
- OSV run [48955993357](https://github.com/live-egypt/ArenaStrike/actions/runs/48955993357): process PASS, but scanner output reports no lockfiles and no resolved packages for the centrally managed NUnit test references. Treat dependency coverage as PARTIAL, not a clean vulnerability assertion.

### Corrective edits in this follow-up

- Replaced all three `actions/cache` steps with the pinned `actions/cache/restore` action. This workflow now reads an existing trusted cache but cannot write/save runtime artifacts from PR code. This intentionally trades cache population/performance for a statically auditable trust boundary.
- PSScriptAnalyzer now registers the default PowerShell Gallery repository when it is missing before setting its installation policy and installing the analyzer.
- No zizmor finding was suppressed; no analyzer was disabled; no package vulnerability assertion was inferred from an empty scan.

### Validation
- Source edits committed to PR #25 branch only.
- Exact-head CI after this follow-up: PENDING.
- OSV dependency coverage: PARTIAL/BLOCKED pending generated lockfile-based scanning for centrally managed NuGet packages.
- Unity platform build: BLOCKED by separate Personal-license/project-settings path; do not conflate with this workflow remediation.


## Exact merge-result zizmor follow-up — 2026-12-12

- The PR #25 merge-result Security run [48959072766](https://github.com/live-egypt/ArenaStrike/actions/runs/48959072766) reported one high `unpinned-uses` finding at `.github/workflows/unity-license.yml` for `actions/setup-dotnet@v4`.
- The finding was in the merge result from the then-current `main` workflow. The PR branch's earlier version of that file did not yet contain the shared Core build bootstrap, so the first attempt to patch only the branch copy could not match the merge-result source.
- Reconciled the branch copy with the required .NET/Core bootstrap and pinned `actions/setup-dotnet` to immutable commit `67a3573c9a986a3f9c594539f4ab511d57bb3ce9` (v4.3.1). The build outputs the shared Core assembly to Unity's Plugins directory before Unity setup.
- The workflow remains on the existing username/email + password activation contract; no secret value was read or modified.
- Exact merge-result zizmor validation after this correction: PENDING.


## Exact branch validation trigger — 2026-12-12

- PR #25's previous Security run validated head `7b690b5567c189a0385fd069fcd05e126e4cf392` and exposed the unpinned setup-dotnet action inherited from the merge result.
- After pinning the .NET setup action in the PR branch, no new Security run was created for the updated head because this workflow's push trigger was restricted to `main`.
- Added only the active remediation branch `ci/pin-actions-fix-recurring-20261212` to the Security workflow push filter so the exact branch revision is audited. Pull-request and scheduled triggers remain unchanged.
- This is a validation trigger, not evidence of a passing audit. The new run must complete and its zizmor output must be checked.


## Exact-branch security validation after action pin — 2026-12-12

- Security run [48968165414](https://github.com/live-egypt/ArenaStrike/actions/runs/48968165414), branch `ci/pin-actions-fix-recurring-20261212`, commit `2b9bb57950bdc26d31e842038eee88efdd31d88a`: PASS. Both zizmor and Gitleaks jobs completed successfully.
- zizmor log: `No findings to report`; the tool also reports 79 suppressed findings. These are pre-existing suppressions and have not been treated as reviewed/approved merely because the current run is green. They remain a separate audit item.
- Gitleaks log: `no leaks found`; no secret values were accessed or changed.
- A subsequent Security run [48968168358](https://github.com/live-egypt/ArenaStrike/actions/runs/48968168358), commit `ace581652a29531122ae83ac19c307feaace0a69`, also completed PASS; zizmor PASS and Gitleaks PASS.
- CodeQL run [48968088140](https://github.com/live-egypt/ArenaStrike/actions/runs/48968088140), PR #25 head `316e264597f0b8b243254bc3603d9085b3816fd1`: PASS for the configured C#, Python and Actions analyses.
- This validates the action pin and the security workflow on the reviewed branch revision. It does not establish complete vulnerability coverage: OSV previously reported no resolved packages for central NUnit references, so dependency coverage remains PARTIAL pending lockfile-based review.
- PR #25 remains Draft and unmerged. Human security review is still required.

# Phase log — 2026-12-10 live CI and workflow audit

## Objective
Revalidate the current PR head, classify exact-head GitHub Actions outcomes, inspect startup failures and unresolved security review comments, and establish the next bounded correction without hiding failed checks.

## Repository state
- Repository: `live-egypt/ArenaStrike`
- PR #4: OPEN, DRAFT, base `main`, head branch `import/phase2-source`.
- Head SHA: `555072475b8b6e94c1eaeb093ea9d4863bd4dcb4`.
- Base/main SHA: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`.
- PR #4 remains the migration/review boundary. No merge or main-branch write.

## Exact-head evidence

| Check | Status | Evidence / interpretation |
|---|---|---|
| Core CI | **PASS** | [run 48450412001](https://github.com/live-egypt/ArenaStrike/actions/runs/48450412001) |
| Core DLL build | **PASS** | Unity workflow log confirms generated `UnityClient/Assets/Plugins/ArenaStrike.Core.dll`. |
| .NET tests | **PASS** | Unity workflow log reports 44 total, 44 passed. |
| Unity EditMode/PlayMode | **BLOCKED** | [run 48450412099](https://github.com/live-egypt/ArenaStrike/actions/runs/48450412099); license strategy could not be determined; three Unity activation secrets were empty. |
| Android IL2CPP / iOS export | **NOT RUN** | Both dependent jobs were skipped after the Unity test job failed. No mobile artifacts verified. |
| Contrast Scan | **FAIL / INVALID CONFIGURATION** | [run 48450412066](https://github.com/live-egypt/ArenaStrike/actions/runs/48450412066); sample JAR path `mypath/target/myartifact.jar`, missing organization ID. Not a valid project scan. |
| OSV-Scanner | **BLOCKED** | run 48450420754: `startup_failure`, no job record exposed. |
| njsscan | **BLOCKED** | run 48450419334: `startup_failure`, no job record exposed. |
| Security | **BLOCKED** | run 48450417810: `startup_failure`, no job record exposed. |
| Hadolint | **BLOCKED** | run 48450416147: `startup_failure`, no job record exposed. |
| SecurityCodeScan | **BLOCKED** | run 48450414535: `startup_failure`, no job record exposed. |
| PSScriptAnalyzer, Codacy, Bandit, Bearer, OSSAR, MobSF, DevSkim, Microsoft Defender | **PASS** | Exact-head run query returned success for these workflows. |
| Specialist review | **NOT RUN** | No qualified specialist approval is recorded. |

## Source and review findings
- `.github/workflows/contrast-scan.yml` is a vendor sample, not a configured ArenaStrike scan: it uses `ubuntu-latest`, mutable action tags, a placeholder JAR path, and requires three Contrast credentials. `docs/SECURITY.md` currently limits permitted secrets to GitHub token and Unity activation secrets. No Contrast secret was added and no policy was weakened.
- Sampled legacy workflows (`hadolint.yml`, `njsscan.yml`, `securitycodescan.yml`, and `osv-scanner.yml`) contain older runner/action conventions inconsistent with the repository's stated workflow policy. Full inventory and root-cause correlation are still required before edits.
- The Actions API exposed no job records for the five startup failures. The underlying cause is therefore **UNKNOWN**; do not infer malformed YAML, runner outage, or permissions failure without further evidence.
- PR #4 has 11 unresolved DevSkim threads. Findings mention HTTP URLs and localhost in production and test files. Each must be triaged by context; localhost in a local smoke test is expected and should not be blindly replaced. Android manifest and server transport findings require security review.
- `src/ArenaStrike.Server/Program.cs` enables forwarded headers without explicit `KnownProxies`/`KnownNetworks` and exposes `/ws` without a visible browser Origin allowlist. These remain P1 ingress blockers.

## Changes in this phase
- Updated `docs/IMPROVEMENT_ROADMAP.md` with the exact-head CI evidence and blockers.
- No source code, workflow, dependency, secret, infrastructure, PR review state, release or deployment was changed.

## Acceptance status
- Repository/PR/head revalidation: **PASS**.
- Core CI and .NET suite: **PASS**.
- Unity licensing and mobile artifacts: **BLOCKED / NOT VERIFIED**.
- Security workflow coverage: **INCOMPLETE**; five startup failures plus one invalid optional vendor template require triage.
- Review comments: **OPEN** (11 unresolved).
- Workflow audit phase: **NOT CLOSED**. Do not advance to a later implementation phase until every workflow is inventoried, startup failures are explained or explicitly documented as external blockers, policy violations are corrected, and exact-head required CI is green.

## Next bounded action
Inspect all workflow files and Actions check-suite details for the five startup failures. Fix only evidenced root causes in a separate small commit, preserve all security coverage, and rerun exact-head checks. Request security/backend review for the ingress findings before changing server policy.


## Workflow inventory and least-privilege correction — 2026-12-10

### Inventory
- Enumerated 30 workflow YAML files in `.github/workflows`.
- Findings include mutable `@vX` action references and moving `ubuntu-latest`/`windows-latest` runner labels in legacy workflows such as CodeQL template, CRDA, Codacy, DevSkim, Hadolint, njsscan, NowSecure, OSSAR, PowerShell, Scorecard, SecurityCodeScan and vendor integrations.
- Several optional integrations reference credentials not included in the current `docs/SECURITY.md` allowlist: Bearer, Codacy, CRDA/Snyk, Debricked, JFrog, NowSecure, APIsec/42Crunch and Scorecard. No secret values were read, requested, added or logged. These are inventory findings, not evidence that the user has configured those secrets.
- Some workflows grant elevated permissions: Anchore previously had workflow/job `contents: write`; Frogbot has write access for its scan-and-fix behavior; Scorecard requests `id-token: write`. Each needs an explicit purpose and least-privilege justification. Only Anchore was corrected in this slice.
- The five earlier `startup_failure` runs still have no job records through the GitHub Actions API; root cause remains **UNKNOWN**. Do not infer a YAML, runner or permission cause.

### Corrective change
- `.github/workflows/anchore-syft.yml` now uses a pinned Ubuntu 24.04 runner and pinned actions with version comments; builds the local image with a non-release CI tag; creates an SPDX SBOM; uploads the SBOM as a workflow artifact; and removes broad `contents: write`, dependency-submission, and release-asset side effects.
- Official Anchore action metadata confirms `output-file`, `upload-artifact`, `upload-release-assets`, and `dependency-snapshot` controls. The workflow explicitly disables action-managed uploads and uses a separate pinned artifact upload step.
- Commits: `4d7d6cb274a0a56a03d2fdd7c67e456a6c354952`, `8c16ae584fc6475b20b6948744cf385c2b4a9326`.

### Verification
- Exact-head check run set for `8c16ae584fc6475b20b6948744cf385c2b4a9326`: **IN PROGRESS / QUEUED** at inspection. Anchore run [48451541358](https://github.com/live-egypt/ArenaStrike/actions/runs/48451541358); no outcome or artifact is claimed yet.
- No .NET, Unity, Android, iOS, security scan, or SBOM artifact result is claimed for this new head until the run completes and artifacts are inspected.

### Acceptance status
- Anchore workflow permission/action hardening: **IMPLEMENTED; CI NOT YET VERIFIED**.
- All-workflow inventory: **PARTIAL**; 30 files enumerated and major classes of policy violations recorded, but each workflow still needs an explicit disposition.
- Security workflow startup failures: **BLOCKED / UNKNOWN ROOT CAUSE**.
- PR review threads: **11 OPEN**; no automated finding was dismissed or resolved.
- Phase: **NOT CLOSED**.


## Follow-up: exact SBOM/Hadolint failure diagnosis — 2026-12-10

### Repository revalidation
- PR #4 remains OPEN/DRAFT, base `main`, branch `import/phase2-source`; no merge or main write.
- Previous head `fcb15faf7dde754330b452dd9e1728bfc3ab6767` had exact-head CI outcomes captured below.

### Confirmed root cause and correction
- Anchore run [48451612288](https://github.com/live-egypt/ArenaStrike/actions/runs/48451612288) **FAIL**. Its job log conclusively shows `docker build . --file Dockerfile` failed because root-level `Dockerfile` does not exist. The actual production Dockerfile is `src/ArenaStrike.Server/Dockerfile`.
- Corrected `.github/workflows/anchore-syft.yml` to build with `--file src/ArenaStrike.Server/Dockerfile`.
- Corrected `.github/workflows/hadolint.yml` to lint that same real server Dockerfile; also pinned checkout and CodeQL SARIF upload actions and moved runner to `ubuntu-24.04`.
- Commits: `2dda97f7b8b9e53b8b4794367ac4982122c870ec` (Anchore target path), `8007bdacd9a43645a96c1f80eb16aa5cbb37cee5` (Hadolint target + policy hardening).

### Startup failures remain unresolved
- Exact runs for OSV-Scanner [48451622198](https://github.com/live-egypt/ArenaStrike/actions/runs/48451622198), Hadolint [48451620447](https://github.com/live-egypt/ArenaStrike/actions/runs/48451620447), Security [48451616116](https://github.com/live-egypt/ArenaStrike/actions/runs/48451616116), SecurityCodeScan [48451618086](https://github.com/live-egypt/ArenaStrike/actions/runs/48451618086), and njsscan [48451614353](https://github.com/live-egypt/ArenaStrike/actions/runs/48451614353) ended `startup_failure` with zero jobs exposed by GitHub Actions API. This means no step ran; the API does not expose a root-cause message. The actual YAML has identifiable policy drift (mutable action refs/runners) but that is not proven to be the cause of startup_failure. Do not claim a cause or suppress the workflows.

### Latest head verification
- New head: `8007bdacd9a43645a96c1f80eb16aa5cbb37cee5`.
- Exact-head checks were queued at inspection; Anchore job [48451754538](https://github.com/live-egypt/ArenaStrike/actions/runs/48451754538), Hadolint job/run must be checked after dispatch. No new pass/fail result is claimed.
- Unity run [48451612225](https://github.com/live-egypt/ArenaStrike/actions/runs/48451612225) on prior head was still running; no Unity licensing or mobile artifact result is claimed.

### Acceptance
- Anchore missing-Dockerfile root cause: **IDENTIFIED AND CORRECTED; RE-RUN PENDING**.
- Hadolint target mismatch: **CORRECTED; RE-RUN PENDING**.
- Five workflow startup failures: **BLOCKED / ROOT CAUSE NOT EXPOSED**.
- Workflow audit: **NOT CLOSED**; 11 DevSkim review threads remain open.

# Phase log — PR #75 exact-head CI and Codacy triage

Date: 2026-12-23
Repository: live-egypt/ArenaStrike
Branch: integration/phase1-2-unity-ci-convergence-20261222
Tested head: c240f6bf6209927f631c2122cf62a715d7d0bd72

## Objective
Refresh the integration candidate's evidence after the Codacy action migration. Distinguish workflow completion from scanner quality and platform build evidence.

## Scope
Read-only verification of PR metadata, review threads, workflow runs and job logs; documentation-only evidence update. No runtime code, workflow, dependency, secret, branch protection or infrastructure changes.

## Evidence

| Area | Result | Evidence |
|---|---|---|
| .NET Release build | PASS | CI run [51390176216](https://github.com/live-egypt/ArenaStrike/actions/runs/51390176216), build 0 warnings / 0 errors |
| NUnit | PASS | 44/44 in CI run 51390176216 |
| Repository verifier | PASS | VERIFY PASSED in CI run 51390176216 |
| Real Kestrel/WebSocket smoke | PASS with log note | Smoke checks passed in CI run 51390176216; one unexpected connection-error log line appeared after checks and needs lifecycle review |
| Policy Gate | PASS | Job in CI run 51390176216 |
| Unity EditMode | PASS | 22/22 in run [51390175584](https://github.com/live-egypt/ArenaStrike/actions/runs/51390175584) |
| Unity PlayMode | PASS | 1/1 in run 51390175584 |
| Android APK / iOS export | NOT RUN | Both jobs skipped because manual inputs were not selected |
| Security / OSV / Defender / DevSkim / Bearer / Hadolint / OSSAR / Syft / PSScriptAnalyzer | PASS at workflow/job conclusion | Runs 51390175518, 51390176200, 51390175582, 51390175803, 51390175575, 51390175646, 51390175670, 51390175585, 51390175627 |
| Codacy workflow | PASS at workflow level; scan NOT CLEAN / PARTIAL | Run [51390175612](https://github.com/live-egypt/ArenaStrike/actions/runs/51390175612): 20 findings, 2 errors |

## Codacy breakdown
- Checkov: 6 findings.
- Lizard: 11 findings.
- Prospector: 2 findings.
- ShellCheck: 1 finding.
- Semgrep: one analysis error; one file partially analyzed.
- PMD7: one analysis error.
- Seven files were skipped by .semgrepignore.
- The log records initial ENOENT for Lizard, Checkov and PMD followed by installation attempts. This environment behavior and the two analysis errors need reproducibility work. No finding was suppressed or marked resolved.

## Review and governance
- PR #75 remains Draft, with 47 changed files and 135 commits in its aggregate diff.
- Open review threads include secret references in the Unity workflow, loopback literals in URL-policy test cases, and Checkov's workflow_dispatch inputs.
- The secret references use GitHub Secrets expressions; this is not itself proof that secret values were exposed. Verify workflow log masking and repository history before disposition.
- Checkov's complaint concerns manual boolean inputs that gate platform builds. Preserve explicit platform build gating; evaluate a workflow redesign or a reviewed exception rather than suppressing the finding.
- No independent human CODEOWNER approval is recorded.

## Risks / blockers
1. Codacy findings and two scanner errors are not dispositioned.
2. Android/iOS platform exports and physical-device tests have not run.
3. The smoke-test log's unexpected connection error requires inspection, despite all scripted assertions passing.
4. Independent Unity/mobile and security review is outstanding.
5. Open review threads and branch protection requirements remain unresolved.

## Acceptance criteria
- Re-run Codacy with stable, reproducible tool availability and zero scanner errors; inspect and disposition every finding with evidence.
- Resolve review threads only after source-level proof and appropriate reviewer confirmation.
- Execute Android ARM64 IL2CPP APK and iOS Xcode export jobs, then inspect artifacts.
- Add device/performance/security test evidence and independent specialist review.
- Obtain required human approval and passing required checks before any merge decision.

## Next step
Investigate Codacy's SARIF findings and scanner errors without suppressions; in parallel, inspect the smoke-test disconnect log and current review threads. Keep PR #75 Draft until all gates are satisfied.

## Actions not taken
No merge, auto-merge, release, deployment, infrastructure modification, secret rotation, branch deletion, main update, or agent-wallet spend.


## Follow-up verification — documentation head 66adb3f2ebe2d3e284814a374b3376b46cb11326

The two documentation commits that followed the original code-evidence head were subsequently validated by exact-head pull_request workflows:

- .NET CI run [51403982790](https://github.com/live-egypt/ArenaStrike/actions/runs/51403982790): PASS. Release build 0 warnings / 0 errors, NUnit 44/44, repository verifier and smoke script passed; Policy Gate job conclusion PASS.
- Unity run [51403982582](https://github.com/live-egypt/ArenaStrike/actions/runs/51403982582): PASS for EditMode 22/22 and PlayMode 1/1 (0 failures, 0 skipped). Android APK and iOS Xcode export jobs: SKIPPED / NOT RUN.
- Security, OSV, Defender, DevSkim, Bearer, Hadolint, OSSAR, Syft and PSScriptAnalyzer workflow conclusions: PASS (exact-head run IDs: 51403982685, 51403983347, 51403982866, 51403982619, 51403982526, 51403982701, 51403982464, 51403982687, 51403982553).
- Codacy run [51403982735](https://github.com/live-egypt/ArenaStrike/actions/runs/51403982735): workflow PASS, scan still NOT CLEAN / PARTIAL. Exact log: 20 findings, 2 scanner errors; Checkov 6 (five empty workflow_dispatch input findings plus one top-level permissions finding), Lizard 11 across 8 files, Prospector 2, ShellCheck 1. Semgrep: 1 error and 1 partially analyzed file; 7 files skipped by .semgrepignore. PMD7: 1 error. Checkov, Prospector, PMD7 and Lizard were initially unavailable, then runtime installation was attempted; do not treat that as a stable reproducibility guarantee.
- Unity EditMode and PlayMode result XMLs explicitly reported totals 22 and 1 respectively, failed=0 and skipped=0.
- PR #75 head remains 66adb3f; PR remains Draft, 48 changed files / 137 commits in the aggregate diff. No independent human approval is recorded.
- CodeAgent Mobile was checked again: five managed agents available, no sessions, wallet $0.50. No agent task was started and no wallet credit was spent because the connector requires an existing session ID and has no session-creation action. Basic Memory Cloud reports its free trial expired (2026-12-18); its agent runner is unavailable. Do not represent either as an executed agent review.
- Skills used as guidance: PR/code review, QA verification, systematic debugging, Unity health/bug investigation, WebSocket and supply-chain/security review. Skill guidance is not a substitute for independent reviewer sign-off.

## Updated disposition
The documentation head has green CI and Unity test suites, but the PR is not merge-ready. The Codacy findings/errors, Android/iOS export, physical-device/performance tests, open DevSkim/Checkov review threads, and independent human review remain blockers. No source-code fix was attempted in this follow-up.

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


## Exact-head verification — 2026-12-23 — `0fc1bf27315384ee6d6fbffbbcde51f5feb2b3a7`

- CI run [51406411036](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411036): **PASS**. Release build reported 0 warnings / 0 errors; NUnit discovered and passed 44/44; repository invariant verification, asset catalog validation, real Kestrel/WebSocket smoke, and Policy Gate all passed. Smoke output ended with “all checks passed”; the extracted log section did not reproduce the earlier unexpected-connection-error line, but this is not a lifecycle root-cause analysis.
- Unity run [51406411113](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411113): **PASS** for EditMode 22/22 and PlayMode 1/1, with 0 failed and 0 skipped tests. Android ARM64 IL2CPP APK and iOS Xcode export jobs were **SKIPPED / NOT RUN** because dispatch inputs were not selected. No physical-device evidence.
- Security and analysis workflow conclusions: Security [51406411056](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411056), OSV [51406412789](https://github.com/live-egypt/ArenaStrike/actions/runs/51406412789), Bearer [51406411038](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411038), OSSAR [51406411234](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411234), Syft [51406411110](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411110), PSScriptAnalyzer [51406410985](https://github.com/live-egypt/ArenaStrike/actions/runs/51406410985), Hadolint [51406411015](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411015), DevSkim [51406411085](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411085), and Defender [51406411057](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411057): workflow conclusions **PASS**. This is not equivalent to a clean code-scanning result.
- Codacy [51406411121](https://github.com/live-egypt/ArenaStrike/actions/runs/51406411121): workflow **PASS**, scan **NOT CLEAN / PARTIAL**. Job log reports 20 findings and 2 errors: Checkov 6 (five empty `workflow_dispatch` input findings plus one top-level permissions finding), Lizard 11 across 8 files (cyclomatic complexity), Prospector 2, ShellCheck 1. Semgrep reports one analysis error and one partially analyzed file; seven files are excluded by `.semgrepignore`. PMD7 reports one analysis error. ShellCheck runtime is 0.9.0 while the scanner log says 0.11.0 is required. Several tools were initially unavailable and installed dynamically; reproducibility remains unproven. No findings or tools were suppressed.
- Review inventory: 48 changed paths in PR #75. The review API currently shows GitHub Advanced Security automated comments, not an independent human specialist approval. Open discussion includes secret-expression lines, loopback URL literals in negative policy tests, and Checkov's complaint about the manual platform-build inputs. Secret expressions are not evidence of secret-value disclosure; do not remove required secret injection or weaken test coverage merely to silence scanners.
- Agent availability: five managed CodeAgent agents are listed, but there are still no sessions. The connector requires an existing session ID and exposes no session-creation action here. Wallet remains USD 0.50; no agent was started and no credits were spent. This checkpoint is an AI-led inspection, not independent agent execution or human review.
- PR #75 remains **Draft / open / not merged**. Android/iOS export, physical-device testing, network impairment/load/soak, cross-runtime deterministic replay, mobile performance/thermal/battery evidence, and independent Unity/mobile + security review remain outstanding. No main update, merge, release, deployment, infrastructure change, secret rotation, or branch deletion was performed.


### 2026-12-23 — PR #75 exact-head validation (390e396752e4098bc10e7f18d5bae0c381019d66)

- PASS: CI 51414497162: .NET Release 0 warnings/errors, NUnit 44/44, repository verifier, real WebSocket smoke and Policy Gate. Smoke asserts pre-join isolation, disconnect-before-join cleanup, duplicate hello idempotency, snapshot/pong, name rejection and rate limit.
- PASS: Unity 51414497231: EditMode 22/22, PlayMode 1/1; 0 failed/skipped. Unity CLI license activation fell back to Licensing Client before tests ran successfully.
- NOT RUN: Android ARM64 IL2CPP APK and iOS Xcode export were skipped because dispatch inputs were not selected. Physical devices not tested.
- PASS at workflow level: Security 51414497165, OSV 51414497820, Bearer 51414497106, OSSAR 51414497118, Defender 51414497119, Syft 51414497243, PSScriptAnalyzer 51414497333, Hadolint 51414497253 and DevSkim 51414497112.
- NOT CLEAN / PARTIAL: Codacy 51414497193: 20 findings, 2 errors. Checkov 6, Lizard 11 across 8 files, Prospector 2, ShellCheck 1; Semgrep 0 findings but one partial file and 7 ignored files; PMD7 1 analysis error. ShellCheck 0.9.0 is below scanner stated 0.11.0. Several tools installed dynamically after initial missing-tool/spawn errors.
- BLOCKED: CodeRabbit says Draft PR not reviewed; CODEOWNERS does not provide independent reviewer coverage. CodeAgent has five managed agents but zero sessions and no session-create action in connector. Wallet USD 0.50 untouched.
- Open review disposition: secret references are GitHub Secrets, not proof of leaked values; localhost references in ClientBootstrap and tests need contextual review; Checkov flags manual platform selectors and top-level permissions. Do not suppress alerts or weaken tests. Consider separating platform workflows to remove workflow inputs only after design review.
- Keep PR #75 Draft. Remaining release gates: Android/iOS export, physical devices, deterministic cross-runtime replay, adversarial WebSocket protocol tests, network impairment/load/soak, mobile performance/thermal/battery, Codacy finding/error disposition and reproducibility, independent human Unity/mobile and security review.


## Exact-head verification — 2026-12-23 — 390e396752e4098bc10e7f18d5bae0c381019d66

- CI run https://github.com/live-egypt/ArenaStrike/actions/runs/51414497162: PASS. Release build 0 warnings / 0 errors, NUnit 44/44, repository verification, real Kestrel/WebSocket smoke and Policy Gate passed. Smoke assertions include unjoined socket receives no snapshots, pending-join disconnect leaves no ghost player, repeated hello creates exactly one player, snapshot, pong, invalid-name rejection and rate-limit enforcement. A Node.js 20 deprecation warning remains in runner logs; it did not fail this run.
- Unity run https://github.com/live-egypt/ArenaStrike/actions/runs/51414497231: PASS for EditMode 22/22 and PlayMode 1/1 (0 failed, 0 skipped). Unity CLI license activation initially failed and fell back to the Unity Licensing Client; tests then completed successfully. Android ARM64 IL2CPP APK and iOS Xcode export jobs were SKIPPED / NOT RUN because workflow_dispatch inputs were not selected. No device evidence.
- Security workflow conclusions: Security 51414497165, OSV 51414497820, Bearer 51414497106, OSSAR 51414497118, Defender 51414497119, Syft 51414497243, PSScriptAnalyzer 51414497333, Hadolint 51414497253 and DevSkim 51414497112: PASS at workflow level. This is not proof of zero findings across all scanners.
- Codacy 51414497193: workflow PASS, scan NOT CLEAN / PARTIAL. Exact log reports 20 issues and 2 errors: Checkov 6 (five workflow_dispatch input policy findings and one top-level permissions finding), Lizard 11 across 8 files, Prospector 2, ShellCheck 1. Semgrep analyzed 83 files, ran 109 rules and found 0 findings, but one file was only partially analyzed and 7 files were skipped by .semgrepignore. PMD7 reports 1 analysis error. ShellCheck v0.9.0 is marked outdated; scanner says v0.11.0 is required. Several tools were dynamically installed after initial missing-tool/spawn errors, so repeatability needs attention. Do not suppress findings or weaken checks.
- Automated review comments were re-read. DevSkim flagged GitHub secret references UNITY_EMAIL / UNITY_PASSWORD in the Unity workflow; these references are not evidence that secret values leaked. It also flagged the intentional default ws://localhost:8080/ws in ClientBootstrap and loopback URL literals in URL policy tests. Do not remove required Unity secret injection or weaken loopback tests to silence scanners. The default mobile offline-trial routing deserves product review before changing because the production server URL is not specified here. Checkov flags the two boolean workflow_dispatch inputs used to select optional Android/iOS exports; consider separate no-input dispatch workflows only after assessing duplication, trigger safety and maintenance. The top-level permissions alert needs exact source location and policy context before remediation.
- CodeRabbit explicitly states this Draft PR was not reviewed. Existing inline comments are from GitHub Advanced Security automation; there is no independent human specialist approval.
- CodeAgent still lists five managed agents but zero sessions; the connector needs an existing session ID and cannot create one here. Wallet USD 0.50 unchanged; no agent task or credit spend. This is AI-led review only.
- PR #75 remains Draft / open / not merged, 48 changed files / 143 commits. Platform exports, physical-device validation, deterministic .NET/Unity replay hashes, WebSocket fragmentation/invalid UTF-8/oversize/slow-reader/reconnect integration cases, latency/jitter/loss/load/soak, mobile CPU/GPU/GC/memory/thermal/battery, Codacy remediation/reproducibility and independent human Unity/mobile + security review remain open. No merge, main update, release, deployment, infrastructure change, secret rotation or branch deletion.

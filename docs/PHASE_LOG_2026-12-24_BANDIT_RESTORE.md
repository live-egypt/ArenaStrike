# Phase Log — Restore required Bandit workflow — 2026-12-24

## Objective

Restore the Bandit security scan required by the active main-branch ruleset after PR #75 removed its workflow configuration. The fix is isolated to the integration branch and does not weaken the ruleset.

## Evidence before change

- Repository: `live-egypt/ArenaStrike`
- Main SHA: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`
- PR #75 branch: `integration/phase1-2-unity-ci-convergence-20261222`
- Head before change: `99e4af737020329e36cbfbeadbbab0c016cce072`
- Active ruleset: `Protect main`, ID `29515733`.
- Required status contexts include `bandit`, `Codacy Security Scan`, `DevSkim`, `Policy Gate`, `Run hadolint scanning`, `build-test-verify-smoke`, `gitleaks`, and `scan-pr / osv-scan`.
- Ruleset requires one approving review, CODEOWNER review, last-push approval and review-thread resolution.
- `.github/CODEOWNERS` currently assigns ownership to `@live-egypt` only.
- GHAS check-run on PR #75 reported Bandit as neutral because `.github/workflows/bandit.yml` was absent from the PR branch.

## Change

Added `.github/workflows/bandit.yml` on the PR #75 integration branch:

- Pinned Bandit to `bandit[sarif]==1.9.4`.
- Scans the three repository Python tooling scripts under `tools/`.
- Produces and validates SARIF 2.1.0.
- Uploads SARIF using pinned `github/codeql-action/upload-sarif` v4.39.6.
- Uses pinned `actions/checkout` v4.2.2.
- Grants `security-events: write` only to the Bandit job.
- Has a zero-input manual dispatch trigger, plus pull_request/push to main and weekly schedule.
- Does not use `--exit-zero`; findings must fail the job rather than be hidden.

## Risks and limitations

- Bandit 1.9.4 is version-pinned; transitive Python packages are not yet hash-locked. Reproducibility of the full Python toolchain remains a follow-up.
- The CodeQL/Defender configuration-parity warning may remain and requires separate investigation.
- Other workflow_dispatch inputs in APIsec, 42Crunch, DXF verification and GHCR publishing remain unresolved. Their current inputs have authorization/target-selection semantics; do not remove them until reviewed alternatives (e.g. repository variables, fixed allowlists and protected GitHub Environments) are in place.
- Codacy still reports 20 findings and 2 scanner errors; DevSkim and Checkov GHAS findings remain open.
- No local runner was available in this session. The new workflow's first GitHub Actions run is the validation gate.

## Verification

- Source change committed to the PR #75 integration branch only.
- Bandit workflow CI: **PENDING / NOT YET RUN** at the time of this log.
- No changes to main, rulesets, CODEOWNERS, secrets, infrastructure or release configuration.
- No merge, deployment or branch cleanup.

## Acceptance criteria

- The `bandit` check context executes the pinned Bandit 1.9.4 scan on the exact new PR head.
- SARIF report is generated, structurally validated and uploaded.
- Any Bandit findings are fixed or dispositioned with evidence; no blanket suppression or `--exit-zero`.
- The workflow satisfies zizmor, YAML lint and repository policy checks.
- Independent security review is still required before PR #75 can leave Draft.


## Follow-up verification — exact head `accce478ce4fe152956b43b4528324d182c2c137` — 2026-12-23 UTC

- **PASS — Bandit:** [run 51451007681](https://github.com/live-egypt/ArenaStrike/actions/runs/51451007681). Bandit 1.9.4 installed; `tools/` scan exited 0; SARIF 2.1.0 was generated, validated and uploaded. The required lowercase `bandit` job context is a real successful run. The uppercase GHAS Bandit comparison remains neutral due missing configuration parity for `defender-for-devops.yml:MSDO` and `ossar.yml:OSSAR-Scan`, not because the Bandit job failed.
- **PASS — CI:** run 51451007685; Release build 0 warnings/errors; NUnit 44/44; repository verifier, asset catalog, real Kestrel/WebSocket smoke and Policy Gate pass.
- **PASS — Unity Editor:** run 51451007789; EditMode 22/22, PlayMode 1/1, failed=0, skipped=0. Android ARM64 APK and iOS Xcode export jobs skipped.
- **PASS at workflow/job level:** Security 51451007808, OSV 51451008438, OSSAR 51451007645, Defender 51451007601, DevSkim workflow 51451007816, Bearer 51451007848, Hadolint 51451007679, Syft 51451007730 and PSScriptAnalyzer 51451007677.
- **NOT CLEAN / PARTIAL — Codacy:** run 51451007780 / job 158992162763. 20 issues and 2 errors: Checkov 6 (5 workflow_dispatch inputs + 1 top-level permissions), Lizard 11 across 8 files, Prospector 2, ShellCheck 1. Semgrep 0 findings but 1 error; one file partially analyzed and 7 skipped by `.semgrepignore`. PMD7 0 findings but 1 error. ShellCheck 0.9.0 is outdated; 0.11.0 is required. Initial dynamic tool startup errors occurred for Lizard, Checkov and PMD before Codacy installed them. Do not suppress these results.
- **FAIL — GHAS code scanning:** Checkov 1 error + 1 warning (2 annotations); DevSkim 3 errors + 8 notes (11 annotations). **NEUTRAL** code-scanning comparison: Bandit because Defender and OSSAR workflow configurations do not match main. The actual required lowercase Bandit job passed.
- The active `Protect main` ruleset (ID 29515733) requires one approving review, CODEOWNER review, last-push approval and resolved review threads. `.github/CODEOWNERS` assigns all paths to `@live-egypt` only; no independent human reviewer is recorded.
- PR #75 remains open / Draft, 51 files / 152 commits. Main remains `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`. No merge, main update, ruleset change, deployment, infrastructure change, secret rotation or release action.

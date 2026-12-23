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

# Phase Log — CodeQL Configuration Correction — 2026-12-12

## Goal
Avoid conflicting GitHub CodeQL configurations while retaining dependency-change review.

## Baseline
- Repository: `live-egypt/ArenaStrike`
- Base snapshot: `main` at `1bdac6542387a5df409d60fdf8870ada26c4728f`
- Review branch: `ci/codeql-dependency-review-20261212`
- Pull request: #24 (draft; not merged)
- PR head before this change: `9cc6fc555a9771c89ef58b237adfd7d9983d27d1`

## Evidence
- CodeQL run [48915975577](https://github.com/live-egypt/ArenaStrike/actions/runs/48915975577): checkout, setup-dotnet, CodeQL init, C# solution build, analysis, SARIF export and upload completed. GitHub then rejected processing with: `CodeQL analyses from advanced configurations cannot be processed when the default setup is enabled`.
- Dependency Review run [48915975576](https://github.com/live-egypt/ArenaStrike/actions/runs/48915975576): PASS.
- This is a repository configuration conflict, not a C# compilation or CodeQL query failure.

## Change
- Remove the new advanced CodeQL workflow from PR #24.
- Retain the repository's already-enabled CodeQL default setup.
- Retain the separate Dependency Review workflow.
- Document the observed failure and decision in this log, `docs/INTEGRATIONS.md`, and `docs/IMPROVEMENT_ROADMAP.md`.

## Safety boundaries
- No repository Security setting was changed.
- No scanner was suppressed.
- No CodeQL finding was marked fixed or cleared.
- `main` was not modified; PR #24 remains a draft review unit.
- No merge, release, deployment, or secret change was performed.

## Acceptance
- [ ] PR branch contains no conflicting advanced CodeQL workflow.
- [ ] Dependency Review remains enabled and its check passes on the updated head.
- [ ] Repository default CodeQL configuration remains active and produces current results.
- [ ] Human review and required CI complete before any merge.

## Next
Inspect the active default CodeQL scan and triage any alerts. Keep advanced setup blocked unless the repository administrator explicitly chooses to switch modes.

# Phase Log — Workflow Cleanup — 2026-12-12

## Goal
Remove repository automation that is demonstrably unused, duplicative, or unnecessarily write-capable while preserving project-relevant build, test, mobile, supply-chain, and security coverage.

## Baseline
- Repository: `live-egypt/ArenaStrike`
- Base branch: `main`
- Base SHA: `13cbf504053e7c5d2de49518d9ff75bf9f78ff5c`
- Work branch: `maintenance/remove-unused-workflows-20261212`
- Open review PRs observed before this work: #3, #19, #20, #21. None was modified.

## Scope and changes
Removed only these workflow files on the review branch:
- `.github/workflows/crda.yml` — reusable workflow with no in-repository caller.
- `.github/workflows/debricked.yml` — manual starter-template scanner overlapping existing Dependabot and OSV-Scanner dependency coverage; no execution evidence found in the inspected run set.
- `.github/workflows/frogbot-scan-and-fix.yml` — automated dependency-fix PR workflow with `contents: write` and `pull-requests: write`, duplicating Dependabot's role. Latest observed main-head run 48883830996 concluded `failure`.

Documentation updated:
- `docs/INTEGRATIONS.md` — recorded removal rationale, retained tools, parked API scans and limitations.
- `docs/IMPROVEMENT_ROADMAP.md` — recorded the cleanup and acceptance gates.
- This phase log records the evidence and remaining work.

## Retained tools and rationale
- Main .NET CI, Gitleaks/zizmor, Unity mobile workflow, SBOM, OSV-Scanner and Scorecard remain.
- Hadolint targets the server Dockerfile.
- Bandit and PSScriptAnalyzer target repository Python and PowerShell helper scripts.
- MobSF/Appknox remain for mobile security paths.
- DXF/ACIS remains because ADR-014 explicitly permits this isolated manual verifier; PR #3 and its CAD decision were not changed.
- APIsec, 42Crunch and EthicalCheck remain parked until a real approved API contract/test target and account configuration are evidenced.
- Other SAST tools remain until scanner coverage and findings are compared; this pass does not claim they are redundant or safe to remove.

## Risk assessment
- Removing CRDA has no observed caller to break.
- Removing Debricked drops an additional manual SCA option; Dependabot and OSV-Scanner remain. The exact OSV run 48915975744 failed during runner setup because its reusable workflow referenced deprecated `actions/upload-artifact` v3; the scanner did not start. This change upgrades the reusable workflow reference to v2.7.1.
- Removing Frogbot removes automated write-capable fix PR creation. Dependabot remains the dependency update mechanism; no security findings are auto-fixed by this cleanup.
- No repository secrets, external vendor accounts, ChatGPT app connections, infrastructure, deployment settings or production services were changed.

## Verification
- Repository inventory: PASS — 26 workflow files enumerated from the main tree.
- Branch creation from the recorded main SHA: PASS.
- Three workflow deletions committed to the work branch: PASS.
- OSV workflow upgraded to v2.7.1 and obsolete `--skip-git` flag removed: PASS (source change committed; final scan pending).
- OSV reusable workflow upgraded from v1.7.1 to v2.7.1 (release commit pinned by SHA): PASS.
- Documentation updates: PASS.
- YAML parsing: NOT RUN.
- OSV runner setup on v2.7.1: PASS (run 48949460195).
- OSV scan execution after removing obsolete CLI flag: PENDING.
- .NET build/tests and repository smoke: NOT RUN on the cleanup head yet.
- Exact-head GitHub Actions: PENDING PR creation / CI.
- Specialist review: NOT RUN.

## Acceptance criteria
1. Diff contains the three intended workflow deletions, the OSV reusable-workflow update, and the documented evidence files.
2. YAML and repository invariant checks pass.
3. Exact-head .NET CI, security baseline and smoke checks pass.
4. No required branch-protection check or documented security control is removed.
5. Human review approves the PR before any merge.

## Next step
Inspect the exact PR diff and run CI on its head. Confirm the updated OSV reusable workflow reaches the scanner and uploads its result; do not hide or waive any findings.

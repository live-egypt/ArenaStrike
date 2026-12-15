# ArenaStrike phase log — workflow supply-chain remediation candidate — 2026-12-15

## Objective
Apply a small, reviewable remediation to the exact-head zizmor and OSV workflow failures without changing game runtime code, dependencies, architecture or infrastructure.

## Baseline
- Repository: `live-egypt/ArenaStrike`
- Base branch SHA: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`
- Working branch: `security/workflow-supply-chain-hardening-20261215`
- Related control PR: #32; related overlap PRs #25 and #49 remain open/draft.
- Reproduced PR #32 failures: Security run `49624359347` / zizmor job `152827959086`; OSV run `49624360371` / job `152827964753`.

## Root-cause evidence
- zizmor reports unpinned actions in `.github/workflows/securitycodescan.yml` and `.github/workflows/unity-license.yml`, plus `artipacked` because Unity checkout leaves credentials persisted.
- OSV fails at job setup because the reusable workflow resolved from v1.7.1 uses deprecated upload-artifact v3 commit `a8a3f3ad30e3422c9c7b888a15615d19a852ae32`. The scanner never starts.

## Changes
1. `.github/workflows/securitycodescan.yml`
   - Pin checkout to `11bd71901bbe5b1630ceea73d27597364c9af683` (v4.2.2).
   - Pin microsoft/setup-msbuild to `6fb02220983dee41ce7ae257b6f4d8f9bf5ed4ce` (v2.0.0).
   - Pin github/codeql-action/upload-sarif to `536ab0cf61cdc964bbc218ac93b5274e7c297b2c` (v4 tag).
   - Set checkout `persist-credentials: false`, explicit `windows-2025`, and least-privilege job permissions.
2. `.github/workflows/unity-license.yml`
   - Pin checkout `11bd71901bbe5b1630ceea73d27597364c9af683`, setup-dotnet `67a3573c9a986a3f9c594539f4ab511d57bb3ce9`, Buildalon unity-setup `97f4caae8042388e32a2d8978d52d02d7eecd87a`, activate-unity-license `3c5417a3e9d1bf1b1369e6b7c9288bb0f39fce5e`, and unity-action `d78a5421be94dc48e672d3b5b753aa70a5d2a351`.
   - Set checkout `persist-credentials: false`, runner `ubuntu-24.04`, and use canonical `UNITY_EMAIL` / `UNITY_PASSWORD` secret names.
3. `.github/workflows/osv-scanner.yml`
   - Replace v1.7.1 reusable workflow ref with verified v2.7.1 commit `32d3cd482bdadfb38b186c0ad1b031902d55d932`.
   - Use scoped permissions, explicit `ubuntu-24.04`, and remove obsolete `--skip-git` arguments.
4. Update `docs/IMPROVEMENT_ROADMAP.md` and add this phase log.

## Validation status
- Upstream immutable refs: PASS — tags/ref objects were resolved through GitHub API before pinning.
- File updates: PASS — all three workflow files and the roadmap were written to the dedicated branch.
- YAML parser: NOT RUN in this session; must be verified by CI.
- zizmor: NOT RUN on this candidate; exact-head CI pending.
- OSV scanner: NOT RUN on this candidate; exact-head CI pending.
- .NET CI: NOT RUN on this candidate; no runtime source changed, but required CI remains mandatory.
- Unity Editor / Android / iOS: NOT RUN. Actual Unity secret presence and license validity remain external owner-side gates.

## Risks and limitations
- This change addresses the directly reproduced unpinned-action and checkout-credential findings in two workflows, not all repository-wide zizmor findings.
- The OSV v2.7.1 reusable workflow must execute successfully on this exact candidate before the setup failure can be considered resolved. A successful scanner run still requires review of findings.
- The Buildalon workflow now expects canonical `UNITY_EMAIL`; the repository owner must ensure the secret is configured securely. Secret values were not read or changed.
- PR #25 and #49 contain overlapping broader changes. This branch intentionally isolates the three workflow files and does not merge or cherry-pick their unrelated changes.
- No qualified human security or Unity specialist review is recorded.

## Next gate
Create a draft PR, inspect its diff, run exact-head CI, inspect zizmor/OSV logs and resolve all remaining findings without suppression. Keep the PR draft until qualified review and required CI pass.

## Explicitly not performed
No merge, main update, branch deletion, force-push, history rewrite, secret read/write/rotation, dependency addition, infrastructure change, release, publication or deployment.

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


## Exact-head CI recheck — PR #50 — 2026-12-15 19:19 UTC

Tested head: `b0dee468f384dac7519a2615781df1a0c7e8d8ad`.

- **PASS:** CI run `49625462530` — Policy Gate and build-test-verify-smoke both completed successfully.
- **PASS:** OSV-Scanner run `49625463173` — `scan-pr / osv-scan` completed successfully; scheduled job correctly skipped for a pull request. This confirms the deprecated artifact-v3 setup failure is resolved on this tested head. Vulnerability findings, if any, still require normal triage; a green workflow is not a zero-risk claim.
- **PASS:** Codacy `49625462272`, Hadolint `49625462147`, Bandit `49625462214`, DevSkim `49625462480`, PSScriptAnalyzer `49625462063`, OSSAR `49625462860`, Bearer `49625462014`, Anchore Syft `49625462270`, MobSF `49625462238`.
- **PASS:** Gitleaks job in Security run `49625462169`.
- **FAIL:** zizmor job `152831896723` in Security run `49625462169`: 138 findings (89 suppressed, 27 unsafe fixes, 25 medium, 24 high). The three files changed by this PR no longer appear in the reproduced unpinned-action/artipacked findings. Remaining findings include unpinned actions and checkout credential persistence in other workflows, three Unity Library cache-poisoning findings, an insecure `workflow_run` trigger in `appknox.yml`, and excessive permissions in `defender-for-devops.yml`. Do not suppress or waive these findings.
- **IN PROGRESS at snapshot:** Microsoft Defender for DevOps run `49625462345`; no final result claimed.

### Interpretation
The OSV remediation is verified on this tested head. The targeted action pins and checkout change are applied, but repository-wide zizmor remains failing because findings exist in other workflows and include security design issues beyond simple pinning. PR #50 remains DRAFT / not merge-ready. The above results apply only to `b0dee468f384dc...`; any later commit requires fresh exact-head CI.


## Follow-up — Unity cache poisoning and checkout credentials — 2026-12-15

The first zizmor run on PR #50 exposed three additional `cache-poisoning` findings in `.github/workflows/arenastrike-unity-mobile.yml`, plus `artipacked` findings on its three checkout steps. This is a security issue, not a style warning.

- Replaced all three `actions/cache@...` invocations with the matching pinned `actions/cache/restore@...` action. This workflow now restores the Unity Library cache but does not save runtime-generated cache contents from a pull request or build job.
- Removed restore-prefix fallback keys to keep cache selection deterministic.
- Set `persist-credentials: false` on all three checkout steps.
- This follows the already-inspected PR #25 candidate implementation pattern, but the new PR #50 exact-head CI must independently validate it.

Validation for this follow-up commit: file update PASS; exact-head CI NOT YET VERIFIED. It does not resolve remaining unpinned actions, dangerous `workflow_run`, or excessive permissions in other workflows.


## Exact-head revalidation and bounded Defender hardening — 2026-12-16

Latest tested PR head before this follow-up: `7f99ec97ffbf0489d164f96598fc89aa818860a1`.

- **PASS:** .NET CI run `49625833552`.
- **PASS:** OSV-Scanner `49625833488`; PSScriptAnalyzer `49625833082`; MobSF `49625833548`; Bearer `49625832932`; Microsoft Defender `49625832883`; DevSkim `49625832857`; OSSAR `49625832908`; Syft `49625832771`; Bandit `49625832850`; Hadolint `49625832885`; Codacy `49625832839`.
- **FAIL:** Security run `49625832787`, zizmor job `152833242606`: 132 findings (89 suppressed, 21 unsafe fixes, 22 medium, 21 high). Confirmed findings include an insecure `workflow_run` trigger in `.github/workflows/appknox.yml`, broad job permissions and an unpinned checkout in `.github/workflows/defender-for-devops.yml`, plus unpinned actions and persisted checkout credentials in other workflows. No finding was suppressed or waived.
- **FAIL / BLOCKED:** Unity Mobile Build run `49625833534`: `tools/build-core-dll.sh` PASS (0 warnings/errors), but activation-secret validation failed before Unity Editor tests. Presence checks reported `UNITY_LICENSE=false`, `UNITY_EMAIL=false`, `UNITY_PASSWORD=true`. EditMode/PlayMode tests were skipped; Android and iOS jobs were skipped. Secret values were not read or logged.
- **PASS:** DevSkim scanner run `49625832857` despite a code-scanning review annotation on the GitHub Actions secret reference `secrets.UNITY_PASSWORD`; the alert's detailed evidence still needs independent review. No secret value appears in the workflow source.

### Change made after that tested head

- Updated `.github/workflows/defender-for-devops.yml` on this PR branch: explicitly scoped job permissions to `contents: read`, `security-events: write`, and `actions: read`; disabled checkout credential persistence; replaced the floating `windows-latest` runner with `windows-2025`.
- Commit: `0ec5d87688aacf23ae012a34a6c05fb3e85224de`.
- This is a narrow remediation only. The remaining third-party action references in that workflow still require immutable SHA verification, and exact-head CI for this new commit has not run yet.

PR #50 remains DRAFT / OPEN. Do not merge. The Appknox `workflow_run` design is not changed because replacing it safely requires preserving artifact provenance and a trusted trigger design; do not merely swap triggers and break the scan. No merge, main update, secret modification, release or deployment was performed.

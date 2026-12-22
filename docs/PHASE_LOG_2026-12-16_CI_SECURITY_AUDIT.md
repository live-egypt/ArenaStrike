# Phase Log — CI/Security Audit & Workflow Consolidation

## Objective
Classify the exact-head failures on PR #53 (`dae3fdbd7a4a6ef4018acfe0809cd01981bbba0a`), identify root causes for the Security and Unity Mobile Build failures, and unblock the Security gate without duplicating or discarding existing open work.

## Repository State
- Repository: live-egypt/ArenaStrike
- Audited PR head: `fix/core-spawn-no-safe-cell-20261216` @ `dae3fdbd7a4a6ef4018acfe0809cd01981bbba0a` (PR #53, base `vibe/spawn-boundary-a5d174`)
- Base `main` @ `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`
- Consolidation branch: `vibe/ci-zizmor-consolidation-0b70ac` (merge-result of `main` + PR #50 head `be6e65c` + PR #25 head `6b3b8e3`)

## Findings (exact-head, PR #53 @ dae3fdb)

| Check | Status | Evidence |
| --- | --- | --- |
| Policy Gate | PASS | Run 49788020071, job 153388074783 |
| build-test-verify-smoke (build, NUnit, verifier, Kestrel smoke) | PASS | Run 49788020071, job 153388075407 |
| Repository Verifier (local, same tree) | PASS | `python3 tools/verify-repo.py` → VERIFY PASSED |
| Local dotnet build/test | BLOCKED | NuGet restore 403 via sandbox proxy; CI evidence above stands |
| gitleaks | PASS | Run 49788020113, job 153388074976 |
| zizmor | FAIL | Run 49788020113, job 153388074973, exit 14: 28 `unpinned-uses`, 3 `cache-poisoning` (arenastrike-unity-mobile.yml:34/93/143), 1 `dangerous-triggers` (appknox.yml:4); plus 26 `artipacked` and 3 `excessive-permissions` warnings |
| Unity EditMode/PlayMode | BLOCKED | Run 49788020028, job 153388074784: secret preflight fails — `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` absent from repository Actions secrets. Core DLL build step itself passed; Android/iOS jobs skipped |

PR #53 changes no workflow files; both failures are repository-wide and pre-existing relative to its scope.

## Root Cause
- Security: the zizmor policy failure set lives entirely in workflow files owned by open PRs #50 and #25. Neither PR alone yields a clean tree; only their combination does.
- Unity: owner-configured secret names are missing. This is a human repository-settings action; no code change can close it.

## Merge-Result Validation (this branch)
- Constructed `main` + PR #50 + PR #25 locally; resolved conflicts:
  - `docs/IMPROVEMENT_ROADMAP.md`: both doc sections kept, chronological order.
  - `.github/workflows/unity-license.yml`: kept PR #50's pinned runner (`ubuntu-24.04`), least-privilege permissions and canonical `UNITY_EMAIL` secret name; adopted PR #25's precise version comments and DevSkim DS117838 same-line suppression; removed a duplicated `persist-credentials` line.
  - `.github/workflows/defender-for-devops.yml`: kept PR #50's `windows-2025` runner and job permissions; adopted PR #25's full action pins (setup-dotnet v4.3.1, security-devops-action v1.12.1, upload-sarif v4.39.6).
  - Deleted on PR #25: `securitycodescan.yml`, `bandit.yml`, `crda.yml` (broken/duplicate scanners).
- **zizmor 1.33.1 (`--no-online-audits`) on the combined tree: exit 0, zero findings** (same version as CI).
- `python3 tools/verify-repo.py` on the combined tree: VERIFY PASSED.
- PyYAML parse of resolved workflows: OK.

## Scope
- Included: consolidation merge of PR #50 + PR #25 scopes, conflict resolution, this phase log, AI usage log entry.
- Excluded: any Core/Server/Unity code change; any secret creation; any PR merge (CLI merge is refused for this session); closing or rewriting PRs #25/#50.

## Security Review
No secret values were read, created, changed, or printed. Secret names only. No scanner suppression added beyond the pre-existing, documented DevSkim same-line suppression carried from PR #25.

## Specialist Review
NOT RUN — no human specialist review recorded yet. Required before merge (workflow/security-sensitive area).

## Risks
- Consolidation PR overlaps PR #25 and #50 by design; maintainers should merge this PR and then close those two as superseded (or merge them and close this one — the trees are equivalent on workflows).
- `ubuntu-latest` / moving tags remain in non-ArenaStrike-owned template workflows removed or pinned by this branch; any workflow added later must follow the pinning policy enforced by `tools/verify-repo.py` and zizmor.

## Acceptance Criteria
- [ ] Human merge of the consolidation (or equivalent) into `main`.
- [ ] Security workflow green on a post-merge exact head.
- [ ] Owner adds `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` repository secrets; Unity workflow rerun green through EditMode/PlayMode.
- [ ] PR #53 specialist review recorded.

## Final Status
PARTIAL — Security root cause fixed in a validated merge-result awaiting human merge; Unity BLOCKED on owner secrets; CI code invariants PASS.

## Next Step
Human: click merge on this PR, then close #25 and #50 as superseded; add the three Unity secrets in Settings → Secrets and variables → Actions; rerun the Unity workflow.

## Follow-up — 2026-12-16 (post-audit actions)

- checkov code-scanning finding on `defender-for-devops.yml` (top-level permissions) **resolved** by commit "ci(defender): declare explicit top-level read-only permissions": explicit `permissions: contents: read` added at workflow top level, job-level least-privilege unchanged. Evidence on head `91fa6fe1e73244b2632f53d2603328a3d270fc7a`: checkov PASS (check run 153454957757), zizmor PASS (run 49806822008), MSDO PASS (run 49806821799), Policy Gate + build-test-verify-smoke PASS (run 49806821987). The only failing check on the head is Unity EditMode/PlayMode — BLOCKED on the missing `UNITY_LICENSE` owner secret (presence checks confirm `UNITY_EMAIL` and `UNITY_PASSWORD` are configured).
- PR #20 branch reconciled with `main` per its own documented next step: merge commit `482d3a1`, no textual conflicts, strict-UTF-8/binary-rejection logic verified intact, `tools/smoke-test.py` py_compile OK, `tools/verify-repo.py` PASSED on the merged tree. Fresh exact-head CI pending on that push; its zizmor check is expected to fail until this consolidation merges.
- Documented reviews posted on PRs #49 (consolidation direction correct; needs post-#54 reconciliation) and #51 (scope superseded by this PR; recommend closing as superseded).
- Unity secret state at run 49806821761: `UNITY_LICENSE` absent, `UNITY_EMAIL` present, `UNITY_PASSWORD` present.


## Follow-up — repository-wide workflow policy coverage — 2026-12-22

- Source audit confirmed `tools/verify-repo.py` checked only `.github/workflows/arenastrike-*.yml`, while `docs/SECURITY.md` defines action pinning and explicit runner requirements for all workflows and the `zizmor` job scans the complete `.github/workflows/` directory.
- Updated the verifier to enumerate every top-level `.yml` and `.yaml` workflow and apply the same `pull_request_target`, `ubuntu-latest`, and full-40-character SHA + version-comment checks to all of them.
- Source commit: `12f7516cd094e87a916e717d30b02c2aadf63921` on PR #54 branch. This does not weaken or suppress `zizmor`; it aligns the static policy gate with the documented repository-wide policy.
- Exact-head CI, Python execution, YAML validation and Security rerun: NOT RUN at the time of this entry. A passing earlier Security scan on `b8e5c6c...` does not validate this new head.
- PR #54 remains open; no merge or ruleset bypass.


## Evidence checkpoint — 2026-12-22 — repository-wide workflow policy repair

- On PR #54 head `3a5eab3f19a97a64af2e3fe7a86242bdb70ab842`, CI run `51062467089` PASS: .NET Release build, NUnit 44/44, repository verification, asset catalog validation (35 concept records), and real Kestrel/WebSocket smoke tests (health/info, handshake, duplicate hello, disconnect cleanup, snapshots, ping/pong, invalid-name rejection and rate limit).
- The repository verifier now scans every top-level `.yml` and `.yaml` workflow. It ignores YAML comments for executable runner/trigger checks, accepts verified upstream version tag formats, and accepts explicitly documented commit-only pins where upstream version metadata is absent.
- The first broad scan exposed actual `ubuntu-latest` runners in `codacy.yml`, `devskim.yml`, and `scorecard.yml`; all three were changed to `ubuntu-24.04`. It also exposed a trailing DevSkim suppression after the version comment in `unity-license.yml`; the parser now evaluates the first comment segment rather than misclassifying the version.
- Security run `51062467141`: zizmor PASS and Gitleaks PASS. OSV run `51062467498`: PASS. OSSAR `51062467140`, Anchore `51062467119`, DevSkim `51062467123`, Hadolint `51062467115`, and Bearer `51062467300`: PASS. Microsoft Defender and Codacy were still running at the time of this entry.
- Unity run `51062467084` on the prior workflow head failed because `UNITY_LICENSE=false` while email/password were configured. The Unity workflow was then replaced on PR #54 with the Buildalon Unity Personal activation pipeline already used by PR #56, including `macos-15`/`arm64` for iOS. Current PR #54 head after this change: `103165691675e1d47ea3b9d54a32915de38312a7`; no exact-head workflow run has surfaced yet, so the new activation path is NOT RUN / unverified on PR #54.
- Removed the optional EthicalCheck workflow because its pinned action repository/commit could not be independently verified in the connected GitHub context. This is BLOCKED / NOT ADMITTED, not a successful scan.
- PR #54 remains open and unmerged. No secrets were added/read, no ruleset bypass, no deployment.

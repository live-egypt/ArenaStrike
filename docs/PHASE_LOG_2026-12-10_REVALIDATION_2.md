# Phase log — repository revalidation and optional scanner cleanup — 2026-12-10

## Status
**PARTIAL** — repository was re-inspected, latest CI evidence was verified, and one unconfigured vendor workflow was removed from active CI. Core runtime code was not changed.

## Repository baseline
- Repository: `live-egypt/ArenaStrike`
- Working branch: `import/phase2-source`
- Inspected starting head: `eb0b0a126ea26ac6c54cde1653cf5a085a8c82ca`
- PR #4: OPEN / DRAFT, targets `main`, not merged.
- PR #3: OPEN, separate from PR #4.
- Main base SHA: `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`.
- PR #4 review threads: 11 total, 11 unresolved. Only an automated COMMENTED review is recorded; no qualified specialist approval is present.

## Exact-head CI evidence (head `eb0b0a126ea26ac6c54cde1653cf5a085a8c82ca`)
- **PASS** — .NET CI run [48609064620](https://github.com/live-egypt/ArenaStrike/actions/runs/48609064620): Release build, NUnit tests, repository invariant verifier, and real Kestrel/WebSocket smoke test all completed successfully.
- **PASS** — Anchore run [48609065027](https://github.com/live-egypt/ArenaStrike/actions/runs/48609065027): container image build, SPDX SBOM generation, and artifact upload succeeded. This is inventory evidence, not a vulnerability-free certification.
- **BLOCKED** — Unity Mobile run [48609064630](https://github.com/live-egypt/ArenaStrike/actions/runs/48609064630): Core DLL build succeeded; the Unity Personal secret preflight failed because `UNITY_LICENSE`, `UNITY_EMAIL`, and `UNITY_PASSWORD` were absent. EditMode/PlayMode runner and Android/iOS build jobs were skipped.
- **BLOCKED / UNKNOWN ROOT CAUSE** — Security [48609068911](https://github.com/live-egypt/ArenaStrike/actions/runs/48609068911), Hadolint [48609071748](https://github.com/live-egypt/ArenaStrike/actions/runs/48609071748), OSV-Scanner [48609074499](https://github.com/live-egypt/ArenaStrike/actions/runs/48609074499): each reported `startup_failure`; GitHub exposed zero job records. Do not infer a YAML, permission, or code defect without logs.
- **FAIL** — Contrast [48609064337](https://github.com/live-egypt/ArenaStrike/actions/runs/48609064337): scanner step failed. The workflow still used a placeholder JAR path, mutable action refs, `ubuntu-latest`, and unapproved Contrast secret dependencies.

## Change made
- Deleted `.github/workflows/contrast-scan.yml` from active workflow discovery. It was an unconfigured optional vendor template, not a valid scan of an ArenaStrike artifact.
- Updated `docs/INTEGRATIONS.md` to mark Contrast **NOT ADMITTED / NOT CONFIGURED** and list evidence/approval required before reconsideration.
- Updated `docs/IMPROVEMENT_ROADMAP.md` with exact-head CI results and the remaining failures/blockers.
- No new secret, package, runtime service, or infrastructure was added. No scan finding was dismissed. Existing required security workflows were not removed or weakened.

## Commits
- Workflow removal: `6562fbdabd93489dee109e143ba41847fffb602a`.
- Integration registry: `cff39ff26288f754351ed01777251b0124a2d597`.
- Roadmap: `a904fc01d95cb302686185fb67efee601b55eebc`.
- A final phase-log commit will be recorded after this file is created.

## Verification and limitations
- The CI evidence above is for the inspected starting head, not for the new documentation/workflow-removal commits.
- Exact-head CI for the resulting commit is **NOT RUN / NOT YET REPORTED** at phase-log creation.
- Unity tests and mobile artifacts remain **BLOCKED**.
- Security/Hadolint/OSV startup failures remain **BLOCKED** with unknown cause and no exposed job logs.
- Contrast coverage is **NOT PROVIDED**; the vendor template was removed rather than misrepresented as a valid scan.
- 11 automated DevSkim review threads remain unresolved; no specialist approval is recorded.

## Unchanged security gates
- Production ingress remains blocked pending actual trusted proxy IPs/CIDRs, exact browser origins, and an explicit native-client no-Origin policy.
- No WebSocket ingress code was changed. No test coverage is claimed for those policies.
- No changes to `ArenaStrike.Core`, `ArenaStrike.Server` runtime, Unity runtime, dependencies, secrets, or production infrastructure.

## Next action
Investigate the remaining startup failures using available GitHub check/run logs and workflow metadata; do not guess causes. Separately, implement ingress configuration only after deployment proxy/origin inputs are known and add real-Kestrel regression coverage. Keep PR #4 draft and request networking/security specialist review before closing the ingress gate.


## Additional documentation correction

- Re-inspected the active workflow directory (25 YAML workflows after removal of the Contrast template).
- Corrected two stale workflow paths in `docs/SECURITY.md`: the active security workflow is `.github/workflows/arenastrike-security.yml`, and the Unity workflow is `.github/workflows/arenastrike-unity-mobile.yml`.
- Documentation-only commit: `8a8817c520eb76ba18c465efb300595825580513`.
- This corrects references only; it does not claim the startup-failure scans have passed.

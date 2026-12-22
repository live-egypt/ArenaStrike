# Phase evidence — 2026-12-17 — Unity Editor validation (PR #56)

## Status
**Editor test gate: PASS. Overall Unity/mobile phase: OPEN.**

This record covers the exact PR head below. It does not authorize merge, release, or production deployment.

## Repository checkpoint
- Repository: `live-egypt/ArenaStrike`
- Branch: `fix/unity-personal-mobile-pipeline-20261216`
- PR: #56 (draft)
- Validated head: `32fa263e937213e29359bb356a3c9b6c85b5ed12`
- PR base: `vibe/ci-zizmor-consolidation-0b70ac`

## Scope
- Make the offline AI trial explicitly selectable in Editor/CI while preserving the existing mobile localhost fallback.
- Expose read-only state needed to assert the offline path and simulation progress.
- Strengthen the PlayMode smoke test to assert four players and advancing simulation ticks.
- Add an AudioListener to the test camera.
- Record exact-head validation evidence.

## Files changed in the implementation
- `UnityClient/Assets/Scripts/Game/ClientBootstrap.cs`
- `UnityClient/Assets/Tests/PlayMode/RuntimeSmokePlayModeTests.cs`
- `docs/AI_USAGE_LOG.md`

## Evidence and results
| Check | Result | Evidence |
|---|---|---|
| .NET CI / Policy Gate / real server smoke | PASS | Run 50084423452 |
| Security: Gitleaks + zizmor | PASS | Run 50084423450 |
| Unity Editor job | PASS | Run 50084423553 |
| EditMode | PASS, 11/11 | Artifact 17131082970 |
| PlayMode | PASS, 1/1 | Artifact 17131082970 |
| Editor log connection failures | PASS, none found | `unity-playmode.log` |
| AudioListener warning | PASS, none found | `unity-playmode.log` |
| C# compiler errors / exceptions / FAIL markers | PASS, none found | EditMode and PlayMode logs |
| Android ARM64 IL2CPP APK | SKIPPED | Workflow requires workflow_dispatch with build_android=true |
| iOS IL2CPP Xcode export | SKIPPED | Workflow requires workflow_dispatch with build_ios=true |
| Physical-device validation | NOT RUN | No device evidence in this workflow |
| Specialist Unity/mobile review | NOT RUN | No independent review record |

Artifact:
- ID: `17131082970`
- SHA-256: `d5762c3196848b8b455e95aeecc27631db027603da40be4030cba71858c092d7`

## Design and safety notes
- No new runtime dependency or service was added.
- No networking, authoritative simulation, Core rules, or server code changed in this phase.
- The test now exercises the actual offline simulation path instead of attempting localhost networking.
- CI success is necessary but does not establish mobile build readiness or release readiness.

## Open risks and blockers
1. Android APK and iOS export have not been run on this head.
2. No Android/iOS physical-device tests, performance, thermal, battery, or network-impairment tests are evidenced.
3. PR #56 remains draft and unmerged.
4. PR #54 remains subject to independent human approval; PR #56 is stacked on its branch.
5. A qualified Unity/mobile specialist review remains outstanding.

## Acceptance criteria
- [x] EditMode tests pass on the exact head.
- [x] PlayMode offline smoke test passes on the exact head.
- [x] CI, Security, and Unity Editor jobs pass on the exact head.
- [ ] Android ARM64 IL2CPP APK build and structural verification.
- [ ] iOS IL2CPP Xcode export.
- [ ] Physical-device smoke and performance validation.
- [ ] Independent Unity/mobile specialist review.
- [ ] Human review and merge approval.

## Next action
Keep PR #56 open. Run Android and iOS jobs explicitly only after checking workflow inputs and available runner/license prerequisites; then inspect the resulting artifacts before marking the mobile phase complete.

## Evidence checkpoint — 2026-12-22 — iOS runner retirement

### Finding
- Rechecked PR #56 at head `0c7ecfc534cf8deba757b5f48b6a13369e71ceff`.
- The iOS export job used `runs-on: macos-14`. GitHub retired macOS 14 hosted images on 2026-11-02; see https://github.blog/changelog/2026-10-01-github-actions-macos-14-runner-image-retirement/.
- GitHub's hosted-runner reference lists `macos-15` as a supported ARM64 runner; see https://docs.github.com/en/actions/reference/runners/github-hosted-runners.
- The pinned Buildalon Unity Setup action at `97f4caae8042388e32a2d8978d52d02d7eecd87a` declares an `architecture` input accepting `arm64`; the iOS setup step can therefore request the runner architecture explicitly.

### Change made
- Updated only the iOS job runner from `macos-14` to `macos-15`.
- Added `architecture: arm64` to the existing pinned Buildalon Unity Setup action.
- No Unity version, build target, signing, provisioning, secrets, or application code changed.

### Validation
- Source-level validation: PASS — exact runner label and Buildalon input were verified against the upstream action definition and current GitHub runner documentation.
- Workflow execution on the updated head: NOT RUN at the time of this record.
- iOS Xcode export: NOT RUN; requires manual dispatch with `build_ios=true`.
- Signed iOS archive, App Store validation, and physical-device testing: NOT RUN.

### Status and next gate
- The retired runner reference is removed from the PR #56 workflow source.
- Do not mark iOS export as PASS until the updated workflow runs and the Xcode project artifact is inspected.
- PR #56 remains draft; human Unity/iOS specialist review and merge approval remain outstanding.


## Evidence checkpoint — 2026-12-22 — exact updated head

- Validated PR #56 head: `8eee9b061518466d129d65573677dee52a6d74a3`.
- CI run `50946423079`: `build-test-verify-smoke` PASS; Policy Gate PASS. Build, NUnit, repository invariants, asset concept catalog validation, and real server/wire-protocol smoke steps all completed successfully.
- Unity run `50946423021`: Unity Editor setup and Personal activation PASS; EditMode and PlayMode test commands PASS; non-empty test suite verification PASS; artifact upload completed. The Android and iOS jobs were SKIPPED because this was not a manual dispatch with the corresponding input enabled.
- Security run `50946423116`: zizmor PASS and Gitleaks PASS.
- Android ARM64 IL2CPP APK: NOT RUN. iOS Xcode export on the updated `macos-15`/`arm64` runner: NOT RUN. No APK/Xcode artifact, physical-device, signing, performance, thermal, battery, or specialist-review evidence is claimed.
- **Correction to the earlier finding:** Unity 6000.3 documents that `AssetDatabase.CreateAsset` overwrites an asset already present at the requested path. The defect is therefore a destructive overwrite/data-loss risk, not a duplicate-name failure. Reference: https://w.swordxu.com/Unity6000.3/en/ScriptReference/AssetDatabase.CreateAsset.html
- Implemented on PR #56: generated Material and Texture outputs now live under `Assets/Generated/ArenaStrike`; existing assets are reused only when their Unity type, generator name, and `ArenaStrike.GeneratedAsset.v1` ownership label all match. Foreign assets, unlabelled lookalikes, unrecognized files, unexpected texture layouts, and paths that escape the generated namespace fail closed. Previous root-level generated files are deliberately left untouched.
- Added an explicit `AssetDatabase` ownership label (`ArenaStrike.GeneratedAsset.v1`) in addition to type and generated-name checks. Existing unlabelled assets are rejected even when their type and name happen to match. EditMode regression coverage now includes Material/Texture reuse, stable GUIDs, refusal to replace a foreign ScriptableObject, and refusal to replace an unlabelled same-type Material. Exact-head Unity execution remains pending; do not mark these tests PASS until NUnit XML confirms them.
- PR #56 remains draft and unmerged. No merge, release, signing, or deployment occurred.

### Acceptance status
- [x] Exact-head CI / Policy Gate.
- [x] Exact-head Unity EditMode / PlayMode.
- [x] Exact-head Gitleaks / zizmor.
- [ ] Android APK build and artifact inspection.
- [ ] iOS Xcode export and artifact inspection.
- [ ] Scene generator idempotency repair and regression test.
- [ ] Physical-device validation and independent Unity/mobile specialist review.
- [ ] Human review and merge approval.


## Evidence checkpoint — 2026-12-22 — generated asset regression compile failure and correction

- Exact tested head: `3fd642514eb43937354fa66d5aad7cf24dfc4d85`.
- CI run `51013605662`: PASS (Policy Gate and build-test-verify-smoke).
- Security run `51013605842`: PASS (zizmor and Gitleaks).
- Unity run `51013605652`: FAIL. Unity Editor and Personal activation completed, but EditMode aborted with compiler error `CS1012` at `Assets/Editor/SetupArenaScene.cs:372`: an invalid multi-character C# char literal was used while checking a backslash path separator. The test-result validation then failed because no NUnit XML was produced; PlayMode was skipped. This is a source defect introduced by the generated-asset path guard, not a licensing or installation problem.
- Artifact `17528365898` (SHA-256 `a7b950e8b6caf911a84bf7598c95b5c5ca981466a6ca4f2cbb93ea29fd1c9458`) was downloaded and inspected; the EditMode log identifies the compiler error.
- Corrected the C# character literal on the PR branch in commit `0293a1f6ebf27949a2174e3d8e455878b1945c79`. No test was disabled or assertion weakened.
- Exact-head rerun after this correction: PENDING. Do not mark the new asset tests PASS until EditMode and PlayMode complete and the XML results are inspected.
- Android APK and iOS Xcode export remain NOT RUN; both were skipped in run `51013605652` because no manual build input was enabled.


## Evidence checkpoint — 2026-12-22 — generated-asset EditMode failures and follow-up repair

- Exact tested head: `5af080727a772abc2ff14b75154aeca49e6d3dae`.
- CI run `51014859469`: PASS. Security run `51014859549`: PASS (zizmor and Gitleaks).
- Unity run `51014859481`: FAIL. Unity Editor and Personal activation completed. EditMode XML artifact `17527772553` (SHA-256 `650aba1c43446cdf2f58ead6ca1eee0a038748789bcef54d9fa88514958317cd`) reports 15 tests, 11 passed, 4 failed. All four failures are in `GeneratedAssetStoreTests`; PlayMode did not start because the EditMode command exited non-zero. Android and iOS jobs were skipped.
- Artifact inspection identified two categories: owned Material/Texture re-use is rejected by the persisted ownership validation; two foreign-asset tests incorrectly assert Unity object reference identity, and the base `ScriptableObject` fixture emitted Unity's 'No script asset' warning and did not preserve the assigned object name as assumed.
- Follow-up on PR #56: tests now verify persistent GUID/content/labels rather than `Assert.AreSame`, and the foreign-type fixture uses a native `Texture2D` asset with a content sentinel. `GeneratedAssetStore` now attaches ownership metadata to the reloaded main asset and validates both the ownership marker and generated-name label instead of relying on `UnityEngine.Object.name` as persistent identity.
- Test commit: `570e8e6b237d97856ac31a7d1c57ce36251d53bf`. Source commit: `d8aba433f01fa67411a5a0eac4369c952df58f83`. Follow-up label-key commits: `54bd4354bae204ae8e9382c6e502432e32b4b95d` and `739bbca6fcbf2a3437c0ad26894ab1fde03f31d7`.
- Exact-head Unity/CI/Security validation for `739bbca6fcbf2a3437c0ad26894ab1fde03f31d7`: NOT RUN; no workflow run was returned for this head at documentation time. Do not infer that the fix passes.
- No Android/iOS export, physical-device validation, signing, release, merge, or deployment is claimed.

### Updated acceptance status
- [x] Earlier exact-head .NET/Policy/Security checks at their recorded SHAs.
- [x] Artifact inspected for Unity run `51014859481`.
- [ ] Generated asset ownership/reuse EditMode tests on current head.
- [ ] PlayMode tests on current head.
- [ ] Android APK and iOS Xcode export.
- [ ] Physical-device and performance validation.
- [ ] Independent Unity specialist review and human merge approval.

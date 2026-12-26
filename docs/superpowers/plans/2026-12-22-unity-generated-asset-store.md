# Unity Generated Asset Store Ownership Fix — Implementation Plan

> **Execution:** Inline implementation on a short-lived integration candidate. Existing PR #54 and PR #56 branches remain untouched.

**Goal:** Make generated Unity assets safely reusable after AssetDatabase persistence while preserving refusal to overwrite user-owned assets.

**Architecture:** Keep the editor-only `GeneratedAssetStore` and its reserved folder/label ownership model. After creating an asset, resolve the persisted main asset from AssetDatabase, assign and verify the ownership label on that persisted object, and return the persisted typed object. Tests must use Unity object identity semantics and valid serializable asset types.

**Tech Stack:** Unity 6.3.30f1 Editor, UnityEditor.AssetDatabase, NUnit EditMode tests, GitHub Actions.

**Spec:** `docs/DECISIONS.md` ADR-002 (Core/Unity compatibility) and repository policy in `AGENTS.md`; current failure evidence is PR #56 run 51014859481 and artifact 17527772553.

## Global Constraints

- Do not modify Core simulation, Server, wire protocol, dependencies, or runtime networking.
- Do not weaken or remove assertions; preserve foreign-asset contents and GUID.
- Do not edit existing PR #54/#56 branches; this branch is a candidate based on PR #56's exact head.
- Keep the Unity workflow's EditMode and PlayMode gates intact.
- No merge, deployment, secret change, or branch deletion in this phase.

## Review Focus

1. AssetDatabase returns a persisted asset object after CreateAsset; ownership labels must be present on the reloaded main asset.
2. Material and Texture2D assets must be reused without losing GUID or serialized content.
3. Foreign assets with a different type must be rejected without mutation or replacement.
4. Unlabelled same-type assets must be rejected without mutation.
5. UnityEngine.Object equality may differ from managed wrapper reference equality; tests must assert native object identity and stable GUID rather than CLR wrapper identity.

---

### Task 1: Make EditMode regression tests precise

**Files:**
- Modify: `UnityClient/Assets/Tests/EditMode/ClientPredictionTests.cs`

- [ ] Add an assertion that the ownership label is visible from `AssetDatabase.LoadMainAssetAtPath` after creation and save.
- [ ] Keep the second `GetOrCreateAsset` call as the regression trigger; verify expected RED against the existing implementation in CI.
- [ ] Replace `Assert.AreSame` for Unity assets with Unity object equality plus GUID/content checks.
- [ ] Replace the base `ScriptableObject` fixture with a valid foreign Material asset and request it as an incompatible `Texture2D`; assert it remains unchanged.
- [ ] Run the Unity EditMode workflow on the candidate PR and preserve the XML/log artifact.

**Expected RED:** the ownership-label assertion or second retrieval fails against the existing implementation; the foreign-asset fixture no longer emits the missing-script warning.

### Task 2: Fix persisted-asset ownership assignment

**Files:**
- Modify: `UnityClient/Assets/Editor/SetupArenaScene.cs`

- [ ] After `AssetDatabase.CreateAsset`, load the persisted main asset from `assetPath`.
- [ ] Validate the persisted object is of type `T`; set `OwnershipLabel` on the persisted object, then read labels back and fail closed if the label is absent.
- [ ] Return the persisted typed object; keep rollback cleanup on any failure.
- [ ] Run Unity EditMode and PlayMode tests on the exact candidate SHA.

**Expected GREEN:** 15 EditMode tests pass, PlayMode suite is non-empty and passes, all existing foreign-asset preservation checks pass.

### Task 3: Evidence and integration review

**Files:**
- Create: `docs/PHASE_LOG_2026-12-22_UNITY_ASSET_STORE_FIX.md`

- [ ] Record baseline PR #54/#56 heads, test artifact digest, failure names, changes, exact candidate SHA, CI run IDs, remaining risks and review status.
- [ ] Re-run .NET CI, Policy Gate, Security, OSV and Unity workflows for the exact candidate SHA.
- [ ] Keep candidate PR draft until a qualified Unity reviewer and security/CI reviewer assess the full stacked diff.
- [ ] Do not merge automatically; integration requires branch protection and explicit maintainer approval.

## Acceptance

- Unity EditMode tests pass with zero failures and zero skipped tests.
- Unity PlayMode test result exists, is non-empty, and passes.
- .NET build/tests, repository verification, real WebSocket smoke, Policy Gate, zizmor, Gitleaks and OSV all pass on the candidate head.
- No user-owned asset is overwritten; GUID and contents remain unchanged in rejection tests.
- Specialist review is recorded against the exact candidate SHA before merge.


## Execution update — 2026-12-22

- The first failing Unity artifact on source head `5af080727a772abc2ff14b75154aeca49e6d3dae` recorded 11/15 EditMode passing and four failures. The follow-up source/test candidate on PR #56 head `07ee48106d78e51792bea5d9e31441bb969a8c72` recorded 14/15 passing; PlayMode was not run because EditMode returned non-zero.
- Artifact `17545804671` (SHA-256 `a70451f91f7ffb2b56aa6ebcb38380439ed4f4b8081eea3421fb59ccc4985976`) isolated the remaining failure to a test-state bug: `factoryCalled` remained true after the expected first factory invocation. The failure did not demonstrate a generator recreation.
- PR #73 implementation uses separate `OwnershipLabel` and `GeneratedNameLabelPrefix`, validates persisted metadata, migrates known v1 owned assets, and rejects foreign assets. The material test now counts factory invocations and asserts exactly one call.
- Test correction commit: `04a4d58446d9d4e47ffc541a0eab7bb5497383b4`.
- Current PR #73 exact-head CI/Unity/Security validation: NOT RUN at the time of this update. No fix is considered closed until the current head passes EditMode, PlayMode, CI and Security.

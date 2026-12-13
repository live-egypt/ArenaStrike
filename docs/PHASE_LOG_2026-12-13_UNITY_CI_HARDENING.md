# Phase Log — Unity CI Result Gate and Checkout Hardening

**Date:** 2026-12-13  
**Repository:** `live-egypt/ArenaStrike`  
**PR:** #21 — Unity Personal license activation and Editor tests  
**Branch:** `ci/unity-personal-license-activation`  
**Source head before this patch:** `544618c1b96f55130e307f81b92e5356b997f8ec`

## Goal
Make Unity Editor CI fail closed for skipped tests and reduce unnecessary exposure of the checkout token in Unity workflows.

## Changes made
1. `.github/workflows/arenastrike-unity-mobile.yml`
   - Added `persist-credentials: false` to the checkout step while retaining Git LFS.
   - Tightened the NUnit XML gate: fail if a report is missing, total tests are zero, any test fails, **or any test is skipped**.
2. `.github/workflows/unity-license.yml`
   - Added `persist-credentials: false` to checkout while retaining Git LFS.
3. `docs/IMPROVEMENT_ROADMAP.md`
   - Recorded scope, validation boundary and outstanding platform gates.

## Rationale
- The existing mobile workflow parsed the `skipped` count but did not fail when it was non-zero. That contradicted the repository's strict test acceptance policy and could permit a green workflow with skipped Unity tests.
- Neither workflow performs a later authenticated Git operation after checkout. Persisting the checkout token in local Git configuration is unnecessary; disabling persistence is the least-privilege choice.
- The patch does not weaken test assertions, suppress scanners, change Unity licensing, or touch runtime/gameplay code.

## Commits
- `fca289ec51b301407dd535cb8b97e346c4754608` — tighten skipped-test gate and disable credential persistence in the Editor test workflow.
- `1958d622d66e3db4d64393627076e5fa92e76402` — disable credential persistence in the Unity license verification workflow.
- Roadmap documentation commit is recorded separately on this same PR branch.

## Verification
- Source edit accepted by GitHub Contents API: PASS.
- Exact-head Actions run: PENDING / NOT RUN at the time of this log. Do not infer success from the earlier run.
- YAML parsing: NOT RUN on this patch.
- Unity EditMode/PlayMode after this patch: NOT RUN.
- Android ARM64 IL2CPP: NOT RUN.
- iOS Xcode export: NOT RUN.
- Physical-device, performance, thermal, battery and cross-runtime replay: NOT RUN.
- Specialist Unity/mobile security review: NOT RUN.

## Risks / limitations
- The Unity workflow's current source branch is still behind current main and PR #25 has overlapping Unity workflow changes. Reconcile the workflow strategy before merge.
- The previous Editor test PASS (run `48999876226`, tested SHA `6e60443a5f4d2fc40449ee0fe472938cc633f460`) predates this patch and is not evidence for the latest head.
- `UnityClient/ProjectSettings/ProjectSettings.asset` remains absent. Do not synthesize a placeholder; obtain a genuine Unity-authored project settings file before platform build setup.
- Secrets `UNITY_USERNAME` and `UNITY_PASSWORD` are referenced by name only. Their values were not accessed or changed.

## Acceptance criteria
1. YAML parsing and workflow security checks pass on the exact latest PR head.
2. EditMode and PlayMode produce non-empty NUnit XML with non-zero test totals, zero failures and zero skipped tests.
3. Unity Personal activation succeeds on the same exact head without exposing license material.
4. Android ARM64 IL2CPP build and iOS Xcode export are independently validated after real ProjectSettings are available.
5. Qualified Unity/mobile review and device evidence are recorded before the PR can be considered merge-ready.

## Next step
Inspect exact-head Actions for the latest PR #21 SHA. If the integration commit did not trigger the workflow, trigger the existing `Unity Editor Tests (runner-time Personal activation)` workflow manually on branch `ci/unity-personal-license-activation` and inspect both NUnit XML artifacts and the security workflow result.

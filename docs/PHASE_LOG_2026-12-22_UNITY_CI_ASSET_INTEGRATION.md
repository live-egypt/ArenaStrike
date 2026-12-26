# Phase Log — Unity CI and Generated Asset Integration

**Date:** 2026-12-22  
**Repository:** live-egypt/ArenaStrike  
**Branch:** integration/phase1-2-unity-ci-convergence-20261222  
**Base:** PR #54 head 608235297eb04524fba45f94de20efb37a3f7282  
**Scope:** integrate the verified Unity asset-store and test-assembly fixes on top of the latest CI/security branch. No main changes.

## Goal

Resolve the Unity compile failure on the updated PR #54 workflow while preserving the repository-wide CI/security corrections already on that branch.

## Changes ported

- UnityClient/Assets/Editor/SetupArenaScene.cs: idempotent generated asset store, explicit ownership/name labels, safe legacy migration, and fail-closed behavior for unowned or conflicting assets.
- UnityClient/Assets/Scripts/Game/ClientBootstrap.cs: opt-in startOfflineTrialOnAwake test hook; default remains false and the existing mobile localhost fallback remains.
- EditMode/PlayMode assembly definitions: explicit Unity Test Runner, NUnit, and Core DLL references.
- ClientPredictionTests.cs: generated Material/Texture reuse, stable GUID, ownership, foreign asset preservation and regression coverage.
- RuntimeSmokePlayModeTests.cs: offline trial PlayMode smoke test.
- UnityClient/Packages/manifest.json: pinned com.unity.test-framework 1.4.6.
- docs/DECISIONS.md: ADR-016 and ADR-017 record the Unity built-in module and test-framework decisions.
- Roadmap and AI usage log updated.

## Evidence from source baseline

PR #73 head a02099a9f6842623071e80a3a0ab33fc27378248 passed:
- CI run 51061740585.
- Security run 51061740465 (zizmor and Gitleaks).
- OSV run 51061741166.
- Unity run 51061740466: EditMode 17/17, PlayMode 1/1.
- Artifact 17548616498, SHA-256 94ed97d67ba122dd4b495275f0b4b02817ebb7648d39273361a60cfce0ee5ec7.

PR #54's updated Unity workflow successfully activated Unity Personal but failed compilation because its base test assembly definitions lacked NUnit/TestRunner/Core references. The changes above port those missing references and test package configuration.

## Verification on this integration branch

- NOT RUN: exact-head CI, Policy Gate, .NET tests, Unity EditMode/PlayMode and Security. A fresh run on this branch is required.
- NOT RUN: Android ARM64 IL2CPP APK and iOS IL2CPP/Xcode export. The workflow's platform jobs remain manual dispatch.
- NOT RUN: physical-device tests, latency/load/soak, frame time, GC, memory, thermal and battery tests.
- Codacy on PR #54 failed with a scanner runtime exception (MalformedInputException during SARIF handling); this remains an unresolved scanner failure, not a cleared finding.
- No secrets were read or added. No signing, release, deployment, infrastructure changes or merge occurred.

## Risks and boundaries

- Offline trial remains an explicit local/trial path. It must not gain authority over online server outcomes.
- Unity-generated assets are reused only when ownership and generated-name metadata match; existing unowned assets are preserved and rejected, not overwritten.
- The test framework is editor/test infrastructure only; no test framework dependency is added to Core or Server.
- The aggregate PR will be broader than either source PR. Keep it Draft until exact-head validation and independent Unity/mobile/security review are complete.

## Acceptance criteria

- [ ] Exact-head CI and Policy Gate pass.
- [ ] Exact-head Unity EditMode and PlayMode pass with non-empty results.
- [ ] Generated Material/Texture re-run tests preserve GUIDs and do not call factories twice.
- [ ] Android APK build and artifact inspection pass.
- [ ] iOS Xcode export and artifact inspection pass on macOS 15 ARM64.
- [ ] Physical-device tests and performance/thermal/battery measurements are recorded.
- [ ] Codacy scanner failure is resolved or the scanner is formally dispositioned without suppressing other security gates.
- [ ] Independent Unity/mobile and security review, CODEOWNERS approval and required human PR approval are recorded.

## Next step

Open a Draft integration PR against main to trigger fresh CI on this exact branch, inspect all logs/artifacts, then resolve remaining scanner and platform build blockers before requesting specialist review.


## Exact-head checkpoint — 2026-12-22 — PR #75

- Integration head `2da13a11e52060dff37d31a69faea3232676b28a` CI run `51066202588` PASS: .NET build, NUnit 44/44, repository verification, asset catalog and real Kestrel/WebSocket smoke; Policy Gate PASS.
- Security run `51066202869` PASS (zizmor + Gitleaks). OSV run `51066203226` PASS. OSSAR `51066202750`, Anchore Syft `51066202800`, Defender `51066203012`, DevSkim `51066202640`, Bearer `51066202804`, Hadolint `51066202623`, PSScriptAnalyzer `51066202630`: PASS.
- Codacy run `51066202586` FAIL: analyzers report no configured rules for pmd-legacy/ESLint and the CLI throws `MalformedInputException` while reading SARIF. No valid Codacy result was produced; do not treat as PASS or suppress it.
- Unity run `51066202634` is still IN PROGRESS at checkpoint time. Editor installation is running; activation, EditMode and PlayMode have not yet completed. Android/iOS jobs are not included in PR-triggered validation and remain NOT RUN.
- CODEOWNERS contains only `@live-egypt`; independent human CODEOWNERS review is unavailable until a second qualified owner is added. PR #75 remains Draft.

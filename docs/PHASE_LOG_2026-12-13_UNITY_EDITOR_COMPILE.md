# Phase log — 2026-12-13 — Unity Editor compile and test assembly repair

## Scope
Repair the actual Unity 6.3 Editor compilation failure observed in GitHub Actions on main SHA `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.

## Reproduced evidence before the change
- Unity Personal activation completed successfully in run [49111351650](https://github.com/live-egypt/ArenaStrike/actions/runs/49111351650).
- The subsequent Unity Editor initialization step failed with C# compilation errors.
- The log explicitly reported missing `NUnit`, `Test`, and `UnityTest` symbols in the EditMode/PlayMode test assemblies.
- The log also reported unresolved `ArenaStrike.Core` namespace references from the test assemblies.
- The Core source-to-DLL build itself completed with 0 warnings and 0 errors before Unity initialization.
- Therefore this was not an activation failure. Unity compilation failed after license activation.

## Changes made on `fix/unity-editor-compilation-20261213`
1. Added Unity Test Framework package `com.unity.test-framework` version `1.6.0`, matching the Unity 6000.3 package release notes.
2. Reconfigured the EditMode test assembly to reference `nunit.framework.dll`, `UnityEngine.TestRunner`, and `UnityEditor.TestRunner`.
3. Reconfigured the PlayMode test assembly to reference `nunit.framework.dll` and `UnityEngine.TestRunner`.
4. Declared `ArenaStrike.Core.dll` as an explicit precompiled reference in the client and both test assemblies.
5. Added a stable Unity PluginImporter metadata file for the generated Core DLL. The DLL remains generated and is not committed.
6. Recorded the package/reference decision in ADR-018.

## External technical basis
Unity 6000.3 documentation states that a test assembly references `nunit.framework.dll`; EditMode tests additionally reference `UnityEditor.TestRunner`, and test assemblies reference the runtime Test Runner. Unity documentation also describes explicit precompiled DLL references through `overrideReferences` and `precompiledReferences`.

## Validation status
- .NET CI and repository policy gate: pending for this PR.
- Clean Unity import: pending.
- Unity EditMode test execution: pending.
- Unity PlayMode test execution: pending.
- Android IL2CPP APK: pending.
- iOS Xcode export: pending.
- Device validation: not run.
- Human Unity specialist review: not run.

No Unity test pass is claimed by this phase log. The acceptance gate is an exact-head GitHub Actions run with non-empty EditMode and PlayMode result files, zero failures, plus successful platform build evidence where available.

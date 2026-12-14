# Phase log — Unity built-in module admission

- Date: 2026-12-14 (UTC)
- Base branch: `main`
- Base SHA: `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`
- Work branch: `docs/unity-module-admission-adr`
- Scope: documentation-only audit record for built-in Unity modules already declared on main.

## Goal and finding
The latest main commit added explicit Unity built-in Audio, IMGUI, Physics, and Particle System modules to `UnityClient/Packages/manifest.json`. The exact-head Policy Gate failed because its dependency-manifest rule requires a matching entry in `docs/DECISIONS.md`. The .NET build/test/verify/smoke job in the same CI run passed.

## Changes
- Added ADR-016 to `docs/DECISIONS.md` documenting the four existing built-in modules and the conditions for removal or future package admission.
- Appended the audit evidence and validation limitations to `docs/AI_USAGE_LOG.md`.
- Added this phase log. No runtime source, manifest, workflow, secrets, infrastructure, or deployment configuration changed.

## Validation
- PASS: Repository and main HEAD inspected through GitHub.
- PASS: Exact commit diff confirms only the four built-in Unity modules were added in the triggering manifest change.
- PASS: Official Unity 6.3 documentation identifies Test Framework as a Core package and says Core package versions are tied to the Editor version; this phase does not modify that package.
- FAIL (existing main evidence): Policy Gate in run 49111351638 rejected the earlier manifest commit because ADR-016 was absent at that time.
- PASS: In run 49111351638, job `build-test-verify-smoke` completed successfully; policy job failed independently.
- NOT RUN: New branch CI, Unity Editor tests, Android IL2CPP, iOS export, IL2CPP replay, and physical-device tests.
- NOT RUN: Independent specialist review.

## Risks and open issues
- The Unity test run on main also exposed missing NUnit/Test Framework references in the test assemblies. The exact compatible Test Framework package resolution for Editor 6000.3.30f1 has not yet been established; do not guess a package version or add it without verifying the Unity package resolution and recording a separate dependency decision.
- Unity activation preflight on main reported `UNITY_LICENSE=false`, `UNITY_EMAIL=false`, and `UNITY_PASSWORD=true`; secret values were not accessed. Editor tests and Android/iOS jobs did not start in that run.
- The separate Unity license workflow did activate successfully, but Editor initialization then failed with compiler errors for missing NUnit and ArenaStrike.Core references. This is distinct from the repository-secret preflight result and requires targeted investigation.

## Acceptance criteria
- ADR-016 is present and accurately describes only built-in modules already in the manifest.
- No claim of Unity/mobile validation is made until exact-head Unity tests and platform jobs complete.
- Any future third-party package requires its own ADR and compatibility/license review.

## Next step
Resolve the Unity Test Framework and test-assembly reference setup using the package version bundled with the exact Unity 6000.3.30f1 editor, then rerun Editor tests before Android/iOS builds. Keep the open Unity workflow PR and other PR scopes isolated.

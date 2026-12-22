---
name: unity-mobile-validation
description: Validate ArenaStrike Unity Editor, C# compatibility, Android IL2CPP, iOS export, input, assets, and physical-device behavior.
---

# Unity and mobile validation

## Trigger

Use for Unity project settings, scripts, scenes, prefabs, packages, input, UI, assets, Editor tests, platform builds, or mobile behavior.

## Mandatory constraints

- Read `AGENTS.md`, `docs/DECISIONS.md`, and the Unity sections of `docs/IMPROVEMENT_ROADMAP.md`.
- Match the exact editor version in `UnityClient/ProjectSettings/ProjectVersion.txt`; pin CI image/tool versions explicitly.
- Keep Unity APIs and presentation concerns outside ArenaStrike.Core.
- Client prediction is presentation only; server remains authoritative.
- Do not add Unity packages, editor extensions, render pipelines, or plugins without compatibility/license/security review and ADR when architectural.
- Preserve asset GUIDs and commit required `.meta` files. Never hand-invent GUIDs or ignore missing metadata.

## Validation stages (report separately)

1. Project/package manifest and editor-version consistency.
2. Editor initialization and compilation.
3. EditMode tests.
4. PlayMode tests.
5. Android IL2CPP build and APK inspection (manifest, ABI, permissions, launcher, size).
6. iOS Xcode export (distinct from signing/App Store acceptance).
7. Physical-device smoke tests.
8. Performance/thermal/battery and lifecycle tests.

One passing stage does not imply another passed. License activation does not prove compilation or platform build. An APK upload does not prove APK validity.

## Mobile-specific checks

- Multi-touch and stable fingerId tracking; interruptions, focus loss, pause/resume and reconnect.
- Orientation, safe areas, aspect ratios, accessibility and localization.
- Android API/target SDK, ABI, IL2CPP, stripping, native plugin compatibility and manifest permissions.
- iOS deployment target, architecture, signing/export configuration and native plugin compatibility.
- Test low/mid/high target devices; capture OS, device model, build type and thermal state.

## Required evidence

Record Unity editor revision, package lock/manifest, license preflight result without exposing credentials, test counts, build artifact hash/size, APK inspection output, Xcode export result, device matrix and profiler captures.

## Stop conditions

Stop if Editor version is unknown, license/toolchain is unavailable, required .meta metadata is missing or unstable, serialized references may be broken, or an open PR owns the affected Unity paths. Never claim device validation from CI-only results.

# Dependency, source and license policy

## Purpose and authority

This file is the repository's canonical register and admission policy for external source code, packages, build actions, Unity assets and other third-party material.

- The root `LICENSE` is the project's MIT license. It applies to ArenaStrike-authored material unless a file or third-party notice states otherwise.
- The root MIT license does **not** relicense Unity, .NET, Android/iOS SDKs, GitHub Actions, NuGet packages, fonts, audio, models, textures, plugins or externally sourced assets.
- A source appearing in a research list or asset catalog is a candidate, not an approved dependency or a grant of rights.
- Never import material with unknown provenance, unclear commercial rights, incompatible redistribution terms, or missing required attribution.

## Canonical dependency sources

| Area | Single source of truth | Current policy |
|---|---|---|
| .NET package feeds | `NuGet.config` | Clear inherited feeds; use nuget.org v3 only. No private/alternate feed without an ADR and security review. |
| Central NuGet versions | `Directory.Packages.props` | Define package versions here only. Avoid duplicate central-management switches or versions in individual project files. |
| Shared .NET build policy | `Directory.Build.props` | Compiler/build properties only; it must not duplicate package version ownership. |
| SDK selection | `global.json` | Pin the SDK and update only with full CI evidence. |
| Unity package declarations | `UnityClient/Packages/manifest.json` | Explicit package declarations only. Current entries are Unity built-in modules, not external third-party packages. |
| Unity package resolution | `UnityClient/Packages/packages-lock.json` | A lockfile is currently absent. Generate it with the selected Unity Editor/Package Manager and commit the real output; do not hand-author or invent resolved package versions. |
| GitHub Actions dependencies | `.github/workflows/*.yml` | Every external action must use a full 40-character commit SHA and a matching version comment. Keep permissions minimal and runners pinned. |
| Unity license verification | `.github/workflows/unity-license.yml` | Buildalon account-based Personal activation and Editor initialization check; manually dispatched or trusted-main changes only, SHA-pinned. |
| Unity tests/mobile exports | `.github/workflows/arenastrike-unity-mobile.yml` | GameCI test/build pipeline; uses the canonical `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` secrets and skips fork PRs. |

## Current observed dependency inventory

- `.NET Core`: `ArenaStrike.Core.csproj` has no NuGet package references and remains `netstandard2.0` / C# 9 for Unity compatibility.
- `.NET Server`: `ArenaStrike.Server.csproj` has no external NuGet package references; it uses the ASP.NET Core shared framework and the Core project.
- `.NET Tests`: NUnit, NUnit3TestAdapter, Microsoft.NET.Test.Sdk and NUnit.Analyzers are versioned centrally in `Directory.Packages.props`.
- NuGet source: `NuGet.config` contains only nuget.org.
- Unity: `manifest.json` currently declares built-in audio, IMGUI, physics and particle-system modules. No external Unity package registry is configured.
- Unity Core bridge: `ArenaStrike.Core.dll` is generated from the single source at `src/ArenaStrike.Core`; it must not be committed or duplicated under Unity Assets.
- Third-party asset files: the current Unity Assets tree is primarily authored C# / assembly definitions / project configuration and concept-only catalog data. The catalog's external-source entries are research candidates, not evidence that any candidate asset has been downloaded or approved.

## Unity Personal licensing — current workflow split and migration target

The canonical secret names are `UNITY_EMAIL` and `UNITY_PASSWORD` for account-based Personal activation. `UNITY_LICENSE` is a legacy GameCI-only input while the existing GameCI mobile workflow remains in place; it is not required by Buildalon's runner-time Personal activation path.

- `UNITY_EMAIL` — Unity account email, stored only as a GitHub Actions secret.
- `UNITY_PASSWORD` — Unity account password, stored only as a GitHub Actions secret.
- `UNITY_LICENSE` — legacy GameCI license-file contents, stored only as a GitHub Actions secret if that workflow is still enabled.

These values must never appear in commits, artifacts, issue/PR text, workflow output, ChatGPT messages or Unity client assets. Fork-originated pull requests must not receive these secrets. Do not print, echo, upload or expose secret values in diagnostics.

The Buildalon workflow `.github/workflows/unity-license.yml` uses `UNITY_EMAIL` (the email accepted by Buildalon's `username` input) and `UNITY_PASSWORD` for runner-time Personal activation and Editor initialization; it does not need a manually supplied `.ulf`. The current GameCI workflow `.github/workflows/arenastrike-unity-mobile.yml` still consumes `UNITY_LICENSE` plus the account credentials. These are two different activation implementations, not one unified pipeline. The preferred migration target is the already-tested Buildalon-based Unity workflow stack in PRs #30/#51, which uses account-based activation for Editor tests and manual Android/iOS exports. Keep GameCI's `UNITY_LICENSE` requirement documented as legacy until the Buildalon stack is integrated and exact-head validated; do not remove or weaken either lane prematurely. Fork-originated PRs must not receive Unity credentials. All Buildalon actions must be SHA-pinned and the runner must be `ubuntu-24.04`. Use `UNITY_EMAIL` consistently; do not reintroduce `UNITY_USERNAME` as a second secret name.

The secret names being configured does not prove that a valid license is present or that Unity tests/builds pass. Require actual successful Unity EditMode/PlayMode results and Android/iOS export artifacts before marking the Unity pipeline complete. Keep secret setup and license activation outside source control.

## Third-party asset and source admission

Before importing any external asset, source file, font, audio, model, texture, plugin, code snippet or generated derivative, record:

1. Exact asset/file name and stable project asset ID.
2. Exact download/source page URL (not only the provider home page).
3. Author/creator and original publisher.
4. Exact license name, version and the license text or archived evidence applicable on acquisition date.
5. Acquisition date, checksum (SHA-256), and any modifications/derivatives.
6. Commercial-use, attribution, redistribution, modification, sublicensing and source-disclosure obligations.
7. Whether the asset is embedded in a game build, redistributed standalone, modified, or used only as a reference.
8. Review outcome and reviewer; reject unresolved or non-commercial restrictions for a commercial distribution target.

Never infer the license from a search result, pack name, asset-store listing badge, or provider-level FAQ alone. Review the individual asset page and bundled license. Do not copy assets from games, brands, military insignia, or reference images without rights clearance.

### Candidate sources are not blanket approvals

The asset catalog may list Poly Haven, Kenney, Quaternius and Freesound as research candidates. Each individual asset still requires the checks above. In particular, Freesound licenses vary per file; non-commercial material is not suitable for a commercial release. Pack-level and legacy license terms can differ. Do not import from these sources until the exact asset's current terms are verified and its provenance record is complete.

## Security and maintenance rules

- Prefer the smallest dependency set; do not add runtime SDKs to solve a developer-tooling problem.
- Do not add a package solely because it is popular or available. Require a feature need, supported-platform evidence, maintenance review, license review, vulnerability review, size/performance measurement and an ADR for runtime dependencies.
- Pin CI actions to immutable commit SHAs. Do not use mutable tags, branches or `@main`.
- Keep package versions centralized; no floating versions or unreviewed alternate feeds.
- Use Dependabot as an update proposal source, not an automatic approval mechanism.
- Run restore/build/tests, repository invariants, security scanning and relevant Unity/device checks after dependency changes.
- Generate an SBOM for release candidates and retain license/provenance evidence with the release.
- Do not delete a dependency or asset solely because it is duplicated by name. Confirm references, build/runtime impact, license obligations and rollback before removal.

## Known gaps — do not mark closed without evidence

| Gap | Status | Required closure evidence |
|---|---|---|
| Unity package lockfile absent | OPEN | Generate via Unity Package Manager using Unity `6000.3.30f1`; commit lockfile and prove clean restore/import. |
| Third-party asset provenance | OPEN / no blanket approval | Complete per-asset provenance and license records before adding external assets. |
| Unity Personal CI | NOT VERIFIED by this audit | Exact-head successful Unity tests plus Android and iOS export artifacts. |
| Release SBOM and license bundle | NOT VERIFIED by this audit | Produce and inspect the candidate SBOM and complete license notices before release. |

This register describes repository files inspected on the maintenance branch's base commit. It is not a legal opinion or a substitute for reviewing the exact upstream license text.

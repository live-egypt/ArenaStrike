# ArenaStrike — Asset Production System

## Purpose and scope

Establish a reproducible, reviewable pipeline for original characters, outfits, footwear, headgear, equipment, props, architecture, environments, vehicles, geometry language, animation, VFX, UI, sound and music.

This is a developer/content pipeline. It is not part of the shipped game runtime and must not introduce dependencies into `ArenaStrike.Core` or `ArenaStrike.Server`.

## Current baseline

- Repository: `live-egypt/ArenaStrike`; permanent integration branch: `main`.
- Baseline commit for this refresh: `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1` (Phase 2 import PR #4 is merged).
- Unity editor pin: `6000.3.30f1` (verify against `UnityClient/ProjectSettings/ProjectVersion.txt` before each editor operation).
- The catalog contains 35 concept records across 10 categories. The catalog is metadata only; it is not evidence of finished models, audio, textures or prefabs.
- The inspected Unity asset tree did not contain FBX/OBJ/Blend/GLB models, WAV/OGG/MP3 audio, or PNG/JPG/TGA/EXR textures. Re-run the inventory before treating this as current.
- Existing world law keeps ambient city/building/vehicle/NPC content outside the deterministic 40m × 30m combat arena. Preserve this separation.

## Production principles

1. **Original identity first.** Create original silhouettes, shape language, materials, naming and iconography. External assets are references or licensed production inputs, not a reskin target.
2. **Variant system, not random recolors.** Compose variants from independently authored body silhouettes, outerwear, footwear, headgear, equipment, palettes and insignia. Apply explicit compatibility rules and stable integer seeds.
3. **Visual stats are not gameplay stats.** Design axes such as power, mobility, defense, resolve, awareness and utility are concept-direction labels only. Runtime effects remain empty. Any gameplay modifier requires a separate game-design review, balance evidence, and deterministic server/Core implementation; cosmetics never modify combat outcomes.
4. **Provenance is mandatory.** Record exact source URL, author, license identifier/version, acquisition date, modification notes and SHA-256 for every non-original asset. Keep license text alongside imported content where redistribution permits.
5. **No silent dependency growth.** Blender, Unity, CLI tools and external generators are authoring tools. Do not add Unity packages, SDKs, runtime services, serializers or networking libraries without an ADR in `docs/DECISIONS.md`.
6. **Mobile budgets are enforced early.** Set budgets per asset class for triangles, material slots, texture dimensions, bones, clips, audio sample rate/length, memory and draw calls. Final numeric budgets must be measured on representative Android/iOS devices, not guessed.

## Asset lifecycle

`BRIEF → CONCEPT → ART REVIEW → BLOCKOUT → MODEL/SCULPT → RETOPOLOGY → UV → MATERIALS → RIG/ANIMATION → EXPORT → FORMAT VALIDATION → UNITY IMPORT → OPTIMIZE → DEVICE QA → RIGHTS ACCEPTANCE → VERSIONED`

A concept image is not a model; a model file is not a Unity-ready asset; a successful import is not a mobile performance pass. Every transition must record its owner and evidence.

## Required asset record

- Stable ID and category; original brief and visual differentiators.
- Intended gameplay-camera silhouette and readability.
- Dimensions/units, pivot, orientation, scale and naming.
- Mesh topology, LOD policy, UV sets, material slots and texture channels.
- Rig/skin/clip metadata where applicable.
- Audio loudness/peak/loop/spatialization metadata where applicable.
- Provenance, license, provider/model/endpoint, prompt/reference identifiers where applicable, and checksum.
- Source file and exported file versions.
- Unity import result, memory/performance measurements and QA disposition.

## Original design seed library

`UnityClient/Assets/AssetCatalog/arenastrike.asset-catalog.json` contains 35 original concept records across 10 categories.

The variant dimensions describe a theoretical upper bound of 2,654,208 combinations before compatibility filtering. This is not a claim that all combinations are valid, unique in a legal sense, modeled, or production-ready. The validator enforces stable IDs, category values, concept-only status, design-axis ranges, empty runtime effects and combinatorial count integrity.

## Toolchain and source policy

### Primary authoring and validation

- **Blender**: original mesh, UV, material, rig and animation authoring; automate repeatable exports with the official Python API and glTF exporter. Keep editable `.blend` source and deterministic export settings.
- **Unity 6.3 / editor pin 6000.3.30f1**: import validation, prefab/scene assembly, material binding, platform texture/audio overrides, LOD and runtime profiling.
- **glTF 2.0 / GLB**: preferred interchange candidate for portable PBR assets and animation where supported. Use FBX only when a measured Unity/rig workflow requires it.
- **Khronos glTF Validator**: validate glTF 2.0 JSON/GLB structure and report issues before Unity import. Validator success does not prove visual quality, license rights, Unity compatibility or device performance.
- **fal**: connected media-generation provider for bounded concept/media tasks. Before a paid generation, inspect the recommended endpoint, exact input schema, estimated cost/credits and output format. Generated output remains concept-only until provenance, technical and human reviews pass. Do not send repository secrets or private player data.
- **Procedural generation**: useful for modular architecture, props, decals, geometric motifs and audio variations. Keep generator inputs deterministic and generated outputs reviewable.

### Candidate licensed libraries

- Poly Haven: its HDRIs, textures and 3D models are published as CC0; retain the exact asset page and current license evidence. The site's logos, page text and example renders are not covered merely by the asset license.
- Kenney: asset pages state CC0; retain the included per-pack license evidence.
- Quaternius: review the exact pack and QAL version. Current QAL permits commercial incorporation but prohibits redistributing assets as standalone assets or packs, including modified assets.
- Freesound: license varies per file (CC0, CC BY, CC BY-NC and legacy terms). Exclude non-commercial sounds from commercial builds and retain attribution where required.
- No third-party file is admitted merely because the provider or site is popular. Record per-file provenance before import.

## Unity import and runtime rules

- Import into category-owned folders under `UnityClient/Assets`; never overwrite existing assets without a reviewed diff.
- Set scale, axis conversion, normals/tangents, rig type, animation import, material remapping, texture compression and audio import settings explicitly.
- Use stable GUID-backed Unity metadata generated by the Editor; do not hand-author `.meta` files.
- Keep original high-resolution source outside runtime folders when not needed by the build; package only optimized deliverables.
- Use Addressables/AssetBundles only after a measured content-loading requirement and a new ADR. No package is admitted by this document.
- Asset metadata and presentation may be read by Unity. They must not feed client-authored damage, hit, ammunition, score, or final movement decisions.

## Agent workflow and authority

The orchestration model is manager-led. Asset Production Lead owns task order, interfaces, evidence and acceptance; specialists return bounded artifacts but cannot self-approve.

1. Art Director approves brief, silhouette and visual language.
2. Domain artist creates one bounded asset batch.
3. Technical Artist checks scale, topology, UVs, rigs, naming, LOD, material/audio budgets and export.
4. Rights & Provenance reviewer checks source, license, attribution and restrictions.
5. Unity Integration specialist imports into a disposable validation scene and records warnings.
6. QA validates readability, clipping, animation, audio, platform compatibility and performance.
7. Asset Production Lead accepts or returns the batch. Only accepted versions enter the production catalog.

Use least-privilege tools and isolated workspaces. No agent receives production secrets, self-approves its output, merges, publishes, deploys, changes infrastructure or makes purchases.

## Acceptance gates

- [ ] Art direction approved and distinct from existing assets.
- [ ] Source and license evidence complete.
- [ ] Editable source and reproducible export settings present.
- [ ] Format validator passes (where applicable).
- [ ] Technical validation passes (scale, pivots, topology, UVs, materials, rig, clips).
- [ ] Unity import succeeds without unexplained warnings.
- [ ] Readability and team recognition pass at target camera scale.
- [ ] Mobile memory, frame-time and draw-call budgets pass on representative devices.
- [ ] Audio passes peak/loudness/loop/spatial tests where relevant.
- [ ] No unintended gameplay effect or authority-boundary violation.
- [ ] Independent QA and specialist review recorded; asset version and checksum locked.

## Current implementation status

- Concept catalog and standard-library validator: present; CI validation passed on merge SHA `36dd81caccd7c7696db8c9bb399b13f9f0d0dac1` (run `48675452681`).
- Actual Blender automation, GLB/FBX models, rigged characters, textures, sound files, VFX, Unity import, device performance and specialist approval: NOT IMPLEMENTED / NOT RUN.

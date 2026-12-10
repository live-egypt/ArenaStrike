# ArenaStrike — Asset Production System

## Purpose and scope

Establish a reproducible, reviewable pipeline for original characters, outfits, footwear, headgear, equipment, props, architecture, environments, vehicles, geometry language, animation, VFX, UI, sound and music.

This is a developer/content pipeline. It is not part of the shipped game runtime and must not introduce dependencies into `ArenaStrike.Core` or `ArenaStrike.Server`.

## Current baseline

- Repository branch at start: `import/phase2-source`.
- PR #4 remains OPEN / DRAFT; `main` is not modified.
- Unity editor pin: `6000.3.30f1`.
- The inspected Unity asset tree contained no FBX/OBJ/Blend/GLB models, no WAV/OGG/MP3 audio files and no PNG/JPG/TGA/EXR textures. This inventory is limited to the inspected branch tree and does not prove absence of procedural runtime visuals/audio.
- Existing world law keeps ambient city/building/vehicle/NPC content outside the deterministic 40m × 30m combat arena. Preserve this separation.

## Production principles

1. **Original identity first.** Create original silhouettes, shape language, materials, naming and iconography. External assets are references or licensed production inputs, not a reskin target.
2. **Variant system, not random recolors.** Compose variants from independently authored body silhouettes, outerwear, footwear, headgear, equipment, palettes and insignia. Apply explicit compatibility rules and stable integer seeds.
3. **Visual stats are not gameplay stats.** Design axes such as power, mobility, defense, resolve, awareness and utility are concept-direction labels only. Runtime effects remain empty. Any gameplay modifier requires a separate game-design review, balance evidence, and deterministic server/Core implementation; cosmetics never modify combat outcomes.
4. **Provenance is mandatory.** Record exact source URL, author, license identifier/version, acquisition date, modification notes and SHA-256 for every non-original asset. Keep license text alongside imported content where redistribution permits.
5. **No silent dependency growth.** Blender, Unity, CLI tools and external generators are authoring tools. Do not add Unity packages, SDKs, runtime services, serializers or networking libraries without an ADR in `docs/DECISIONS.md`.
6. **Mobile budgets are enforced early.** Set budgets per asset class for triangles, material slots, texture dimensions, bones, clips, audio sample rate/length, memory and draw calls. Final numeric budgets must be measured on representative Android/iOS devices, not guessed.

## Asset lifecycle

`BRIEF → CONCEPT → REVIEW → BLOCKOUT → MODEL/SCULPT → RETOPOLOGY → UV → MATERIALS → RIG/ANIMATION → EXPORT → UNITY IMPORT → OPTIMIZE → QA → APPROVED → VERSIONED`

Each transition has an owner and evidence. A concept image is not a model; a model file is not a Unity-ready asset; a successful import is not a mobile performance pass.

### Required asset record

- Stable ID and category.
- Original brief and visual differentiators.
- Intended gameplay-camera silhouette and readability.
- Dimensions/units, pivot, orientation, scale and naming.
- Mesh topology, LOD policy, UV sets, material slots and texture channels.
- Rig/skin/clip metadata where applicable.
- Audio loudness/peak/loop/spatialization metadata where applicable.
- Provenance, license and checksum.
- Source file and exported file versions.
- Unity import result, memory/performance measurements and QA disposition.

## Original design seed library

`UnityClient/Assets/AssetCatalog/arenastrike.asset-catalog.json` starts with 34 concept records across operators, clothing, footwear, headgear, equipment, architecture, environments, vehicles, geometry systems and props.

The variant dimensions describe a theoretical upper bound of 2,654,208 combinations before compatibility filtering. This is not a claim that all combinations are valid, unique in a legal sense, modeled, or production-ready. The catalog validator enforces stable IDs, category values, concept-only status, design-axis ranges, empty runtime effects and combinatorial count integrity.

## Toolchain and source policy

### Primary authoring

- **Blender**: original mesh, UV, material, rig and animation authoring; automate repeatable exports with the official Python API and glTF exporter. Keep editable `.blend` source and deterministic export settings.
- **Unity 6.3**: import validation, prefab/scene assembly, material binding, platform texture/audio overrides, LOD and runtime profiling.
- **glTF 2.0 / GLB**: preferred interchange candidate for portable PBR assets and animation where the asset type supports it. Use FBX only when a measured Unity/rig workflow requires it. Validate exact exporter/importer compatibility before standardizing.
- **Image/audio generators**: optional content-authoring providers. Preserve prompt/model/version, source references, generation date and output checksum. Do not treat a provider connection as permission to publish or as evidence of rights clearance.
- **Procedural generation**: useful for modular architecture, props, decals, geometric motifs and audio variations. Keep generator inputs deterministic and generated outputs reviewable.

### Candidate licensed libraries

- [Poly Haven license](https://polyhaven.com/license): its HDRIs, textures and models are CC0; verify the specific asset page and current terms. CC0 does not make the site's logos, page text or example renders reusable.
- [Kenney support/license guidance](https://kenney.nl/support): Kenney states assets on its asset pages are CC0; retain the included license file.
- [Quaternius license](https://quaternius.com/license.html): check the exact pack license. Current QAL permits commercial products but forbids redistributing the asset itself as a standalone asset pack; some older packs explicitly use CC0.
- [Freesound FAQ](https://freesound.org/help/faq): license varies per sound (CC0, CC BY, CC BY-NC and legacy terms). Exclude non-commercial sounds from a commercial game and maintain required attribution for BY.
- No third-party file is admitted merely because the provider or site is popular. Record per-file provenance before import.

## Unity import and runtime rules

- Import into category-owned folders under `UnityClient/Assets`; never overwrite existing assets without a reviewed diff.
- Set scale, axis conversion, normals/tangents, rig type, animation import, material remapping, texture compression and audio import settings explicitly.
- Use stable GUID-backed Unity metadata generated by the Editor; do not hand-author `.meta` files.
- Keep original high-resolution source outside runtime folders when it is not needed by the build; package only optimized deliverables.
- Use Addressables/AssetBundles only after a measured content-loading requirement and a new ADR. No package is admitted by this document.
- Asset metadata and presentation may be read by Unity. They must not feed client-authored damage, hit, ammunition, score, or final movement decisions.

## Agent workflow and authority

The orchestration model is manager-led: the Asset Production Lead owns the task ledger and gates; specialists return bounded artifacts and evidence. Specialists do not self-approve.

1. Product/Art Director approves brief, silhouette and visual language.
2. Character/Environment/Hard-surface/Audio specialist creates one bounded asset batch.
3. Technical Artist checks scale, topology, UVs, rigs, naming, LOD, material/audio budgets and export.
4. Rights & Provenance reviewer checks source, license, attribution and restrictions.
5. Unity Integration specialist imports into a disposable validation scene and records importer warnings.
6. QA validates visual readability, clipping, animation, audio, platform compatibility and performance.
7. Asset Production Lead accepts or returns the batch; only accepted versions enter the production catalog.

Agent outputs are untrusted until reviewed. Use least-privilege tools, isolated branches/workspaces, no production secrets, no direct main writes, no auto-merge, no autonomous purchases, and no publishing/deployment.

## Acceptance gates

- [ ] Design approved and distinct from existing assets.
- [ ] Source and license evidence complete.
- [ ] Editable source and reproducible export settings present.
- [ ] Technical validation passes (scale, pivots, topology, UVs, materials, rig, clips).
- [ ] Unity import succeeds without unexplained warnings.
- [ ] Readability and team recognition pass at target camera scale.
- [ ] Mobile memory, frame-time and draw-call budgets pass on representative devices.
- [ ] Audio passes peak/loudness/loop/spatial tests where relevant.
- [ ] No unintended gameplay effect or authority boundary violation.
- [ ] QA and specialist review recorded; asset version and checksum locked.

## Current implementation status

- Concept catalog: initial metadata seed is present; it does not contain finished model/audio files.
- Validator: standard-library Python script; no package added.
- CI: catalog validation is added to the ArenaStrike .NET CI workflow.
- Blender automation, actual GLB/FBX models, rigged characters, textures, sound files, VFX and device performance evidence: NOT IMPLEMENTED / NOT RUN in this phase.

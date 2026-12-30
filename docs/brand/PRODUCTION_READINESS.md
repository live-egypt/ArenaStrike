# Production brand delivery — ArenaStrike

**Checkpoint: 2026-12-14.** The original QARAR ZIP is present in the current execution workspace and was independently checked locally. The brand documentation, Figma foundations and baseline contrast checks have been added. The original binary package is **not yet committed to this repository**, and runtime integration is not yet verified.

## Source facts
- Archive SHA-256: `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`.
- Archive contains 13 RGB PNG files and one 8-page PDF profile.
- All 14 files passed byte-size, SHA-256 and PNG-dimension verification locally.
- All PNGs are opaque RGB images with no alpha channel.
- Source profile: QARAR is the umbrella studio; ArenaStrike is a fast competitive arena shooter; CostOfStaying is a narrative survival game about decision cost, balance and tension.
- Source rules: preserve proportions; clear space equals the Q-mark height; do not stretch/recolor/bevel/change the tagline; no extra text inside app icons.
- Source colors: charcoal `#1A1A1A`, white `#FFFFFF`, black `#000000`, and two listed amber values `#E39A1B` / `#D99A1F`.

## Work completed
- Source inventory and immutable checksums in [ASSET_MANIFEST.md](ASSET_MANIFEST.md).
- Product-specific design system and surface map in [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md).
- Design decisions and official platform references in [BRAND_RESEARCH.md](BRAND_RESEARCH.md).
- End-to-end production flow in [WORKFLOW.md](WORKFLOW.md).
- Editable design foundation and initial screen concepts in [FIGMA_DESIGN_HANDOFF.md](FIGMA_DESIGN_HANDOFF.md).
- Measured baseline contrast table in [CONTRAST_AUDIT.md](CONTRAST_AUDIT.md).
- fixed-path ZIP source verifier in `tools/brand/verify_brand_assets.py`.
- Machine-readable DTCG 2025.10 token export (`TOKENS.json`) and CSS reference (`TOKENS.css`).
- DTCG token verifier in `tools/brand/verify_brand_tokens.py`.
- Deterministic contrast checker in `tools/brand/check_brand_contrast.py`.
- CI workflow in `.github/workflows/brand-asset-verification.yml`.

## Binary repository gate
The source ZIP must be committed unchanged at `docs/brand/source/QARAR_Full_Brand_Kit.zip`. The GitHub connector available in this session supports UTF-8 source-file writes and Git objects, but does not provide a binary upload path from the attached runtime file. Do not claim the archive is already in GitHub. The CI workflow will verify it automatically when that exact path exists.

## Icon suitability finding
The supplied 1600×1600 icons are flattened, opaque RGB images. They are useful as reference artwork and previews, but are not sufficient by themselves for modern native platform icon packaging:
- Android adaptive icons require separately composed foreground/background layers and an optional monochrome layer.
- Apple accepts non-layered bitmap PNGs and layered Icon Composer files. Its system masks square icon artwork and supports default/dark/clear/tinted appearances. These supplied icons are opaque and visibly pre-rounded, so do not treat them as native-ready masters; prefer unmasked editable layers and Icon Composer output. Test any bitmap fallback for double-masking and edge artifacts.
Do not install the flattened source icons directly into native launcher catalogs and call them platform-complete.

## Typography
The source PDF specifies no typeface. Noto Sans (Latin) and Noto Sans Arabic are selected as the initial UI family pair for exploration because upstream Noto font repositories publish the families under SIL Open Font License 1.1. Keep the OFL notices if font binaries are bundled. Final approval still requires rendering tests in the target UI runtime and exact license-file inclusion.

## Release gates
- [x] Source archive SHA-256 verified in the current execution workspace.
- [x] All 14 source files passed size/hash/dimension checks locally.
- [x] Figma editable foundations and six product screen concepts created.
- [x] 17 selected source-aligned text/background pairs passed 4.5:1 contrast.
- [ ] Original source ZIP committed unchanged into this repository.
- [ ] Figma palette refresh to the source-PNG-derived near-black / plum / gold direction; replace wordmark placeholders with imported original logos/icons.
- [ ] Editable vector masters / icon layers obtained or recreated with approval and source provenance.
- [ ] Typeface licenses/notices and in-product Arabic/Latin rendering verified.
- [ ] Complete component states and screen families finished.
- [ ] Android adaptive foreground/background/monochrome layers, iOS AppIcon output and Google Play 512×512 PNG (32-bit sRGB, ≤1 MB) validated on target toolchains; see [BRAND_RESEARCH.md](BRAND_RESEARCH.md).
- [ ] Unity runtime integration and actual device screenshots verified.
- [ ] Store and marketing assets created from real product captures.
- [ ] Design/engineering review and all relevant CI checks pass.

## Verification
```bash
python tools/brand/verify_brand_assets.py
python tools/brand/check_brand_contrast.py
```

# Production brand delivery — ArenaStrike

**State at 2026-12-14:** design specification and source inventory are documented; production integration is blocked pending the immutable source archive and its binary payload. This is an explicit gate, not a claim of completed visual production.

## Approved identity architecture
- QARAR remains the studio/endorsement identity.
- ArenaStrike remains an independent product with its own logo, icon, product palette, typography, UI and release identity.
- Do not merge the studio mark into the product mark or replace the product mark with the QARAR symbol.
- Product symbol direction recorded in the design system: lightning / crosshair.

## What is already prepared
- QARAR source archive inventory and per-file SHA-256 records in [ASSET_MANIFEST.md](ASSET_MANIFEST.md).
- Product-specific visual design system, semantic tokens, accessibility rules and surface map in [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md).
- Research and decision record in [RESEARCH_AND_DECISIONS.md](RESEARCH_AND_DECISIONS.md).
- Designer and release handoff specifications in the adjacent brand documents.

## Blocking input
The source archive `QARAR_Full_Brand_Kit.zip` (expected SHA-256: `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`) and its 13 PNG files plus 8-page PDF are not present in the current execution workspace. The manifest is not a substitute for the source bytes. Do not redraw, synthesize, recolor or approximate any supplied logo/icon from its filename or description.

## Exact next production sequence
1. Place the unchanged archive or extracted original files in `docs/brand/source/` using the exact filenames in [ASSET_MANIFEST.md](ASSET_MANIFEST.md).
2. Run `python3 tools/brand/verify_brand_assets.py` from repository root. It must report all 14 files verified; any mismatch blocks release.
3. Compare the actual source artwork to the design-system tokens. Resolve the two amber values only from primary artwork/profile evidence; do not silently normalize them.
4. Record source/derivative provenance, color space, alpha, dimensions, intended use, rights status and SHA-256 for each export.
5. Generate platform-specific deliverables only after confirming target versions:
   - Android: adaptive foreground/background plus monochrome themed icon; test launcher masks and themed mode.
   - iOS: 1024×1024 unmasked source, current AppIcon catalog, and consistent default/dark/clear/tinted appearances as supported by the target Xcode/iOS version.
   - Unity: approved import settings, compression/platform overrides and references; never commit Library/Temp.
   - Web/social: responsive SVG/vector masters and raster derivatives with safe-area checks.
6. Run visual QA at actual launcher sizes, grayscale, low brightness, high contrast, Arabic/Latin text rendering and RTL layouts.
7. Only then replace runtime icons/splash/UI, update store assets and mark the brand production-ready in a separate reviewed PR.

## Release gates
- [ ] Source archive SHA-256 matches `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`.
- [ ] All 14 original files pass size/hash/dimension checks.
- [ ] Commercial-use and trademark evidence reviewed; no unsupported ownership claims.
- [ ] Font family and Arabic/Latin licensing verified.
- [ ] Product colors approved against source artwork and contrast measured.
- [ ] Android/iOS export catalogs validated against target toolchain.
- [ ] Real product/gameplay captures used for store imagery.
- [ ] Runtime integration and device screenshots reviewed.
- [ ] PR checks pass; no direct main edits or auto-merge.

## Verification command
```bash
python3 tools/brand/verify_brand_assets.py
```

A missing source file is a failing result by design. This prevents a documentation-only inventory from being mistaken for production artwork.

# QARAR Brand Assets

This directory is the project-local reference point for the QARAR studio identity and this product's independent identity.

## Brand relationship
- **QARAR** is the umbrella studio brand.
- **ArenaStrike** and **CostOfStaying** remain independent products with separate repositories, release cycles and product identities.
- The supplied profile promise/tagline is **Every Decision Has A Price**.

## Source of truth
The original package is `QARAR_Full_Brand_Kit.zip`, SHA-256:

`d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`

It contains 13 PNG files and an 8-page PDF profile. See:
- [ASSET_MANIFEST.md](ASSET_MANIFEST.md) — exact inventory, sizes and checksums.
- [BRAND_GUIDELINES.md](BRAND_GUIDELINES.md) — source logo usage.
- [DESIGNER_HANDOFF.md](DESIGNER_HANDOFF.md) — original designer requirements.
- [DESIGN_SYSTEM.md](DESIGN_SYSTEM.md) — product palette, typography, components and accessibility.
- [TOKENS.json](TOKENS.json) — DTCG 2025.10 machine-readable token source.
- [TOKENS.css](TOKENS.css) — CSS custom properties for design prototypes.
- [BRAND_RESEARCH.md](BRAND_RESEARCH.md) — source facts and external platform guidance.
- [WORKFLOW.md](WORKFLOW.md) — end-to-end production process and release gates.
- [FIGMA_DESIGN_HANDOFF.md](FIGMA_DESIGN_HANDOFF.md) — editable Figma foundation and screen concepts.
- [CONTRAST_AUDIT.md](CONTRAST_AUDIT.md) — measured token-pair results.
- [VISUAL_QA_ACCEPTANCE.md](VISUAL_QA_ACCEPTANCE.md) — production acceptance checklist.
- [PRODUCTION_READINESS.md](PRODUCTION_READINESS.md) — verified checkpoint and blockers.
- [SOURCE_ARCHIVE_UPLOAD.md](SOURCE_ARCHIVE_UPLOAD.md) — exact binary transfer path.

- [BRAND_HANDOFF_AR.md](BRAND_HANDOFF_AR.md) — Arabic brand handoff.
- [PRODUCT_BRAND_NOTES.md](PRODUCT_BRAND_NOTES.md) — product-specific brand notes.
- [RELEASE_AND_ASSET_WORKFLOW.md](RELEASE_AND_ASSET_WORKFLOW.md) — asset release workflow.

## Important status
The archive and its 14 entries were verified in the current execution workspace, but the original binary ZIP is **not yet committed to this repository**. CI currently validates DTCG tokens and contrast; it intentionally skips the immutable source-archive verifier until the exact ZIP is uploaded unchanged to `docs/brand/source/QARAR_Full_Brand_Kit.zip`. Do not treat this directory as containing the production images until that binary gate passes. Do not redraw or recreate the supplied marks from screenshots.

## Verification
```bash
python tools/brand/verify_brand_tokens.py
python tools/brand/verify_brand_assets.py
python tools/brand/check_brand_contrast.py
```

## Change control
- Preserve the source ZIP unchanged.
- Put derivatives in `exports/` or platform-specific subfolders; never overwrite source.
- Record each derivative's source, dimensions, format, intended platform, license, approval and checksum.
- Do not claim trademark registration, exclusive ownership or third-party rights clearance without documentary evidence.
- Keep the brand package local to this repository; do not move either game into the other repository.

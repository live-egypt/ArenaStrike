# Designer Handoff — QARAR Studio and Products

## Objective
Prepare a production-ready identity package from the supplied QARAR brand kit without changing the approved concept or merging the two game identities.

## Required deliverables

### 1. Master artwork
- Editable vector master for each approved logo (SVG plus AI or EPS source).
- Light and dark lockups, horizontal lockup, standalone symbol, and monochrome variants where appropriate.
- Properly defined transparent backgrounds and export-safe padding.
- Clear-space, minimum-size, incorrect-use, and background-contrast examples.
- A final color-token sheet resolving the amber discrepancy (`#E39A1B` vs `#D99A1F`).

### 2. Application and store assets
- Android: adaptive icon foreground/background layers and Play Store 512×512 listing icon.
- iOS: App Store 1024×1024 artwork and required app-icon catalog outputs for the selected deployment target; confirm current Apple requirements before delivery.
- Unity: source master plus optimized PNG exports at required UI/launcher resolutions; preserve crisp edges and avoid runtime upscaling.
- Web/social: favicon set, Open Graph/social preview, profile avatar, and banner/header variants.
- Store screenshots, feature graphics, and promotional key art are separate deliverables; do not infer them from the logo alone.

### 3. Product-specific art direction
- **ArenaStrike:** preserve the competitive, fast, tactical, high-contrast direction; use the lightning/crosshair icon.
- **CostOfStaying:** preserve the narrative survival direction around decision cost, balance, and tension; use the scale/coins icon.
- **QARAR:** retain the Q mark and studio-level identity; do not replace product logos with the studio mark.

## Required handoff structure
```
docs/brand/
  README.md
  BRAND_GUIDELINES.md
  DESIGNER_HANDOFF.md
  ASSET_MANIFEST.md
  source/                 # immutable supplied PNG/PDF files
  masters/                # editable vector masters, when delivered
  exports/
    android/
    ios/
    unity/
    web/
    social/
  approvals/
    BRAND_APPROVAL.md
```

## Acceptance criteria
- All editable source files open in the agreed design software.
- Every export is linked to a named master and has documented dimensions, color mode, transparency, and checksum.
- Icons are checked at actual device sizes, including masks/crops and light/dark contexts.
- No unwanted text is embedded in app icons.
- No stretching, recoloring, bevel effects, or tagline edits.
- No missing font/image licensing records for any newly introduced third-party material.
- Both games remain separately identifiable and independently shippable.
- Brand owner approval is recorded before replacing any existing in-product artwork.

## Designer must report
Tool/version used, font names and license evidence, color profile, source/export paths, dimensions, checksum manifest, known limitations, and any changes from the supplied source concept.

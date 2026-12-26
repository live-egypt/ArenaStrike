# ArenaStrike — Visual QA and Release Acceptance

## Status vocabulary
- INVENTORIED: metadata and checksum recorded.
- SOURCE_VERIFIED: original file bytes and hashes pass locally.
- SOURCE_PRESENT: exact original bytes committed to this repository.
- RIGHTS_VERIFIED: commercial use and redistribution evidence recorded.
- DESIGN_REVIEWED: visual review completed.
- EXPORT_VERIFIED: dimensions, color profile, transparency and checksum checked.
- INTEGRATED: wired into the actual product project.
- DEVICE_VERIFIED: tested on physical target devices.
- APPROVED: owner/designer sign-off recorded.

Never infer a later state from an earlier one. A source file verified in the ChatGPT execution workspace is not automatically committed to GitHub.

## Current evidence checkpoint (2026-12-14)
- [x] 14 original source entries inventoried.
- [x] ZIP SHA-256, file sizes, PNG dimensions and hashes passed locally.
- [x] Figma foundations and editable concept screens created.
- [x] 17 selected source-aligned text/background pairs pass 4.5:1.
- [ ] Original ZIP committed to `docs/brand/source/QARAR_Full_Brand_Kit.zip`.
- [ ] Rights/trademark evidence reviewed.
- [ ] Original marks imported into Figma and visually approved.
- [ ] Final product screens and native platform assets completed.
- [ ] Runtime integration and device verification completed.

## Acceptance checklist
### Source and rights
- [ ] All 13 PNG files and the 8-page profile PDF are present byte-for-byte in the repository.
- [ ] Archive and each file hash match [ASSET_MANIFEST.md](ASSET_MANIFEST.md).
- [ ] Provenance, trademark, logo, font and third-party rights are documented for commercial use.
- [ ] Amber discrepancy (`#E39A1B` / `#D99A1F`) remains explicitly recorded unless resolved by source evidence.

### Visual integrity
- [ ] Product and studio marks remain distinct.
- [ ] Logo proportions, colors, clear space and light/dark surface use are preserved.
- [ ] Icon recognition checked at 16, 24, 32, 48, 64, 128, 256 and 512 px.
- [ ] No clipping, unintended padding, jagged edges or aliasing.
- [ ] Light/dark, grayscale and color-vision conditions reviewed.
- [ ] All actual text/surface pairs measured: normal text >= 4.5:1; large text >= 3:1.

### Platform integration
- [ ] Android adaptive foreground/background and monochrome layers checked against launcher masks.
- [ ] Google Play listing assets validated against current Play Console requirements.
- [ ] Apple AppIcon uses unmasked square source layers and supported appearance variants for the target Xcode/iOS version.
- [ ] Unity texture type, sRGB, alpha, compression, max size, mipmaps and platform overrides are explicit.
- [ ] Startup, menu, HUD and store surfaces reviewed in actual builds.
- [ ] Physical Android/iOS install and visual check recorded.

### Delivery and governance
- [ ] Asset register records path, source, license, dimensions, color space, alpha, checksum, approval and integration commit.
- [ ] Editable masters and exports are retained where supplied.
- [ ] Asset version and changelog identify the approved set.
- [ ] Brand owner and product owner approvals recorded.
- [ ] Store screenshots and claims represent only implemented product features.

## Current evidence boundary
This documentation and Figma concepts do not claim runtime art, menus, HUD, store graphics or native platform catalogs are integrated or device-verified. Code CI is not visual QA evidence.

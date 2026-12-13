# ArenaStrike — Visual QA and Release Acceptance

## Status vocabulary
- INVENTORIED: metadata and checksum recorded.
- SOURCE_PRESENT: exact original bytes committed.
- RIGHTS_VERIFIED: commercial use and redistribution evidence recorded.
- DESIGN_REVIEWED: visual review completed.
- EXPORT_VERIFIED: dimensions, color profile, transparency and checksum checked.
- INTEGRATED: wired into the actual product project.
- DEVICE_VERIFIED: tested on physical target devices.
- APPROVED: owner/designer sign-off recorded.

Never infer a later state from an earlier one. The existing manifest is an inventory, not proof that source binaries are present.

## Acceptance checklist
### Source and rights
- [ ] All 13 PNG files and the 8-page QARAR profile PDF are present byte-for-byte.
- [ ] Every SHA-256 matches ASSET_MANIFEST.md; archive hash is retained.
- [ ] Provenance, trademark, logo, font and third-party rights are documented for commercial use.
- [ ] Amber discrepancy (#E39A1B / #D99A1F) is resolved from primary evidence or explicitly left open.

### Visual integrity
- [ ] Product and studio marks remain distinct.
- [ ] Logo proportions, colors, clear space and background variants are preserved.
- [ ] Icon recognition checked at 16, 24, 32, 48, 64, 128, 256 and 512 px.
- [ ] No clipping, unintended padding, jagged edges or aliasing.
- [ ] Light/dark, grayscale and color-vision conditions reviewed.
- [ ] Text contrast measured: normal text >= 4.5:1; large text >= 3:1.

### Platform integration
- [ ] Android adaptive foreground/background layers checked against launcher masks.
- [ ] Google Play listing icon validated against current Play Console requirements.
- [ ] iOS AppIcon catalog validated against target Xcode/iOS requirements.
- [ ] Unity texture type, sRGB, alpha, compression, max size, mipmaps and platform overrides are explicit.
- [ ] Startup, menu, HUD and store surfaces reviewed in actual builds.
- [ ] Physical Android/iOS install and visual check recorded.

### Delivery and governance
- [ ] Asset register records path, source, license, dimensions, color space, alpha, checksum, approval and integration commit.
- [ ] Editable masters and exports are both retained where supplied.
- [ ] Asset version and changelog identify the approved set.
- [ ] Brand owner and product owner approvals recorded.
- [ ] Store screenshots and claims represent only implemented product features.

## Current evidence boundary
This documentation change does not claim runtime art, menus, HUD, store graphics or platform icon catalogs are integrated or device-verified. Code CI is not visual QA evidence.
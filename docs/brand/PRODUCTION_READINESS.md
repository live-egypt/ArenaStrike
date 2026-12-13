# Brand production readiness

**Current state:** brand source archive inspected; design system and execution gates documented. Product integration and final production release are not yet verified.

## What is verified from the supplied source
- ZIP contains 13 PNG identity assets and one 8-page QARAR Brand Profile PDF.
- All file sizes and SHA-256 digests are recorded in `ASSET_MANIFEST.md`.
- Brand profile establishes QARAR as umbrella studio, two separate product identities, tagline, source color values, icon concepts and basic logo-use rules.

## What is not yet verified
- Binary source assets have not yet been committed to this repository.
- The archive-level checksum must be independently rechecked before final sign-off.
- The two amber values have no assigned primary/secondary role.
- Font family and font licenses are unspecified.
- No complete vector masters, adaptive icon layers, platform icon catalogs, final UI screens, store creatives or runtime screenshots are established by the source profile.
- No device-level accessibility or platform validation has been demonstrated.

## Required production acceptance
- [ ] Source files copied unchanged to `docs/brand/source/`; per-file hashes pass.
- [ ] Archive SHA-256 verified and recorded.
- [ ] Primary/secondary amber role approved with evidence.
- [ ] Arabic/Latin typeface chosen and license checked.
- [ ] Semantic design tokens and component states implemented.
- [ ] RTL, contrast and reduced-motion tests recorded.
- [ ] Android adaptive icon and iOS app icon catalogs generated and validated.
- [ ] Unity runtime integration verified in actual builds.
- [ ] Web/social/store derivatives exported and checked at target sizes.
- [ ] Real in-product screenshots reviewed.
- [ ] CI green and human design/engineering review recorded.

## Local verification
Run `python3 tools/brand/verify_brand_assets.py docs/brand/source`.
A missing file or hash mismatch must fail the check.

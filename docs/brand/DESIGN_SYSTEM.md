# ArenaStrike — Visual Design System

**Status:** editable design foundation exists in Figma; product UI palette remains a controlled proposal pending real gameplay/runtime review. No runtime UI or native app icon has been replaced.

## Brand architecture
- QARAR is the studio/endorsement layer only.
- ArenaStrike is an independent product identity and must remain recognizable without the studio mark.
- Never combine the two game marks or substitute the QARAR Q mark for a product mark.
- Product symbol: lightning / crosshair.
- Positioning: fast competitive arena shooter; tactical, kinetic, high-contrast.

## Source colors and product tokens
| Token | Value | Status / role |
|---|---|---|
| QARAR charcoal | `#1A1A1A` | Source profile |
| QARAR amber A | `#E39A1B` | Source profile; primary working accent by listing order |
| QARAR amber B | `#D99A1F` | Source profile; alternate retained, source role not explicit |
| QARAR white / black | `#FFFFFF` / `#000000` | Source profile |
| Product canvas | `#131313` | Sampled from supplied dark icon/logo artwork |
| Product secondary surface | `#26212F` | Sampled from supplied light app icon |
| Product neutral text | `#D8D8D8` | UI proposal; verify in runtime |
| Critical state surface | `#E25555` | Semantic UI proposal; use `#131313` text on this surface (5.01:1); white text fails AA normal-text contrast |

The supplied profile lists two amber values without assigning separate semantic roles. Keep both; use `#E39A1B` as the primary working accent and `#D99A1F` as the alternate. The near-black and plum values are sampled from the actual ArenaStrike logo/icon PNGs, not from the PDF's named color table. The exploratory cyan token `#35C7D9` is deprecated because it does not appear in the supplied product artwork.

## Machine-readable token exports
- `TOKENS.json`: structured studio and product tokens in DTCG 2025.10 format with source/proposal provenance (schema: https://www.designtokens.org/schemas/2025.10/format.json).
- `TOKENS.css`: CSS custom properties for prototypes and web-facing handoff only; these are not wired into the game runtime.
- Validate the DTCG export with `python tools/brand/verify_brand_tokens.py`.

## Typography
- Initial pairing: Noto Sans for Latin and Noto Sans Arabic for Arabic.
- The source profile does not specify typography. This pair is a product design decision for the first UI pass, supported by upstream SIL OFL 1.1 licensing; keep license notices if font binaries are distributed.
- Verify actual target-runtime shaping, mixed-script bidirectional order, fallback glyphs, truncation, line-height, numeral behavior and accessibility scaling before final sign-off.

## Layout and components
- Spacing tokens: 4, 8, 16, 24, 32, 48, 64.
- Radius tokens: 4, 8, 16, 24; full/pill only where semantically appropriate.
- Define primary, secondary, destructive, icon-only, input, card, dialog, toast, navigation, loading, empty and error components.
- Every interactive component needs default, pressed, focus-visible, disabled and loading states; include success/error states where relevant.
- Respect safe areas and platform navigation. Touch target minimums must be checked against the target platform's current guidance.

## Accessibility baseline
- Contrast checker: `python tools/brand/check_brand_contrast.py`.
- 17 selected source-aligned baseline pairs pass 4.5:1 normal-text contrast.
- Do not use CostOfStaying critical color `#8A4650` as text on `#171717`; its measured contrast is 2.62:1. Use it as a surface with white or paper text.
- For ArenaStrike critical surface `#E25555`, use near-black `#131313` text (5.01:1); white text on that red surface does not meet AA normal-text contrast.
- Do not use white text on amber fill; use charcoal text.
- Color is never the sole signal for status, team, selection or consequence.
- Verify all actual component states, icon contrast, focus indicators, grayscale, color-vision conditions, reduced motion and Arabic RTL.

## Product surface map
| Surface | Required treatment | Acceptance |
|---|---|---|
| App icon | Product symbol, mask-safe and appearance-aware | Native platform catalog validated |
| Launch/loading | Minimal, branded, non-blocking | Real device startup |
| Main menu | Product identity + one clear primary action | Usability review |
| In-game HUD / decision UI | Gameplay or consequence information first | Playtest/readability review |
| Inventory / status | Clear resource and state semantics | Domain and accessibility review |
| Settings | Familiar controls and explicit states | Accessibility review |
| Store listing | Real captures and accurate claims | Product-owner approval |
| Web/social | Correct product mark and studio endorsement | Brand review |

## Source and derivative pipeline
- Keep original ZIP immutable at `docs/brand/source/QARAR_Full_Brand_Kit.zip` once binary upload is available.
- Keep editable masters in `docs/brand/masters/`.
- Store derivatives in `docs/brand/exports/{android,ios,unity,web,social}/`.
- Every derivative records source, dimensions, format, color space, alpha, intended use, license, approval and SHA-256.
- Do not claim source PNGs are transparent: they are opaque RGB.

## Platform-specific restrictions
- Android adaptive icon: create distinct foreground/background artwork and monochrome layer; validate launcher masks.
- Apple platforms: current icon catalog supports layered, unmasked square source artwork and appearance variants; the supplied rounded-square flattened PNG is not a complete layered icon master.
- Unity: set import type, max size, compression, mipmaps and platform overrides per actual usage; keep source master separate from runtime compressed copy.
- Web/social: export responsive variants from a true vector master where available; do not label an auto-traced raster as original vector.

## Approval boundary
This specification and the Figma concepts do not establish trademark clearance, final production UI, store acceptance or runtime readiness. Replace runtime assets only after source transfer, rights review, platform export, device QA and reviewed PR.

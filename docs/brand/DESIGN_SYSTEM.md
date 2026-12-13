# ArenaStrike — Visual Design System

**Status:** design specification. Product palette is proposed pending source-art comparison and formal approval. No runtime UI is changed.

## Brand architecture
- QARAR is the studio/endorsement layer only.
- ArenaStrike is the independent product identity and must remain recognizable without the studio mark.
- Never combine the two game marks or substitute the QARAR Q mark for a product mark.
- Positioning: Competitive tactical arena shooter. Core motif: lightning / crosshair.

## Art direction
- Recognition before decoration: one strong symbol, clear silhouette, no micro-detail in launcher icons.
- Product-first hierarchy; studio attribution is secondary.
- Restrained brand color; familiar platform patterns; content takes priority over decorative branding.
- Avoid gratuitous glow, bevels, particles, visual noise and repeated logos.

## Proposed product tokens
| Token | Value | Role |
|---|---|---|
| Canvas | #101820 | Primary dark surface |
| Studio charcoal reference | #1A1A1A | QARAR reference |
| Accent | #E39A1B | Primary action / decision highlight |
| Secondary | #35C7D9 | Supporting information |
| Paper | #F2F5F7 | Light surface / readable text |
| Critical | #E25555 | Critical state only; pair with icon and label |
| White | #FFFFFF | High-contrast surface |

These product tokens are proposals, not approved source colors. The supplied QARAR profile lists two amber values (#E39A1B and #D99A1F). Preserve both in the source record; do not silently normalize the discrepancy. The first value is used provisionally in this draft only.

## Typography and localization
- Select a licensed sans-serif family with Latin and Arabic glyph coverage.
- Prefer platform/system fonts for dense body copy and controls; reserve display styling for headings.
- Define semantic styles: Display, H1, H2, Body, Caption, Numeric and Button.
- Verify Arabic shaping, bidirectional ordering, numerals, fallback glyphs, RTL layout and text expansion.
- Do not bundle font files until commercial use and redistribution rights are verified.

## Layout and components
- Use an 8 dp/pt spacing base with documented exceptions.
- Define spacing, radius, elevation and stroke tokens centrally.
- Specify default, pressed, focused, disabled, loading, success, warning and error states.
- Respect safe areas, notches, gesture regions and platform navigation.
- Keep motion purposeful, short, interruptible and reduced-motion aware.
- Use platform-appropriate touch targets (commonly 44 pt iOS / 48 dp Android).

## Logo and icon rules
- Use the product-specific assets selected in PRODUCT_BRAND_NOTES.md.
- Preserve proportions, source colors and clear space; never stretch, recolor or add effects.
- No text inside app icons. Validate at small sizes and under launcher masks.
- Android adaptive icons require separately prepared foreground/background layers and mask-safe composition.
- Validate the current Apple AppIcon catalog and supported appearance variants for the actual target Xcode/iOS version.
- Do not claim transparent backgrounds: source PNGs are documented as RGB.

## Accessibility
- Target WCAG 2.2 AA: 4.5:1 normal text and 3:1 large text.
- Never use color as the only indicator for health, team, warning, success, failure or selection.
- Measure and record contrast for each approved text/surface pair.
- Test grayscale, common color-vision conditions, low brightness and bright outdoor use.
- Support text scaling, localization expansion, Arabic RTL and reduced motion.

## Surface map
| Surface | Required treatment | Acceptance gate |
|---|---|---|
| App icon | Symbol-first, no microcopy, safe-zone tested | Platform export check |
| Launch/loading | Minimal and non-blocking | Real device startup |
| Main menu | Product identity and clear primary action | Usability review |
| In-game HUD | Information-first, low obstruction | Gameplay readability |
| Settings | Familiar controls and clear states | Accessibility review |
| Store listing | Accurate screenshots and claims | Product-owner approval |
| Social/web | Consistent mark, palette and voice | Brand approval |

## Asset pipeline
- Preserve exact original files in docs/brand/source/.
- Store editable masters in docs/brand/masters/.
- Store platform derivatives under docs/brand/exports/{android,ios,unity,web,social}/.
- Each export records source master, dimensions, format, color space, alpha, intended use, license, approval and SHA-256.
- Do not commit generated Unity Library/Temp output or redundant variants that can be generated deterministically.

## Approval boundary
This document does not establish trademark ownership, exclusive rights, final color approval, store acceptance or production readiness. Do not replace product icons, splash screens, UI or store art until original assets, rights evidence, export checks and written approvals exist.
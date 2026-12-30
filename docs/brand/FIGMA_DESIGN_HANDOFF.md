# Editable Figma brand system handoff

**Figma file:** https://www.figma.com/design/fCBu13dcWJ3m5VzKYNj1Mx

Created 2026-12-14 as an editable design file. It is a working design foundation, not a claim that original logo artwork has been imported or that runtime screens are complete.

## Pages and content
| Page | Content |
|---|---|
| `00 — Brand Architecture & QARAR` | Studio/product relationship, QARAR promise, source color swatches and identity boundaries |
| `01 — ArenaStrike` | Tactical direction, proposed palette, HUD, main-menu and match-lobby concepts |
| `02 — CostOfStaying & UI Foundations` | Narrative direction, proposed palette, decision, main-menu and status/inventory concepts, shared action primitives |

## Design foundations
- 3 variable collections: Brand Color Primitives, Spacing, Radius.
- 25 variables: 13 color tokens, 7 spacing tokens, 5 radius tokens.
- 7 editable component primitives: Primary, Secondary and Critical buttons, Default text field, Resource card, Ready badge and Confirmation dialog.
- 6 editable screen concepts: ArenaStrike HUD / main menu / match lobby; CostOfStaying decision / main menu / status-inventory.
- Latin and Arabic text were rendered with Figma-available Noto Sans and Noto Sans Arabic styles for exploration. These remain the first-pass font pair pending target-runtime shaping, fallback, version and redistribution review.

## Source fidelity and concept boundaries
- Boards use editable text and shapes to describe the supplied identity. They do not redraw or replace the original product/studio logos.
- Original source PNG/PDF files are not embedded in the Figma document yet.
- Product-specific colors beyond the QARAR profile are explicitly marked as proposals.
- UI content such as lobby player slots, resource placeholders and sample decisions is illustrative only; it is not a claim about implemented game mechanics or approved game rules.
- QARAR gold A `#E39A1B` is the primary working accent because it is listed first in the source profile; gold B `#D99A1F` remains an alternate. This is a design-system ordering decision, not a source statement assigning primary/secondary roles.

## Figma palette correction pending
The first editable Figma pass used exploratory colors. After inspecting all supplied source PNGs, the product palettes in `DESIGN_SYSTEM.md` supersede those initial colors; in particular, ArenaStrike cyan `#35C7D9` is deprecated. The Figma color variables and both product boards must be refreshed to the source-aligned near-black / plum / gold direction before production handoff. Original source logos are still not embedded.

## Next design work
1. Import original logos/icons without modification once binary transfer is available.
2. Replace editable wordmark placeholders with actual source artwork; retain labels as documentation only.
3. Build button, input, card, dialog, navigation, toast, badge, focus, disabled, loading and error variants.
4. Replace illustrative labels/data with owner-approved game vocabulary and actual game rules.
5. Add responsive/landscape HUD variants and screen families for onboarding, results, settings and accessibility.
6. Validate Arabic RTL shaping, mixed-script content, font fallback and text scaling in the target runtime.
7. Export native/platform assets only from approved editable masters and layers.

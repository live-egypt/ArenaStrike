# Editable Figma brand system handoff

**Figma file:** https://www.figma.com/design/fCBu13dcWJ3m5VzKYNj1Mx

Created 2026-12-14 as an editable design file. It is a design handoff and prototype foundation, not a claim that original artwork has been imported or that runtime screens are complete.

## Pages and content
| Page | Content |
|---|---|
| `00 — Brand Architecture & QARAR` | Studio/product relationship, QARAR promise, source color swatches, product identity roles |
| `01 — ArenaStrike` | Tactical direction, proposed palette, editable HUD concept |
| `02 — CostOfStaying & UI Foundations` | Narrative direction, proposed palette, editable decision-screen concept, shared action primitives |

## Design foundations
- 3 variable collections: Brand Color Primitives, Spacing, Radius.
- 25 variables: 13 color tokens, 7 spacing tokens, 5 radius tokens.
- 3 editable component primitives: Primary, Secondary and Critical action buttons.
- 2 editable screen concepts: ArenaStrike HUD and CostOfStaying decision screen.
- Latin and Arabic text were rendered with Figma-available Noto Sans and Noto Sans Arabic styles for exploration. They remain candidate families pending in-product shaping, fallback, version and redistribution review.

## Source fidelity
- The boards use editable text and shapes to describe the source identity. They do not redraw or replace the original QARAR/ArenaStrike/CostOfStaying logos.
- The 14 source files are not embedded in the Figma document because the source PNG/PDF files have not yet been transferred into the Figma asset library.
- Product-specific colors beyond the supplied QARAR profile are explicitly marked as proposals.
- QARAR gold A `#E39A1B` is the primary working accent because it is the first value listed in the supplied profile; gold B `#D99A1F` remains recorded as an alternate. This is a design-system ordering decision, not a claim that the PDF explicitly assigns primary/secondary roles.

## Next design work
1. Import original logos/icons without modification once binary transfer is available.
2. Replace editable wordmark placeholders with the actual source artwork; keep the text labels as documentation only.
3. Build button states (hover/focus/pressed/disabled/loading/error) and form, card, dialog, navigation and notification components.
4. Add complete game screen families and responsive variants.
5. Validate Arabic RTL shaping, mixed-script content, font fallback and text scaling.
6. Run screen-level contrast and small-size visual QA.
7. Export source-backed assets only after the source masters and platform-specific layers are available.

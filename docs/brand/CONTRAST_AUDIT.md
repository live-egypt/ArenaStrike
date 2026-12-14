# Brand contrast baseline

**Measured locally on 2026-12-14** using the WCAG relative-luminance contrast formula. Run `python tools/brand/check_brand_contrast.py`.

| Product / role | Foreground | Background | Ratio | AA normal text |
|---|---|---|---:|---|
| ArenaStrike primary text | `#FFFFFF` | `#101820` | 17.89:1 | Pass |
| ArenaStrike secondary text | `#D8E3E8` | `#101820` | 13.70:1 | Pass |
| ArenaStrike amber A text | `#E39A1B` | `#101820` | 7.59:1 | Pass |
| ArenaStrike amber B text | `#D99A1F` | `#101820` | 7.32:1 | Pass |
| ArenaStrike cyan information text | `#35C7D9` | `#101820` | 8.80:1 | Pass |
| ArenaStrike critical text | `#E25555` | `#101820` | 4.83:1 | Pass |
| CostOfStaying primary text | `#F1EBDD` | `#171717` | 15.08:1 | Pass |
| CostOfStaying secondary text | `#B9A58A` | `#171717` | 7.52:1 | Pass |
| CostOfStaying amber A text | `#E39A1B` | `#171717` | 7.60:1 | Pass |
| CostOfStaying amber B text | `#D99A1F` | `#171717` | 7.34:1 | Pass |
| CostOfStaying text on critical surface | `#FFFFFF` | `#8A4650` | 6.83:1 | Pass |
| QARAR charcoal text on amber A fill | `#1A1A1A` | `#E39A1B` | 7.38:1 | Pass |
| QARAR charcoal text on amber B fill | `#1A1A1A` | `#D99A1F` | 7.12:1 | Pass |
| QARAR white text on charcoal | `#FFFFFF` | `#1A1A1A` | 17.40:1 | Pass |

**Result:** 14/14 selected pairs pass the 4.5:1 normal-text threshold.

## Important limits
- These are token-pair checks, not proof that every component or screen passes.
- CostOfStaying critical `#8A4650` is a surface token; do not use it as text on `#171717` (2.62:1). Use white or paper text on that surface.
- Do not use white text on amber fill. Use QARAR charcoal.
- Re-run after token changes, then test focus, icons, borders, disabled states, motion and actual HUD/screen captures.

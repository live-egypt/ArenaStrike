# Brand contrast baseline

**Measured locally on 2026-12-14** using the WCAG relative-luminance contrast formula. The script is deterministic and dependency-free: `python tools/brand/check_brand_contrast.py`.

| Product / role | Foreground | Background | Ratio | AA normal text |
|---|---|---|---:|---|
| ArenaStrike primary text | `#FFFFFF` | `#101820` | 17.89:1 | Pass |
| ArenaStrike secondary text | `#D8E3E8` | `#101820` | 13.70:1 | Pass |
| ArenaStrike amber accent text | `#E39A1B` | `#101820` | 7.59:1 | Pass |
| ArenaStrike cyan information text | `#35C7D9` | `#101820` | 8.80:1 | Pass |
| ArenaStrike critical text | `#E25555` | `#101820` | 4.83:1 | Pass |
| CostOfStaying primary text | `#F1EBDD` | `#171717` | 15.08:1 | Pass |
| CostOfStaying secondary text | `#B9A58A` | `#171717` | 7.52:1 | Pass |
| CostOfStaying amber accent text | `#E39A1B` | `#171717` | 7.60:1 | Pass |
| CostOfStaying text on critical surface | `#FFFFFF` | `#8A4650` | 6.83:1 | Pass |
| QARAR charcoal text on amber fill | `#1A1A1A` | `#E39A1B` | 7.38:1 | Pass |
| QARAR white text on charcoal | `#FFFFFF` | `#1A1A1A` | 17.40:1 | Pass |

**Result:** 11/11 selected pairs pass the 4.5:1 normal-text threshold.

## Important limits
- These are token-pair checks, not proof that every component or screen passes.
- The CostOfStaying critical token `#8A4650` is a surface/background token; do not use it as small text on `#171717` (that pair is only 2.62:1). Use white or `#F1EBDD` text on the critical surface.
- Do not use white text on the amber button fill. Use QARAR charcoal; charcoal-on-amber is 7.38:1.
- Large text threshold is 3:1, but the baseline intentionally uses the stricter 4.5:1 for all selected pairs.
- Re-run the checker whenever any token changes, then test focus, icons, borders, disabled states, motion and actual game HUD screenshots.

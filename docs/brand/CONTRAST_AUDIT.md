# Brand contrast baseline

**Measured locally on 2026-12-14** using WCAG relative luminance. Run `python tools/brand/check_brand_contrast.py`.

| Product / role | Foreground | Background | Ratio | AA normal text |
|---|---|---|---:|---|
| ArenaStrike primary text | `#FFFFFF` | `#131313` | 18.58:1 | Pass |
| ArenaStrike secondary text | `#D8D8D8` | `#131313` | 13.04:1 | Pass |
| ArenaStrike amber A text | `#E39A1B` | `#131313` | 7.88:1 | Pass |
| ArenaStrike amber B text | `#D99A1F` | `#131313` | 7.60:1 | Pass |
| ArenaStrike primary text on plum surface | `#FFFFFF` | `#26212F` | 15.66:1 | Pass |
| ArenaStrike amber A on plum surface | `#E39A1B` | `#26212F` | 6.64:1 | Pass |
| ArenaStrike critical text | `#E25555` | `#131313` | 5.01:1 | Pass |
| ArenaStrike text on critical surface | `#131313` | `#E25555` | 5.01:1 | Pass |
| CostOfStaying primary text | `#F1EBDD` | `#171717` | 15.08:1 | Pass |
| CostOfStaying secondary text | `#B9A58A` | `#171717` | 7.52:1 | Pass |
| CostOfStaying amber A text | `#E39A1B` | `#171717` | 7.60:1 | Pass |
| CostOfStaying amber B text | `#D99A1F` | `#171717` | 7.34:1 | Pass |
| CostOfStaying primary text on plum surface | `#FFFFFF` | `#251A29` | 16.69:1 | Pass |
| CostOfStaying text on critical surface | `#FFFFFF` | `#8A4650` | 6.83:1 | Pass |
| QARAR charcoal on amber A fill | `#1A1A1A` | `#E39A1B` | 7.38:1 | Pass |
| QARAR charcoal on amber B fill | `#1A1A1A` | `#D99A1F` | 7.12:1 | Pass |
| QARAR white on charcoal | `#FFFFFF` | `#1A1A1A` | 17.40:1 | Pass |

**Result:** 17/17 selected pairs pass the 4.5:1 normal-text threshold.

## Important limits
- These are selected token-pair checks, not proof that every component, icon, border, focus ring or screen passes.
- ArenaStrike critical `#E25555` may be used as text on `#131313`; for text placed on the critical surface, use `#131313` (5.01:1). White text on the red surface does not meet AA normal-text contrast.
- CostOfStaying critical `#8A4650` is a surface token, not small text on `#171717`; use white or paper text on the critical surface.
- Do not use white text on either QARAR amber fill. Use QARAR charcoal.
- Re-run after token changes, then test actual component states, focus, icons, borders, disabled states, motion and gameplay captures.

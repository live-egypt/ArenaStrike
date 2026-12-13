# Visual design system — ArenaStrike

## Brand architecture
- Parent studio: **QARAR**.
- Product identity: **ArenaStrike**, independently recognizable and never replaced by the studio mark.
- Shared studio promise: **Every Decision Has A Price**.
- Product character: Competitive, tactical, high-contrast, kinetic arena combat.
- Primary product icon concept: **Lightning / crosshair**.

## Source-of-truth colors
These values are transcribed from QARAR Brand Profile; they are not inferred from screenshots:
| Token | Value | Intended use |
|---|---|---|
| Charcoal Black | `#1A1A1A` | Main text, marks, dark backgrounds |
| Amber Gold A | `#E39A1B` | Accent, decision point, tagline highlight |
| Amber Gold B | `#D99A1F` | Alternate source amber; exact role unresolved |
| White | `#FFFFFF` | Light backgrounds, clean space |
| Black | `#000000` | Dark backgrounds, splash, icons |

**Color decision gate:** retain both amber values in source tokens. Do not pick one as the sole canonical accent until sampled against the original logo artwork and documented as primary/secondary. Add semantic UI colors (success, warning, danger, disabled, focus) only after contrast testing; do not derive them by arbitrary hue shifts.

## Logo and icon rules
1. White logo on light background; Dark logo on dark background, following the supplied profile naming/usage. Validate the actual pixel contrast before export.
2. Maintain clear space equal to the height of the Q mark.
3. Never stretch, recolor, bevel, distort, crop, or alter the tagline.
4. No text inside app icons.
5. Product symbol: Lightning / crosshair.
6. Studio Q mark is for studio touchpoints; it must not displace the product's own identity.
7. Use ArenaStrike dark icon for the primary store listing as specified by the supplied profile.

## Typography
The supplied PDF does not specify a font family. Therefore no font is declared brand-approved yet.
- Use a licensed Arabic/Latin family with complete Arabic shaping, Latin, numerals, punctuation, and required weights.
- Evaluate Noto Sans Arabic / Noto Sans as candidates, not approved choices, until version, license, glyph coverage, and rendering tests are recorded.
- UI hierarchy: Display / H1 / H2 / Body / Caption / Button / Numeric data.
- Test Arabic RTL shaping, mixed Arabic-English strings, truncation, line height, diacritics and tabular numerals.

## Layout and component rules
- Use a consistent spacing scale based on 4 px; derive 8/12/16/24/32/48/64 px tokens.
- Define responsive breakpoints from actual target devices rather than assuming one layout.
- Components: primary/secondary/destructive buttons, icon buttons, text fields, toggles, cards, badges, dialogs, navigation, progress, loading, empty/error states.
- Provide default, hover/focus (web), pressed, disabled, loading, success and error states where relevant.
- Use semantic tokens, not hard-coded colors in components.
- Maintain visible focus, readable text, sufficient contrast and non-color-only status cues.

## Product-specific direction
- High-information but legible combat HUD; prioritize sightline clarity and low-latency readability.
- Separate combat-critical feedback from decorative effects.
- Establish consistent team/player/enemy/status semantics and scalable HUD safe areas.
- Motion should communicate hit, damage, objective and state transitions without obscuring aim or gameplay.

## Accessibility and localization
- Target WCAG 2.2 AA for web surfaces; apply equivalent contrast/readability principles to game UI.
- Verify contrast for text, controls, icons and focus states; do not claim compliance until measured.
- Arabic is RTL; mirror directional navigation and layout where semantically appropriate, but do not mirror logos, numerals, or universal media controls.
- Test at 200% text scaling where supported, small screens, reduced motion and color-vision simulations.
- All meaningful icons need labels or accessible names.

## Asset export contract
- Preserve originals in `source/`; derivatives in `exports/<platform>/`.
- Export SVG only from a legitimate vector master; do not auto-trace raster art and call it original vector.
- Android: adaptive foreground/background layers, monochrome icon where supported, launcher-mask QA.
- iOS: AppIcon catalog for the chosen Xcode deployment target; source art must meet current App Store Connect requirements.
- Web: SVG/PNG favicons, touch icons, Open Graph artwork and responsive logo variants.
- Unity: import settings and platform overrides documented; no Library/Temp generated folders.
- Store art must use actual game captures, truthful feature claims and platform-specific safe areas.

## Approval status
The supplied identity assets and brand profile establish the identity direction. They do not establish final typography, UI screen design, store creative, adaptive icon layers, or in-game integration. These require production artifacts and visual/device QA before release approval.

# ArenaStrike — Brand Research

**Research snapshot:** 2026-12-14. Design research and technical guidance, not trademark clearance or legal advice.

## Primary references
- Apple Human Interface Guidelines — App icons: https://developer.apple.com/design/human-interface-guidelines/app-icons/
- Android Developers — Adaptive icons: https://developer.android.com/develop/ui/compose/system/icon_design_adaptive
- W3C WCAG 2.2: https://www.w3.org/TR/WCAG22/
- Noto Arabic upstream project and SIL OFL 1.1: https://github.com/notofonts/arabic
- Noto Sans metadata: https://github.com/google/fonts/tree/main/ofl/notosans
- Unity Manual — Importing assets: https://docs.unity3d.com/Manual/ImportingAssets.html
- Google Play — Store listing assets: https://support.google.com/googleplay/android-developer/answer/9866151

## Source-derived findings
- QARAR is the umbrella studio; the two products remain distinct.
- ArenaStrike is a fast competitive arena shooter; its supplied symbol is lightning/crosshair.
- Source palette: charcoal `#1A1A1A`, amber values `#E39A1B` and `#D99A1F`, white and black.
- Source logo clear space is the height of the Q mark. Do not stretch, recolor, bevel or alter the tagline.
- App icons are described as rounded-square ready and must not contain added text. Actual files are opaque RGB PNGs, not transparent.

## External research applied
- Android adaptive icons require separate foreground and background layers; themed icon support can use a monochromatic layer.
- Apple HIG supports non-layered bitmap PNGs and layered Icon Composer files. The system masks square icon edges and supports default/dark/clear/tinted appearances; layered artwork gives finer control. These supplied opaque, pre-rounded PNGs are not layered masters, so do not call them native-ready without a masking/edge test.
- WCAG 2.2 AA normal text contrast target is 4.5:1; selected palette pairs are tested by the local checker.
- Noto Sans and Noto Sans Arabic are upstream OFL 1.1 families suitable for commercial embedding/redistribution when license notices and OFL conditions are preserved.

## Decisions
| ID | Decision | Status | Rationale |
|---|---|---|---|
| BR-01 | QARAR is studio layer; product marks remain independent | Adopted from source | Correct product separation |
| BR-02 | Preserve supplied lightning / crosshair motif | Adopted from source | Avoid speculative logo redesign |
| BR-03 | Use `#E39A1B` as primary working amber and retain `#D99A1F` as alternate | Adopted for design pass; PDF lists both without semantic assignment | Deterministic implementation while preserving source values |
| BR-04 | Product palette tokens remain separate from studio palette | Adopted | Prevent brand drift |
| BR-05 | Noto Sans + Noto Sans Arabic for first UI pass | Adopted candidate; runtime approval pending | Broad Arabic/Latin coverage and OFL 1.1 |
| BR-06 | 11 baseline foreground/background pairs must pass 4.5:1 | Implemented and locally tested | Measurable accessibility gate |
| BR-07 | No native icon integration from flattened RGB source alone | Adopted | Android/iOS require platform-specific source layers |
| BR-08 | No fabricated store screenshots or gameplay claims | Adopted | Accuracy and trust |

## Open production gates
- Commit original ZIP unchanged to `docs/brand/source/` in this repository.
- Import source assets into Figma and replace editable text placeholders with original artwork.
- Confirm commercial/trademark rights for QARAR and both product marks.
- Test font rendering in actual Unity/application runtime and preserve OFL notices.
- Produce Android/iOS native icon layers from editable masters or obtain original layered files.
- Complete product screen families and verify with actual gameplay/runtime captures.

## Change control
Changes to product name, symbol, studio/product relationship, canonical palette or type family require a recorded decision, updated Figma tokens and updated asset manifest. Use the existing brand PR chain; no direct main edits or auto-merge.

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
| BR-06 | 17 baseline foreground/background pairs must pass 4.5:1 | Implemented and locally tested | Measurable accessibility gate |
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


## Platform icon guidance revalidated — 2026-12-14

### Android adaptive launcher icon
The current Android Developers guidance requires separate foreground and background layers for the color adaptive icon. Each layer uses a 108×108 dp canvas; the central 66×66 dp region is the mask-safe content area and the outer 18 dp on each edge is reserved for masking and launcher motion. A monochrome layer is required when the app supplies its own themed icon artwork; Android 16 QPR 2 can automatically theme icons that do not provide one, but a deliberate monochrome source remains the controllable option. Layers must not include a pre-applied mask or outline shadow. The supplied QARAR kit contains flattened, pre-rounded opaque PNGs, so they cannot be split into correct foreground/background/monochrome layers without original editable masters or a documented redraw.

### Apple app icons
Apple's current guidance (updated October 28, 2026) accepts either nonlayered bitmap images such as PNG or layered Icon Composer files. Apple recommends layered Icon Composer files for control over Liquid Glass effects and appearance variants; when a bitmap is supplied, the system attempts to segment foreground and background automatically. iOS/iPadOS/macOS square artwork is 1024×1024 px and the system applies its own rounded mask. Therefore, the supplied 1600×1600 pre-rounded PNGs are not categorically unusable as bitmap fallbacks, but they are not preferred production masters: test system segmentation, double-masking and edge artifacts. The preferred production route is unmasked editable artwork, then Icon Composer output with Default, Dark and Mono variants where applicable.

### Operational implication
Icon Composer currently requires macOS 26.4 or later. The source files and Figma design handoff can be prepared remotely, but final Icon Composer authoring/export and native Xcode validation require a compatible macOS environment. Do not mark the Apple icon gate complete from a phone-only preview.

Official references:
- Apple HIG — App icons: https://developer.apple.com/design/human-interface-guidelines/app-icons/
- Apple — Creating your app icon using Icon Composer: https://developer.apple.com/documentation/Xcode/creating-your-app-icon-using-icon-composer
- Apple Icon Composer availability: https://developer.apple.com/icon-composer/
- Android Developers — Adaptive icons: https://developer.android.com/develop/ui/compose/system/icon_design_adaptive

## Source artwork color audit — 2026-12-14
A visual and dominant-color inspection was performed on all 13 supplied PNG assets, not just the PDF palette table. The source images consistently use near-black/charcoal, white, amber-gold and a dark plum accent in the two product app icons.

- ArenaStrike: dark artwork centers on near-black `#131313`; the light app icon contains a dark plum field sampled around `#26212F`; gold remains governed by the source profile's `#E39A1B` / `#D99A1F` values. The earlier cyan `#35C7D9` was an unsupported exploratory addition and is deprecated.
- CostOfStaying: dark logo artwork centers on `#171717`; the light app icon contains a dark plum field sampled around `#251A29`; gold and white remain the primary source colors. The warm secondary text token is a UI extension, not a source-profile color.
- Pixel-sampled values are design references, not a claim that the PDF formally names those HEX values. Keep original assets immutable.
- This palette alignment supersedes the first Figma exploration palette. Refresh the Figma color variables and screen boards before calling the visual handoff production-final.


### Google Play store listing icon
Google Play requires a full-square 512×512 px, 32-bit PNG in sRGB, at or below 1 MB. Google Play applies its own rounded mask and shadow; do not bake an additional outer mask or shadow into the store-listing export. Keep this deliverable separate from the Android adaptive launcher icon. The supplied 1600×1600 RGB icon artwork is flattened and includes a rounded white card/shadow treatment; retain it unchanged as source, then create and test a distinct full-bleed platform derivative from an approved editable master. Do not label a resized source PNG as a verified store asset without mask and small-size QA.

Official reference: https://developer.android.com/distribute/google-play/resources/icon-design-specifications

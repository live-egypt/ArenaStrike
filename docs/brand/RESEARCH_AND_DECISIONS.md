# ArenaStrike — Brand Research and Decisions

**Research snapshot:** 2026-12-14. This is a design decision record, not legal advice or trademark clearance.

## Primary references
- Apple HIG — Branding: https://developer.apple.com/design/human-interface-guidelines/branding
- Apple HIG — App icons: https://developer.apple.com/design/human-interface-guidelines/app-icons/
- W3C WCAG 2.2: https://www.w3.org/TR/WCAG22/
- Android adaptive icon guidance: https://developer.android.com/develop/ui/views/launch/icon_design_adaptive
- Google Play store listing assets: https://support.google.com/googleplay/android-developer/answer/9866151
- Unity asset import manual: https://docs.unity3d.com/Manual/ImportingAssets.html

## Findings applied
- Branding should be recognizable but must not displace product content; apply brand color selectively and retain familiar platform patterns.
- App icons need clear silhouettes across sizes and appearances; maintain vector masters where source files permit.
- Contrast and non-color state cues are measurable acceptance requirements, not subjective sign-off.
- Android/iOS icon packaging is platform-specific; one square PNG is not a complete release deliverable.
- Unity import settings, compression and platform overrides affect memory, load time and quality.

## Decisions
| ID | Decision | Status | Rationale |
|---|---|---|---|
| BR-01 | QARAR is studio layer; product identities remain separate | Adopted from supplied kit | Independent recognition and distribution |
| BR-02 | Preserve product motif: lightning / crosshair | Source-derived | Avoid speculative redesign |
| BR-03 | Dark-first canvas with restrained amber | Proposed | Validate against original artwork |
| BR-04 | Product tokens stay separate from studio tokens | Adopted design rule | Prevent palette drift |
| BR-05 | Require measured WCAG contrast and non-color cues | Adopted | Verifiable accessibility |
| BR-06 | No integration until source bytes and rights evidence exist | Release gate | Manifest alone is insufficient |
| BR-07 | Do not fabricate store screenshots/key art from logos | Adopted | Prevent misleading representation |

## Open decisions and blockers
- Confirm original PNG/PDF bytes and compare each checksum with the manifest.
- Resolve or explicitly preserve the two amber values using primary source evidence.
- Confirm commercial usage and trademark status for QARAR and both product marks.
- Select font family and verify Arabic/Latin coverage and license.
- Confirm target Android API, iOS and Xcode versions before generating platform catalogs.
- Obtain actual gameplay screenshots/capture before store art production.

## Change control
Changes to product name, symbol, studio/product relationship, canonical palette or typography require a recorded decision and updated asset manifest. Use a dedicated branch and PR; no direct main edits, auto-merge or release from this design task.
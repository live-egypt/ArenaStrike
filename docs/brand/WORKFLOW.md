# Brand production workflow

```mermaid
flowchart TD
 A[Original QARAR ZIP] --> B[Archive hash + 14 file checks]
 B -->|Pass| C[Source manifest locked]
 B -->|Fail| X[Stop / report mismatch]
 C --> D[Studio + product identity]
 D --> E[Color + type decisions]
 E --> F[Tokens + reusable components]
 F --> G[Product screen families]
 G --> H[Android / iOS / Unity / Web exports]
 H --> I[Contrast, RTL, masks, device QA]
 I --> J[Runtime integration]
 J --> K[CI + design review]
 K -->|Pass| L[Production release]
 K -->|Fail| F
```

## Execution workstreams
1. Source: preserve the original archive, verify every file, keep provenance and license evidence.
2. Identity: QARAR parent mark plus independent product marks; enforce clear space and no-distortion rules.
3. Foundations: color, typography, spacing, radius, iconography, grid, motion and accessibility tokens; publish DTCG JSON/CSS and validate them in CI.
4. Components: button, input, card, navigation, dialog, toast, badge, loading, empty, error and focus states.
5. Product design: game menus, lobby, HUD, inventory, decision flows, results, settings and onboarding.
6. Platform assets: Android adaptive foreground/background/monochrome; Apple unmasked layered AppIcon variants; Unity import presets; web/social exports.
7. Marketing: real store captures, feature graphics, website and social templates.
8. QA: contrast, small-size legibility, RTL, dynamic text, reduced motion, launcher masks and actual device/runtime screenshots.
9. Governance: source hash, export provenance, rights, reviewed PR, CI evidence and release notes.

## Current checkpoint
- Source archive: verified in current execution workspace; not yet committed to GitHub.
- Figma: editable 3-page system with 25 variables, 7 shared UI components and 6 concept screens.
- Contrast: 17/17 selected source-aligned pairs pass the 4.5:1 baseline.
- Runtime/platform export: not yet integrated or validated.

## Release gates
- G0 source verified and committed.
- G1 identity and palette decisions recorded.
- G2 typography license and runtime rendering approved.
- G3 components and product screens complete.
- G4 platform assets validated by native toolchains.
- G5 runtime integration and device evidence complete.
- G6 design/engineering review, CI green and release approval.

A documentation or Figma concept is not evidence that runtime integration is complete. Missing binary source files, screenshots, native validator output or device tests block release.

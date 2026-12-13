# Brand production workflow

```mermaid
flowchart TD
 A[QARAR ZIP source] --> B[Extract 14 original files]
 B --> C[SHA-256, size and dimensions]
 C -->|Pass| D[Verified source archive]
 C -->|Fail| X[Block release and report]
 D --> E[Logo and icon usage review]
 E --> F[Resolve amber roles and licensed typeface]
 F --> G[Design tokens and component library]
 G --> H[Product-specific screens and marketing]
 H --> I[Android / iOS / Unity / Web exports]
 I --> J[RTL, contrast, device and runtime QA]
 J --> K[Design and engineering review]
 K -->|Approved| L[Integrate and release]
 K -->|Changes| G
```

## Workstreams
1. Source control: preserve originals, checksums, provenance and usage rights.
2. Identity: studio/product lockups, logo variants, safe area and minimum-size tests.
3. Color and type: resolve source amber variants; select licensed Arabic/Latin family; document semantic tokens.
4. Design system: spacing, grids, typography, components, variants, interaction states and RTL behavior.
5. Product UI: apply independently to each game's menus, HUD, dialogs, loading and settings.
6. Platform exports: Android adaptive layers and monochrome icon; iOS icon catalog for target Xcode; Unity import settings; web favicons/social cards.
7. Marketing: store listing art, screenshots from real gameplay, social templates and website.
8. QA: contrast, small-size legibility, localization, reduced motion, device screenshots and runtime builds.
9. Governance: PR review, CI, source licensing and release evidence.

## Release gates
- G0 source hashes and dimensions match.
- G1 identity usage, amber roles and font licensing approved.
- G2 components, RTL and accessibility measurements complete.
- G3 actual product screens and store/web assets complete.
- G4 Android/iOS/Unity/Web exports validated on target toolchains.
- G5 human design/engineering approval and CI green.

No gate is complete based only on documentation. Missing source binaries, screenshots, validation reports or approvals are blockers. Do not auto-merge.

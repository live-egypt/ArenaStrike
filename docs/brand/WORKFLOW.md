# Brand production workflow and gates

## End-to-end flow
```mermaid
flowchart TD
 A[Source archive received] --> B[Extract and inventory]
 B --> C[SHA-256 / dimensions / file integrity]
 C -->|Pass| D[Brand source-of-truth]
 C -->|Fail| X[Block and report mismatch]
 D --> E[Logo and icon usage audit]
 E --> F[Resolve amber and typography decisions]
 F --> G[Design tokens and component library]
 G --> H[Product UI / store / web / social layouts]
 H --> I[Platform exports: Android, iOS, Unity, Web]
 I --> J[Visual QA: contrast, RTL, sizes, devices]
 J --> K[Designer + engineering review]
 K -->|Approved| L[Integrate in product]
 K -->|Changes| G
 L --> M[CI asset checks + release evidence]
 M --> N[Production brand release]
```

## Workstreams and deliverables
| Workstream | Required output | Acceptance evidence |
|---|---|---|
| Source integrity | 13 PNG + profile PDF | All hashes/dimensions match manifest |
| Identity | Studio/product logo variants | Contrast, clear-space and no-distortion review |
| Color | Semantic token set | Resolve amber A/B and measured contrast |
| Type | Arabic/Latin family + weights | License, glyph coverage, RTL screenshots |
| UI system | Components and states | Figma/source files plus component QA |
| Product UI | Actual screen layouts | Device-size screenshots and usability review |
| Platform | Android/iOS/Unity/Web exports | Native validators and runtime screenshots |
| Marketing | Store, web and social assets | Platform dimensions and truthful captures |
| Governance | Provenance, licenses, change log | PR review and CI results |

## Gates
- G0 Source verified: archive and every original file hash match.
- G1 Identity locked: logos, clear space, color roles and typeface approved.
- G2 System complete: semantic tokens, RTL, components, states and accessibility measured.
- G3 Product applied: all target screens and marketing surfaces use approved assets.
- G4 Platform verified: native exports validate and actual devices/runtime are checked.
- G5 Release approved: human review, CI green, provenance and licenses complete.

No stage can be marked complete from documentation alone. A missing screenshot, binary, test report or approval is a blocked gate, not an assumed pass.

## PR and branch policy
- Keep each repository independent; no cross-repository code/assets or history merge.
- Work in `brand/production-system-2026-12`; never commit directly to `main`.
- Review diff, run repository CI, then request human review.
- No auto-merge. Merge only after all relevant gates and checks pass.

# Asset Manifest — Supplied QARAR Full Brand Kit

## Package verification
- Archive: `QARAR_Full_Brand_Kit.zip`
- Archive size: 7,603,696 bytes.
- Archive SHA-256: `d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f`
- Contents: 13 PNG files + 1 PDF profile (14 files total).
- PDF: `QARAR_Brand_Profile.pdf`, 8 pages, 5,143,645 bytes.
- All 13 PNGs are opaque RGB, 8-bit truecolor (PNG color type 2); none has an alpha channel.

## Exact source inventory
| File | Dimensions | Bytes | SHA-256 |
|---|---:|---:|---|
| `01_QARAR_Logo_White.png` | 1904×1328 | 305277 | `ba14af91c584d4fcbcae6178ab99d524d8b33ee671a4327ad89a124237d94cdb` |
| `02_QARAR_Logo_Dark.png` | 1920×1280 | 239696 | `3ed4210618951572fe11cfc9163d10bb727122f1207b50fd079f1eb880ff566b` |
| `03_QARAR_Horizontal.png` | 2736×912 | 225853 | `dadba01e7da962fdca938141bd8c7870f25305eb1d851550e6b1a55debdafc45` |
| `04_QARAR_Icon_White.png` | 1600×1600 | 153193 | `bcd3e2562ac4984396727fda53bb8120774c0842a76863a710d46f7499972246` |
| `05_QARAR_Icon_Dark.png` | 1600×1600 | 158540 | `6437a8c3a20bc0a86c7c6e8fda281c2cdffd69458b77a07c55512acc9f418d0c` |
| `06_ArenaStrike_Logo_White.png` | 1920×1280 | 400818 | `e814cfd988f79e705a28266b64e30ede50edf7558e9b6120a63399d2b575da1c` |
| `07_ArenaStrike_Logo_Dark.png` | 1920×1280 | 323743 | `564a8be5f3a3e5af56f037c7d4f66983b1d13881eaf5da1dd4953a2c0c169428` |
| `08_ArenaStrike_Icon_Light.png` | 1600×1600 | 294114 | `a6fbb1bf825b24afd6120c41b5e0d976ff692195908e9da31d9590418904f73b` |
| `09_ArenaStrike_Icon_Dark.png` | 1600×1600 | 208508 | `8a2b21ee59f9dab25adea7a9af5f0747d0f8d45cc47b4bb224870435564e9d94` |
| `10_CostOfStaying_Logo_White.png` | 1920×1280 | 324044 | `316373339f28abc0a1a55683b6d4508b5719370c201226499c4d4253eaef182d` |
| `11_CostOfStaying_Logo_Dark.png` | 1920×1280 | 454789 | `7df05af4ac465696dc400470272023bcd514e0d92833f5045b31e9806cba0562` |
| `12_CostOfStaying_Icon_Light.png` | 1600×1600 | 203145 | `198b5f1cd37cdce966b1824d19a3b1ceaa0fd9cb66b1539e1813bfad92563f68` |
| `13_CostOfStaying_Icon_Dark.png` | 1600×1600 | 254387 | `123120350a7e5c967ac1ab1af0c6bb5febaeda1ac3eeec3cc4c8436b0cc90cf3` |
| `QARAR_Brand_Profile.pdf` | 8 pages | 5143645 | `4cfa9d65bedb4df12ee500795ebe61c605f4e5b04acd44eb2782b2f9f6e9f5b0` |

## Source-derived identity
- QARAR is the umbrella studio; tagline: **Every Decision Has A Price**.
- ArenaStrike: fast competitive arena shooter; lightning / crosshair symbol.
- CostOfStaying: narrative survival game about decision cost, balance and tension; balance scale / coins symbol.
- Keep all three marks distinct. Clear space equals the height of the Q mark.
- Do not stretch, recolor, bevel or alter the tagline. Do not add text to app icons.
- Source colors: `#1A1A1A`, `#E39A1B`, `#D99A1F`, `#FFFFFF`, `#000000`. The PDF lists both amber values without defining separate roles.

## Repository status
The archive and all 14 entries were independently verified in the current execution workspace. This manifest is **not proof that the binary archive is committed to this repository**. Once transferred, commit the original ZIP unchanged to `docs/brand/source/QARAR_Full_Brand_Kit.zip` and run:

```bash
python tools/brand/verify_brand_assets.py docs/brand/source/QARAR_Full_Brand_Kit.zip
```

The verifier checks the archive size/hash, exact 14-member list, each file size/hash, and PNG IHDR dimensions/bit-depth/color-type. Keep originals unchanged; store derivatives separately.

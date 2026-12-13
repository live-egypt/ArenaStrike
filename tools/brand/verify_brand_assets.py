#!/usr/bin/env python3
"""Verify QARAR original brand files by size and SHA-256."""
import hashlib
import sys
from pathlib import Path
EXPECTED = {
    "01_QARAR_Logo_White.png": (305277, "ba14af91c584d4fcbcae6178ab99d524d8b33ee671a4327ad89a124237d94cdb"),
    "02_QARAR_Logo_Dark.png": (239696, "3ed4210618951572fe11cfc9163d10bb727122f1207b50fd079f1eb880ff566b"),
    "03_QARAR_Horizontal.png": (225853, "dadba01e7da962fdca938141bd8c7870f25305eb1d851550e6b1a55debdafc45"),
    "04_QARAR_Icon_White.png": (153193, "bcd3e2562ac4984396727fda53bb8120774c0842a76863a710d46f7499972246"),
    "05_QARAR_Icon_Dark.png": (158540, "6437a8c3a20bc0a86c7c6e8fda281c2cdffd69458b77a07c55512acc9f418d0c"),
    "06_ArenaStrike_Logo_White.png": (400818, "e814cfd988f79e705a28266b64e30ede50edf7558e9b6120a63399d2b575da1c"),
    "07_ArenaStrike_Logo_Dark.png": (323743, "564a8be5f3a3e5af56f037c7d4f66983b1d13881eaf5da1dd4953a2c0c169428"),
    "08_ArenaStrike_Icon_Light.png": (294114, "a6fbb1bf825b24afd6120c41b5e0d976ff692195908e9da31d9590418904f73b"),
    "09_ArenaStrike_Icon_Dark.png": (208508, "8a2b21ee59f9dab25adea7a9af5f0747d0f8d45cc47b4bb224870435564e9d94"),
    "10_CostOfStaying_Logo_White.png": (324044, "316373339f28abc0a1a55683b6d4508b5719370c201226499c4d4253eaef182d"),
    "11_CostOfStaying_Logo_Dark.png": (454789, "7df05af4ac465696dc400470272023bcd514e0d92833f5045b31e9806cba0562"),
    "12_CostOfStaying_Icon_Light.png": (203145, "198b5f1cd37cdcdce966b1824d19a3b1ceaa0fd9cb66b1539e1813bfad92563f68"),
    "13_CostOfStaying_Icon_Dark.png": (254387, "123120350a7e5c967ac1ab1af0c6bb5febaeda1ac3eeec3cc4c8436b0cc90cf3"),
    "QARAR_Brand_Profile.pdf": (5143645, "4cfa9d65bedb4df12ee500795ebe61c605f4e5b04acd44eb2782b2f9f6e9f5b0"),
}
def main():
    root = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("docs/brand/source")
    errors = []
    for name,(size,digest) in EXPECTED.items():
        p = root / name
        if not p.is_file():
            errors.append(f"MISSING {p}")
            continue
        data = p.read_bytes()
        if len(data) != size:
            errors.append(f"SIZE {name}: {len(data)} != {size}")
        got = hashlib.sha256(data).hexdigest()
        if got != digest:
            errors.append(f"SHA256 {name}: {got} != {digest}")
    if errors:
        print("BRAND ASSET CHECK FAILED")
        print("\n".join(errors))
        return 1
    print(f"BRAND ASSET CHECK PASSED: {len(EXPECTED)} original files")
    return 0
if __name__ == "__main__":
    raise SystemExit(main())

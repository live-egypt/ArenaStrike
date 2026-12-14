#!/usr/bin/env python3
"""Verify the original QARAR brand kit from a directory or its immutable ZIP."""
from __future__ import annotations

import hashlib
import struct
import sys
import zipfile
from pathlib import Path

ARCHIVE_SIZE = 7_603_696
ARCHIVE_SHA256 = "d0d8c2ede88bb3d604f153b82aba5084aa534a54acae69553a602645c5f6aa4f"
EXPECTED = {
    "01_QARAR_Logo_White.png": (
        1904,
        1328,
        305277,
        "ba14af91c584d4fcbcae6178ab99d524d8b33ee671a4327ad89a124237d94cdb",
    ),
    "02_QARAR_Logo_Dark.png": (
        1920,
        1280,
        239696,
        "3ed4210618951572fe11cfc9163d10bb727122f1207b50fd079f1eb880ff566b",
    ),
    "03_QARAR_Horizontal.png": (
        2736,
        912,
        225853,
        "dadba01e7da962fdca938141bd8c7870f25305eb1d851550e6b1a55debdafc45",
    ),
    "04_QARAR_Icon_White.png": (
        1600,
        1600,
        153193,
        "bcd3e2562ac4984396727fda53bb8120774c0842a76863a710d46f7499972246",
    ),
    "05_QARAR_Icon_Dark.png": (
        1600,
        1600,
        158540,
        "6437a8c3a20bc0a86c7c6e8fda281c2cdffd69458b77a07c55512acc9f418d0c",
    ),
    "06_ArenaStrike_Logo_White.png": (
        1920,
        1280,
        400818,
        "e814cfd988f79e705a28266b64e30ede50edf7558e9b6120a63399d2b575da1c",
    ),
    "07_ArenaStrike_Logo_Dark.png": (
        1920,
        1280,
        323743,
        "564a8be5f3a3e5af56f037c7d4f66983b1d13881eaf5da1dd4953a2c0c169428",
    ),
    "08_ArenaStrike_Icon_Light.png": (
        1600,
        1600,
        294114,
        "a6fbb1bf825b24afd6120c41b5e0d976ff692195908e9da31d9590418904f73b",
    ),
    "09_ArenaStrike_Icon_Dark.png": (
        1600,
        1600,
        208508,
        "8a2b21ee59f9dab25adea7a9af5f0747d0f8d45cc47b4bb224870435564e9d94",
    ),
    "10_CostOfStaying_Logo_White.png": (
        1920,
        1280,
        324044,
        "316373339f28abc0a1a55683b6d4508b5719370c201226499c4d4253eaef182d",
    ),
    "11_CostOfStaying_Logo_Dark.png": (
        1920,
        1280,
        454789,
        "7df05af4ac465696dc400470272023bcd514e0d92833f5045b31e9806cba0562",
    ),
    "12_CostOfStaying_Icon_Light.png": (
        1600,
        1600,
        203145,
        "198b5f1cd37cdce966b1824d19a3b1ceaa0fd9cb66b1539e1813bfad92563f68",
    ),
    "13_CostOfStaying_Icon_Dark.png": (
        1600,
        1600,
        254387,
        "123120350a7e5c967ac1ab1af0c6bb5febaeda1ac3eeec3cc4c8436b0cc90cf3",
    ),
    "QARAR_Brand_Profile.pdf": (
        0,
        0,
        5143645,
        "4cfa9d65bedb4df12ee500795ebe61c605f4e5b04acd44eb2782b2f9f6e9f5b0",
    ),
}


def png_metadata(data: bytes) -> tuple[int, int, int, int] | None:
    """Return PNG width, height, bit depth and color type from its IHDR."""
    if (
        len(data) < 26
        or data[:8] != b"\x89PNG\r\n\x1a\n"
        or data[12:16] != b"IHDR"
    ):
        return None
    width, height = struct.unpack(">II", data[16:24])
    return width, height, data[24], data[25]


def read_asset(
    root: Path, archive: zipfile.ZipFile | None, name: str
) -> bytes | None:
    """Read one expected file from a ZIP archive or extracted source directory."""
    if archive is not None:
        try:
            return archive.read(name)
        except KeyError:
            return None
    path = root / name
    return path.read_bytes() if path.is_file() else None


def main() -> int:
    source = (
        Path(sys.argv[1])
        if len(sys.argv) > 1
        else Path("docs/brand/source/QARAR_Full_Brand_Kit.zip")
    )
    failures: list[str] = []
    archive: zipfile.ZipFile | None = None

    if source.is_file():
        if not zipfile.is_zipfile(source):
            print(f"BRAND SOURCE VERIFICATION FAILED: not a ZIP archive: {source}")
            return 1
        archive_size = source.stat().st_size
        archive_hash = hashlib.sha256(source.read_bytes()).hexdigest()
        if archive_size != ARCHIVE_SIZE:
            failures.append(
                f"ARCHIVE SIZE: expected {ARCHIVE_SIZE}, got {archive_size}"
            )
        if archive_hash != ARCHIVE_SHA256:
            failures.append(
                f"ARCHIVE SHA256: expected {ARCHIVE_SHA256}, got {archive_hash}"
            )
        archive = zipfile.ZipFile(source)
        actual_names = set(archive.namelist())
        expected_names = set(EXPECTED)
        failures.extend(
            f"MISSING: {name}" for name in sorted(expected_names - actual_names)
        )
        failures.extend(
            f"UNEXPECTED: {name}" for name in sorted(actual_names - expected_names)
        )
        root = Path(".")
    elif source.is_dir():
        root = source
    else:
        print(f"BRAND SOURCE VERIFICATION FAILED: source not found: {source}")
        return 1

    for name, (width, height, expected_size, expected_hash) in EXPECTED.items():
        data = read_asset(root, archive, name)
        if data is None:
            if archive is None:
                failures.append(f"MISSING: {name}")
            continue
        if len(data) != expected_size:
            failures.append(f"SIZE: {name}: expected {expected_size}, got {len(data)}")
        digest = hashlib.sha256(data).hexdigest()
        if digest != expected_hash:
            failures.append(f"SHA256: {name}: expected {expected_hash}, got {digest}")
        if name.endswith(".png"):
            actual = png_metadata(data)
            expected = (width, height, 8, 2)
            if actual != expected:
                failures.append(f"PNG IHDR: {name}: expected {expected}, got {actual}")

    if archive is not None:
        archive.close()
    if failures:
        print("BRAND SOURCE VERIFICATION FAILED")
        for failure in failures:
            print(f"- {failure}")
        return 1
    print(f"BRAND SOURCE VERIFICATION PASSED: {len(EXPECTED)} files")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

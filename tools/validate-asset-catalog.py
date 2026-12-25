#!/usr/bin/env python3
"""Validate the ArenaStrike concept asset catalog using only Python's standard library."""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CATALOG = ROOT / "UnityClient" / "Assets" / "AssetCatalog" / "arenastrike.asset-catalog.json"
ALLOWED_CATEGORIES = {
    "character", "outfit", "footwear", "headgear", "equipment",
    "architecture", "environment", "vehicle", "geometry", "prop",
}
AXES = {"power", "mobility", "defense", "resolve", "awareness", "utility"}


def fail(message: str) -> None:
    print(f"ASSET CATALOG FAIL: {message}", file=sys.stderr)
    raise SystemExit(1)


def main() -> int:
    try:
        data = json.loads(CATALOG.read_text(encoding="utf-8"))
    except FileNotFoundError:
        fail(f"catalog not found: {CATALOG.relative_to(ROOT)}")
    except json.JSONDecodeError as exc:
        fail(f"invalid JSON at line {exc.lineno}, column {exc.colno}: {exc.msg}")

    if data.get("schema") != "arenastrike.asset-catalog/v1":
        fail("unsupported or missing catalog schema")
    if data.get("designPolicy", {}).get("gameplayEffectsEnabled") is not False:
        fail("concept catalog must not enable gameplay effects")
    if data.get("designPolicy", {}).get("originalIdentityRequired") is not True:
        fail("original identity policy must be enabled")

    assets = data.get("assets")
    if not isinstance(assets, list) or len(assets) < 24:
        fail("expected at least 24 concept records")

    seen: set[str] = set()
    for index, asset in enumerate(assets):
        if not isinstance(asset, dict):
            fail(f"asset at index {index} is not an object")
        asset_id = asset.get("id")
        if not isinstance(asset_id, str) or not re.fullmatch(r"[A-Z]{2,6}-[0-9]{3}", asset_id):
            fail(f"invalid stable asset id at index {index}: {asset_id!r}")
        if asset_id in seen:
            fail(f"duplicate asset id: {asset_id}")
        seen.add(asset_id)

        if asset.get("category") not in ALLOWED_CATEGORIES:
            fail(f"{asset_id}: unsupported category")
        if asset.get("productionState") != "concept-only":
            fail(f"{asset_id}: concept seed must not claim production approval")
        design = asset.get("design")
        if not isinstance(design, dict) or not design.get("description") or not design.get("silhouette"):
            fail(f"{asset_id}: missing design description or silhouette")
        if not isinstance(design.get("palette"), list) or not design["palette"]:
            fail(f"{asset_id}: palette must be a non-empty list")
        if not isinstance(design.get("materials"), list) or not design["materials"]:
            fail(f"{asset_id}: materials must be a non-empty list")

        axes = asset.get("designAxes")
        if not isinstance(axes, dict) or set(axes) != AXES:
            fail(f"{asset_id}: designAxes must contain exactly {sorted(AXES)}")
        if any(type(value) is not int or value < 0 or value > 5 for value in axes.values()):
            fail(f"{asset_id}: designAxes values must be integers from 0 to 5")
        if asset.get("runtimeEffects") != []:
            fail(f"{asset_id}: concept assets may not define runtime gameplay effects")

        provenance = asset.get("provenance")
        if not isinstance(provenance, dict) or provenance.get("kind") != "original_concept_brief":
            fail(f"{asset_id}: missing concept provenance")
        if provenance.get("licenseStatus") != "pending_asset_creation":
            fail(f"{asset_id}: concept provenance must keep asset license pending")

    dimensions = data.get("variantSystem", {}).get("dimensions")
    if not isinstance(dimensions, dict) or not dimensions:
        fail("variant dimensions are missing")
    upper_bound = 1
    for name, values in dimensions.items():
        if not isinstance(values, list) or not values or len(values) != len(set(values)):
            fail(f"variant dimension {name!r} must contain unique, non-empty values")
        upper_bound *= len(values)
    if data["variantSystem"].get("declaredCombinationUpperBound") != upper_bound:
        fail("declared variant upper bound does not match dimension cardinalities")

    print(f"ASSET CATALOG PASS: {len(assets)} concept records; {upper_bound:,} theoretical combinations before compatibility filtering.")
    print("ASSET CATALOG NOTE: concept metadata only; no 3D/audio production assets or gameplay effects are implied.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

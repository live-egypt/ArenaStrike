#!/usr/bin/env python3
"""Validate the repository's DTCG 2025.10 brand token export."""

from __future__ import annotations

import json
import re
from pathlib import Path
from typing import Any

TOKEN_FILE = Path("docs/brand/TOKENS.json")
SCHEMA = "https://www.designtokens.org/schemas/2025.10/format.json"
ALLOWED_TYPES = {"color", "fontFamily", "dimension"}


def fail(message: str) -> None:
    raise SystemExit(f"BRAND TOKEN VERIFICATION FAILED: {message}")


def walk(
    node: Any, inherited_type: str | None = None, path: str = ""
) -> list[tuple[str, str, Any]]:
    if not isinstance(node, dict):
        fail(f"{path or '<root>'}: groups and tokens must be JSON objects")
    current_type = node.get("$type", inherited_type)
    if "$value" in node:
        token_type = node.get("$type", inherited_type)
        if token_type not in ALLOWED_TYPES:
            fail(f"{path}: missing or unsupported token type {token_type!r}")
        return [(path, token_type, node["$value"])]
    found: list[tuple[str, str, Any]] = []
    for key, value in node.items():
        if key.startswith("$"):
            if key not in {
                "$schema",
                "$extensions",
                "$description",
                "$type",
                "$deprecated",
            }:
                fail(f"{path}: unsupported group property {key}")
            continue
        child_path = f"{path}.{key}" if path else key
        found.extend(walk(value, current_type, child_path))
    return found


def main() -> int:
    if not TOKEN_FILE.is_file():
        fail(f"missing {TOKEN_FILE}")
    try:
        data = json.loads(TOKEN_FILE.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as error:
        fail(f"cannot parse JSON: {error}")
    if data.get("$schema") != SCHEMA:
        fail(f"expected DTCG schema {SCHEMA}")
    extension = data.get("$extensions", {}).get("org.qarar.brand", {})
    if extension.get("studio") != "QARAR":
        fail("missing QARAR studio metadata")
    if extension.get("product") not in {"ArenaStrike", "CostOfStaying"}:
        fail("unexpected product metadata")
    if not re.fullmatch(r"[0-9a-f]{64}", str(extension.get("sourceArchiveSha256", ""))):
        fail("source archive SHA-256 metadata is invalid")

    tokens = walk(
        {key: value for key, value in data.items() if not key.startswith("$")}
    )
    if len(tokens) != 27:
        fail(f"expected 27 tokens, found {len(tokens)}")
    for path, token_type, value in tokens:
        if token_type == "color":
            if not isinstance(value, dict) or value.get("colorSpace") != "srgb":
                fail(f"{path}: color must use srgb components")
            components = value.get("components")
            if not isinstance(components, list) or len(components) != 3:
                fail(f"{path}: expected three sRGB components")
            if any(
                not isinstance(c, (int, float)) or not 0 <= c <= 1 for c in components
            ):
                fail(f"{path}: sRGB components must be between 0 and 1")
            hex_value = value.get("hex")
            if not isinstance(hex_value, str) or not re.fullmatch(
                r"#[0-9A-Fa-f]{6}", hex_value
            ):
                fail(f"{path}: expected #RRGGBB hex")
            derived = "#" + "".join(f"{round(c * 255):02X}" for c in components)
            if derived.lower() != hex_value.lower():
                fail(f"{path}: hex and sRGB components disagree")
        elif token_type == "fontFamily":
            if not isinstance(value, str) or not value.strip():
                fail(f"{path}: fontFamily must be a non-empty string")
        elif token_type == "dimension":
            if (
                not isinstance(value, dict)
                or not isinstance(value.get("value"), (int, float))
                or value.get("value") <= 0
                or value.get("unit") != "px"
            ):
                fail(f"{path}: dimension must be a positive px value")

    print(f"BRAND TOKEN VERIFICATION PASSED: {len(tokens)} DTCG 2025.10 tokens")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

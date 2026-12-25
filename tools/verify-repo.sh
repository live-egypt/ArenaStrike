#!/usr/bin/env bash
# Repository invariants. Keep this check deterministic and avoid matching comments.
set -euo pipefail
cd "$(dirname "$0")/.."
python3 tools/verify-repo.py

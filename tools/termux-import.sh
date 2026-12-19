#!/data/data/com.termux/files/usr/bin/bash
set -Eeuo pipefail

REPO_URL="${ARENASTRIKE_REPO_URL:-https://github.com/live-egypt/ArenaStrike.git}"
# The source import (PR #4) is merged; the temporary migration branch is gone.
# Default to the canonical integration branch; override with ARENASTRIKE_BRANCH.
BRANCH="${ARENASTRIKE_BRANCH:-main}"
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
TMP="$(mktemp -d "${TMPDIR:-$PREFIX/tmp}/arenastrike-import.XXXXXX")"
cleanup() { rm -rf "$TMP"; }
trap cleanup EXIT

for cmd in git tar cp find; do
  command -v "$cmd" >/dev/null 2>&1 || {
    echo "Missing command: $cmd"
    echo "Install in Termux: pkg install git"
    exit 2
  }
done

case "$REPO_URL" in
  https://github.com/live-egypt/ArenaStrike.git|git@github.com:live-egypt/ArenaStrike.git) ;;
  *) echo "Refusing unexpected repository URL: $REPO_URL"; exit 2 ;;
esac

if [ -d "$ROOT/.git" ]; then
  echo "Run this script from the extracted ArenaStrike source package, not inside an existing git checkout."
  exit 2
fi

echo "[1/7] Cloning repository..."
git clone "$REPO_URL" "$TMP/repo"
cd "$TMP/repo"

echo "[2/7] Checking remote and branch..."
git remote get-url origin | grep -qE 'github.com[:/]live-egypt/ArenaStrike(\.git)?$' || {
  echo "Origin does not match the expected repository."; exit 3;
}
git fetch origin
git switch -c "$BRANCH" origin/main

echo "[3/7] Importing source while preserving existing remote workflows..."
# Copy all project files except Git metadata and workflows. This preserves the
# existing security workflows on main and avoids replacing them blindly.
tar -C "$ROOT" --exclude='./.git' --exclude='./.github/workflows' -cf - . | tar -C "$TMP/repo" -xf -

# Add the project's workflows under unique names; do not overwrite remote files.
mkdir -p .github/workflows
for f in "$ROOT"/.github/workflows/*.yml "$ROOT"/.github/workflows/*.yaml; do
  [ -f "$f" ] || continue
  base="$(basename "$f")"
  target=".github/workflows/arenastrike-${base}"
  if [ -e "$target" ]; then
    echo "Workflow target already exists, refusing overwrite: $target"
    exit 4
  fi
  cp "$f" "$target"
done

echo "[4/7] Checking source tree..."
test -f README.md
test -f ArenaStrike.sln
test -d src/ArenaStrike.Core
test -d src/ArenaStrike.Server
test -d tests/ArenaStrike.Tests
test -f UnityClient/Packages/manifest.json

echo "[5/7] Reviewing staged changes..."
git add -A
git diff --cached --check
git status --short

echo
echo "Review the staged changes above."
read -r -p "Commit and push branch $BRANCH? Type PUSH to continue: " answer
[ "$answer" = "PUSH" ] || { echo "Cancelled. No commit or push performed."; exit 0; }

echo "[6/7] Committing..."
git -c user.name="ArenaStrike Import" -c user.email="noreply@users.noreply.github.com" \
  commit -m "Import ArenaStrike Phase 2 reviewed source"

echo "[7/7] Pushing review branch..."
git push -u origin "$BRANCH"

echo
echo "Import branch pushed successfully:"
echo "https://github.com/live-egypt/ArenaStrike/tree/$BRANCH"
echo "Open a pull request against main after reviewing the diff."

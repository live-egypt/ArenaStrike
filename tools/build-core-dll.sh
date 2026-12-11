#!/usr/bin/env bash
# Build ArenaStrike.Core.dll for Unity. See UnityClient/Assets/Plugins/README.md.
set -euo pipefail
cd "$(dirname "$0")/.."
build_tmp=$(mktemp -d)
trap 'rm -rf "$build_tmp"' EXIT
dotnet build src/ArenaStrike.Core/ArenaStrike.Core.csproj -c Release -o "$build_tmp" --nologo
cp "$build_tmp/ArenaStrike.Core.dll" UnityClient/Assets/Plugins/ArenaStrike.Core.dll
echo "Built UnityClient/Assets/Plugins/ArenaStrike.Core.dll"
echo "Open Unity: it will generate ArenaStrike.Core.dll.meta on first import."

#!/usr/bin/env bash
# Build ArenaStrike.Core.dll for Unity. See UnityClient/Assets/Plugins/README.md.
set -euo pipefail
cd "$(dirname "$0")/.."
dotnet build src/ArenaStrike.Core/ArenaStrike.Core.csproj -c Release -o UnityClient/Assets/Plugins --nologo
echo "Built UnityClient/Assets/Plugins/ArenaStrike.Core.dll"
echo "Open Unity: it will generate ArenaStrike.Core.dll.meta on first import."

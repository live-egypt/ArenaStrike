# Build ArenaStrike.Core.dll for Unity. See UnityClient/Assets/Plugins/README.md.
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
dotnet build src/ArenaStrike.Core/ArenaStrike.Core.csproj -c Release -o UnityClient/Assets/Plugins --nologo
Write-Host "Built UnityClient/Assets/Plugins/ArenaStrike.Core.dll"
Write-Host "Open Unity: it will generate ArenaStrike.Core.dll.meta on first import."

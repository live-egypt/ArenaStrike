# Plugins

`ArenaStrike.Core.dll` is GENERATED, never committed.

Build it before opening Unity:

- Windows (PowerShell): `.\tools\build-core-dll.ps1`
- macOS / Linux (bash): `bash tools/build-core-dll.sh`

The script builds `src/ArenaStrike.Core` (netstandard2.0, C# 9) and
copies the DLL here. Unity generates the `.dll.meta` file on first import.

Why a DLL instead of copying Core source into Assets?
One source of truth. `src/ArenaStrike.Core` is the only copy of the
simulation. Copying it into `Assets/` would create a second copy that
drifts. The DLL is a build artifact, not source. See docs/DECISIONS.md ADR-002.

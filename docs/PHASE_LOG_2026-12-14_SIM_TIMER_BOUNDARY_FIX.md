# Phase Log — Simulation Timer Boundary Correction

**Date:** 2026-12-14  
**Repository:** live-egypt/ArenaStrike  
**PR:** #39 — `fix/sim-core-review-fixes`  
**Scope:** deterministic Core match-timer cadence only.

## Finding

The match timer used `state.Tick >= GameConfig.MatchDurationTicks`. `GameState.Tick` is monotonic and is not reset when a match ends. Consequently, after the first time-based reset, the predicate remained true on every later tick and repeatedly reset the match.

## Change

- Replaced the persistent `>=` predicate with a duration-boundary predicate using the monotonic tick modulo `MatchDurationTicks`.
- Kept the tick monotonic and avoided introducing another timer field or changing the wire protocol.
- Extended `MatchRulesTests.MatchEnds_ByTime_EvenWhenNobodyReachesScoreLimit` to assert:
  - the first reset occurs at the first duration boundary;
  - the next tick does not reset the match again;
  - the next reset occurs exactly at the second duration boundary.
- Updated `docs/IMPROVEMENT_ROADMAP.md`.

## Files changed

- `src/ArenaStrike.Core/Simulation.cs`
- `tests/ArenaStrike.Tests/MatchRulesTests.cs`
- `docs/IMPROVEMENT_ROADMAP.md`

## Verification

- **PASS:** source-level review confirms the tick remains monotonic and the time predicate is boundary-based.
- **NOT RUN:** local .NET build and NUnit tests in this execution environment.
- **NOT VERIFIED:** TDD red phase; the regression test was added after the implementation change, and no pre-fix failing run was captured. Do not treat the test as a completed red-green cycle.
- **PENDING:** exact-head GitHub Actions .NET CI, invariants and smoke tests.
- **NOT RUN:** Unity/IL2CPP cross-runtime deterministic replay.
- **NOT RUN:** specialist simulation review.

## Risks and constraints

- This preserves the earlier PR #14 behavior: timeout is evaluated at global simulation tick multiples of `MatchDurationTicks`; a score-triggered reset does not restart that timer.
- The product rule does not yet explicitly state whether the 180-second clock is global or restarts after every score reset. If per-round timing is intended, the Core state needs a deterministic round-start tick carried through `CopyFrom`, snapshots and replay; the current v1 protocol is documented as frozen. Treat that as a separate design decision, not an incidental fix.
- Pause/resume or independently started match lifecycle would likewise require explicit deterministic timer state and protocol/replay review.
- No changes were made to authority boundaries, networking, dependencies, secrets, infrastructure, merge state or release configuration.

## Acceptance criteria

- Match reset occurs at each global full-duration tick boundary, not on every tick after the first boundary; score-reset timer restart semantics remain an explicit open design question.
- Score-triggered reset behavior remains unchanged.
- .NET tests, repository invariants and real-server smoke pass on the exact PR head.
- Cross-runtime replay and qualified specialist review remain required before release readiness.

## Next step

Review exact-head CI results and request a simulation specialist review of the match lifecycle and timer semantics.

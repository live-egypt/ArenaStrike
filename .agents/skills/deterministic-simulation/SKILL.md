---
name: deterministic-simulation
description: Design, change, test, and review ArenaStrike.Core deterministic integer simulation, replay, state hashing, and .NET-to-Unity IL2CPP parity.
---

# Deterministic simulation

## Trigger

Use for any change to `ArenaStrike.Core`, game rules, movement, collision, combat calculations, deterministic random generation, replay, state serialization, or client prediction that consumes Core state.

## Mandatory constraints

- Read `AGENTS.md` and `docs/DECISIONS.md` first. Do not create a competing architecture authority.
- Core uses deterministic integer arithmetic only. Do not introduce float/double/decimal, wall-clock reads, Unity APIs, sockets, rendering, external SDKs, async/thread scheduling, or unordered iteration into deterministic paths.
- Preserve one simulation authority, one tick owner, and one wire serializer.
- Unity never decides authoritative damage, hits, kills, ammunition, or final outcomes.
- Do not add fixed-point libraries, physics engines, RNG packages, or networking dependencies without an approved ADR.
- Define overflow, rounding, saturation, coordinate units, and tick semantics explicitly. Do not rely on runtime-specific overflow behavior.

## Workflow

1. Identify the exact state transition and its invariants before editing.
2. Capture a minimal deterministic reproduction: seed, config, initial state, ordered inputs, and expected invariant.
3. Write a failing regression test first. Include boundary values and adversarial inputs.
4. Make the smallest change in Core; keep presentation and transport concerns outside it.
5. Run unit, property/invariant, replay, and repository verification tests.
6. Compare deterministic state hashes across .NET and Unity IL2CPP using the same replay corpus and configuration.
7. If hashes differ, locate the first divergent tick and report the input/state diff; do not accept visual similarity as parity.
8. Review serialization order, collection iteration, integer overflow, and platform/compiler behavior.

## Required evidence

Record commit SHA, runtime/editor/compiler versions, seed/config/replay identifier, test command and exit status, number of cases, first divergent tick if any, and links to exact-head CI. Keep .NET, Unity Editor, and IL2CPP outcomes separate.

## Stop conditions

Stop and mark BLOCKED if the required Unity/IL2CPP runtime is unavailable, the relevant ADR is missing, a test cannot reproduce the defect, or an overlapping PR owns the target files. Do not weaken invariants to make a test pass.

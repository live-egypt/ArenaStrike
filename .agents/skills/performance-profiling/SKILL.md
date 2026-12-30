---
name: performance-profiling
description: Measure ArenaStrike server, deterministic simulation, network and Unity mobile performance before proposing optimizations.
---

# Performance profiling

## Trigger

Use for CPU/GPU, tick timing, frame time, memory, GC, network bandwidth, queue pressure, battery, thermal, startup, or capacity work.

## Rules

- Measure before optimizing. Capture a baseline and repeatable workload first.
- Do not add Jobs/Burst/DOTS, a new networking stack, compression, caching, or dependencies without measured evidence and an ADR when architectural.
- Preserve deterministic Core semantics. Any optimization in Core must pass the same replay/hash corpus.
- Avoid changing multiple performance variables in one experiment.
- Report p50/p95/p99 and worst-case where meaningful, not averages alone.

## Measurement protocol

1. Define device/server hardware, OS, build configuration, editor/runtime versions, scene/map, player count, tick rate, network profile and workload duration.
2. Warm up and repeat runs; separate cold start from steady state.
3. Capture server tick duration/jitter, CPU, memory, allocations, queue depth/drops, active connections and bytes per second.
4. Capture Unity CPU/GPU frame time, 1% lows, GC allocations, managed/native memory, draw calls, batches and asset sizes.
5. On physical devices capture thermal state, battery/power trend, background/resume behavior and sustained performance.
6. Test latency, jitter, packet loss, bandwidth limits, slow readers, reconnect storms and soak duration.
7. Compare against a declared budget and prior baseline; preserve raw data and scripts.
8. Explain regressions and confidence; do not cherry-pick a favorable run.

## Acceptance

A performance change passes only when:
- Correctness and deterministic replay remain PASS.
- The targeted metric improves beyond measurement noise.
- No critical secondary metric regresses beyond its budget.
- Results are reproducible on the target device/runtime.
- Build size, memory, battery and thermal impact are considered.

## Required evidence

Store workload definition, raw measurements, summary percentiles, device/runtime metadata, commit SHA, comparison method and test artifacts. If physical hardware or profiling tooling is unavailable, mark device performance NOT RUN or BLOCKED; do not substitute a guessed FPS target.

## Stop conditions

Stop and mark BLOCKED when no reproducible baseline or target workload exists, required profiling hardware/tooling is unavailable, a proposed optimization changes deterministic behavior, or the change would add an architectural dependency without an approved ADR. Do not claim an improvement from unrepeatable or average-only measurements.

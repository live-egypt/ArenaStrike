---
name: gameplay-ai-qa
description: Design deterministic and fair ArenaStrike bot, spawn, navigation, combat, and gameplay-balance validation.
---

# Gameplay AI and QA

## Trigger

Use for BotBrain, Aggressor/Flanker/Guardian roles, aiming, evasion, obstacle detours, spawn selection, navigation, weapons, combat tuning or match balance.

## Constraints

- Gameplay decisions that affect authoritative outcomes execute in Core/Server according to the existing architecture.
- Preserve integer-only deterministic behavior in Core; no Unity navigation or wall-clock/random APIs in authoritative paths.
- Do not optimize for bots alone. A behavior that improves bot metrics may still harm human fairness/readability.
- Never let a bot bypass collision, spawn, weapon, cooldown, ammo, or validation rules.

## Scenario design

For each behavior, define:
- Map geometry, obstacle layout, spawn cells, player radius and safe margins.
- Bot role, skill profile, initial state, deterministic seed and tick sequence.
- Threat/target position, line of sight, projectile speed and collision assumptions.
- Expected action and prohibited outcomes.
- Edge cases: no safe path, both dodge exits blocked, full spawn occupancy, boundary positions, simultaneous events and stale target data.

## Test layers

1. Unit tests for pure decisions and state transitions.
2. Property/invariant tests for bounds, obstacle clearance, spawn separation, legal weapons and cooldowns.
3. Deterministic scenario replay with fixed seeds and state hashes.
4. Multi-agent soak tests with per-tick assertions, not only final state.
5. Human-playtest protocol for readability, perceived fairness and balance; record sample size and limitations.
6. Statistical balance analysis across role/map/weapon/skill cohorts. Avoid claims from tiny samples.

## Acceptance

- No movement through cover or outside legal arena bounds.
- Spawn positions satisfy every configured clearance/separation rule; if no safe position exists, fail closed using the documented policy.
- Evasion never silently chooses a blocked exit.
- Aim and projectile behavior remain deterministic and respect occlusion/cooldowns.
- Results are reproducible from seed/config/input replay.
- Human-playtest conclusions are separated from automated bot metrics.

## Required evidence

Record exact SHA, scenario IDs, seeds, tick count, invariant counts, test command/results, replay artifacts and playtest methodology. Request gameplay/simulation specialist review for changes affecting competitive fairness.

## Stop conditions

Stop and mark BLOCKED if the scenario cannot be reproduced, map/collision assumptions are missing, an authoritative invariant conflicts with the requested bot behavior, or an open PR owns the affected Core/Server/Unity paths. Do not tune around or bypass collision, spawn, cooldown, ammo, or server-authority rules.

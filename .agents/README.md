# ArenaStrike Agent Skills

This directory contains repository-owned, tool-neutral skills for agents working on ArenaStrike. It is deliberately separate from game runtime code and does not install packages, plugins, editor extensions, or services.

## Start here

0. Follow [the end-to-end execution workflow and engineering gates](../docs/AGENT_EXECUTION_WORKFLOW.md) for phase sequencing, PR dependency management, specialist review, and branch convergence.

1. Read the repository-root `AGENTS.md`.
2. Read `docs/DECISIONS.md`; it is the sole architecture decision authority.
3. Read the relevant roadmap and runbook sections.
4. Select the smallest applicable skill from `skills/`.
5. Complete the repository preflight and overlap check before writing.
6. Work on a task branch and submit a focused PR. Never write to `main`.

## Skill format and portability

Each skill is an Agent Skills-compatible `SKILL.md` with YAML frontmatter (`name`, `description`) and explicit workflow, constraints, evidence, and stop conditions. Skills are instructions, not executable tools. A skill is usable only when the current agent can read it and has the required tools and permissions.

The primary location is `.agents/skills/<skill-name>/SKILL.md`. Do not duplicate the same skill into provider-specific directories unless a tested adapter is needed. If an adapter is later added, it must link to this canonical source rather than fork its requirements.

## Current curated skills

| Skill | Use when |
|---|---|
| `deterministic-simulation` | Core rules, integer math, replay, state hashes, cross-runtime parity |
| `websocket-protocol-security` | Server ingress, WebSocket framing, lifecycle, limits, abuse resistance |
| `ci-supply-chain-security` | GitHub Actions, permissions, artifact provenance, dependency/workflow security |
| `tdd-systematic-debugging` | Reproducing and fixing defects with regression tests |
| `verification-before-done` | Any task before claiming completion or acceptance |
| `unity-mobile-validation` | Unity Editor, Android IL2CPP, iOS export, device validation |
| `performance-profiling` | CPU/GPU/frame time/GC/memory/network/thermal measurement |
| `gameplay-ai-qa` | Bot behavior, spawn, navigation, combat fairness and balance |

## Evaluation

Use `SKILL_EVALUATION_PLAN.md` before declaring a skill effective. A file existing or parsing is not proof that an agent follows it. Record scenario-level evidence, negative tests, reviewer findings, and tool limitations. Untested skills remain ADOPTED (instruction) only, not TASK_VERIFIED.

## Important boundaries

- Skills cannot authorize merge, release, deployment, infrastructure changes, secret handling, or policy bypass.
- Never treat a provider listing, model output, generated artifact, or agent statement as proof of execution.
- Never weaken assertions, suppress scanner findings, or modify a protected/reviewed PR branch to force a green result.
- Core remains deterministic and integer-only; Server remains authoritative; Unity remains presentation/input/prediction only.
- New dependencies, networking frameworks, serializers, simulation engines, or backend services require an ADR before adoption.
- A producer cannot independently accept its own high-risk output.

## Status vocabulary

Use exactly: `PASS`, `FAIL`, `BLOCKED`, `NOT RUN`. Record evidence against the exact commit SHA. A successful tool invocation is not necessarily a clean scan or successful product validation.

# ArenaStrike Integration System

**Status:** Initial repository integration baseline  
**Date:** 2026-12-14  
**Repository:** live-egypt/ArenaStrike  
**Baseline:** main at 4625e41ffaae3d8071335fe8cc454e3e9f2ff800  
**Branch:** docs/integration-registry-20261214  
**Architecture authority:** ../DECISIONS.md

## Purpose
This directory is the repository-owned control plane for ChatGPT tools, external plugins, specialist skills, agents, research sources, asset pipelines and verification workflows used to develop ArenaStrike.

It records capabilities and evidence. It does not install software into the game, grant provider permissions, create external accounts, or imply that a provider accepted or completed a task.

## Documents
- TOOL_REGISTRY.md: discovered capabilities, connection/authorization distinctions, evidence and restrictions.
- PLUGIN_CAPABILITY_MATRIX.md: which tool families fit each engineering workstream.
- SKILLS_CATALOG.md: relevant installed skill instructions and when they must be loaded.
- AGENT_WORKFLOWS.md: bounded work packages, hand-offs, review independence and approval gates.
- INTEGRATION_TEST_PLAN.md: how to verify integrations and their outputs without weakening game or CI boundaries.
- ../PHASE_LOG_2026-12-14_INTEGRATION_REGISTRY.md: scope, files, checks and outstanding risks.

## Status vocabulary
Every provider is tracked independently as:
DISCOVERED → INSTALLED → CONNECTED → AUTHORIZED → CALLABLE → TASK_VERIFIED

A state is not inferred from a previous state. A tool appearing in the current ChatGPT tool catalog proves discoverability/callability at the harness level, not OAuth connection to a provider account or permission to mutate ArenaStrike.

Use NOT VERIFIED, NOT CONNECTED, NOT AUTHORIZED, BLOCKED, and NOT RUN explicitly. Never use a generic “integrated” label without the evidence required for the specific layer.

## Non-negotiable boundaries
1. docs/DECISIONS.md is the only architecture decision record.
2. No new game runtime package, SDK, networking framework, serializer, backend service, database, analytics service or hosting provider without an ADR and required approval.
3. ArenaStrike.Core remains deterministic, integer-only and free of Unity/network/service APIs.
4. ArenaStrike.Server remains the sole gameplay authority.
5. UnityClient may present, predict local movement and interpolate; it never decides final combat outcomes.
6. No tool may merge, release, deploy, alter infrastructure, rotate secrets or bypass gates.
7. External/generated output is untrusted until provenance, license, technical validation and independent review pass.
8. Cost ceiling remains USD 0 unless the owner explicitly approves a numeric budget. No paid generation, fabrication, procurement or hosted execution is implied.

## Canonical evidence
Repository source, commits, PR reviews, exact-SHA GitHub Actions runs, test logs, asset checksums and dated phase logs are evidence. Chat availability, provider marketing pages, generated previews and a successful scan process are not acceptance evidence by themselves.

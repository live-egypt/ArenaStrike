# Phase Log — Strict Wire JSON Parser Hardening

**Date:** 2026-12-22  
**Repository:** live-egypt/ArenaStrike  
**PR:** #57 — `vibe/core-wire-hardening-56548c`  
**Scope:** Core wire decoder validation only; no protocol schema or dependency change.

## Goal

Reject malformed JSON envelopes and prevent nested or duplicate properties from shadowing protocol fields.

## Findings

- The previous envelope scanner counted object and array delimiters independently. Mismatched nesting could balance both counters and be accepted.
- Field lookup searched the entire JSON text, so a nested `v` or `type` property could be mistaken for a root protocol field.
- Duplicate root fields were ambiguous because the first matching property won.
- The prior scanner checked envelope delimiters but did not validate the complete JSON grammar; malformed unknown properties could be ignored.

## Changes

- Replaced the delimiter-only scan with a bounded JSON grammar validator (maximum 64 nested containers).
- Validate object/array matching, quoted property names, strings and escapes, control characters, JSON number grammar, literals, commas/colons, and trailing input.
- Resolve protocol fields only from the root object and reject duplicate root properties for each consumed field.
- Added regression tests for mismatched delimiters, nested-field shadowing, duplicate keys, malformed unknown fields, moderate nesting, and excessive nesting.
- No new package, serializer, protocol field, or network dependency was introduced.

## Files changed

- `src/ArenaStrike.Core/Wire.cs`
- `tests/ArenaStrike.Tests/WireRobustnessTests.cs`
- `docs/IMPROVEMENT_ROADMAP.md`
- `docs/AI_USAGE_LOG.md`
- `docs/PHASE_LOG_2026-12-22_WIRE_PARSER_HARDENING.md`

## Verification

- **NOT RUN:** .NET build and NUnit tests on this exact head. The execution container does not have the `.NET SDK` installed.
- **NOT RUN:** exact-head GitHub CI. No workflow run was returned for `2696a677efa4f0408a309c1ce80f64a8a5339f6a` at log time.
- **NOT RUN:** parser fuzzing, malformed-frame WebSocket integration, UTF-8 edge cases, and deterministic replay parity.
- No test or security gate is claimed PASS for this candidate revision.

## Compatibility and risks

- `docs/PROTOCOL.md` remains frozen protocol v1; this change only tightens parsing and does not alter the wire schema.
- PR #39 adds `GameEvent.MatchReset = 3`, but protocol v1 documents event types 1 and 2 and this decoder rejects unknown event types. PR #39 must not be merged with PR #57 until an approved v2 ADR/protocol/client migration or a v1-compatible design is available.
- Bounded recursion is capped at 64 containers. Inputs exceeding that depth are intentionally rejected.
- A human protocol/security specialist review is required. No human review is claimed.

## Acceptance criteria

- [ ] Exact-head .NET build and NUnit pass.
- [ ] New malformed JSON tests pass.
- [ ] WebSocket malformed-frame and fragmentation tests pass.
- [ ] Fuzzing covers nested delimiters, duplicate keys, escapes, number grammar, and maximum nesting.
- [ ] PR #39 protocol compatibility is resolved through an approved design.
- [ ] Independent specialist review and required human PR approval are recorded.

## Next step

Run CI on the current PR #57 head, inspect the exact job logs, then run focused fuzz/property tests before requesting protocol/security specialist review.


## Follow-up — snapshot half-open bounds — 2026-12-22

- Review evidence also confirmed snapshot validators accepted coordinates equal to `ArenaWidthCm` / `ArenaHeightCm`, while simulation positions are clamped to the half-open range `[0, width)` × `[0, height)`.
- Updated player and projectile snapshot validation to reject `x >= ArenaWidthCm` and `y >= ArenaHeightCm`.
- Added tests proving `width - 1` / `height - 1` are accepted and exact width/height edges are rejected for both players and projectiles.
- Test commit `cbb742e03f306adf716572467d511610f674e538`; source commit `b9c1f17c8b0b6cc3079f88a434bc73fcada1fa1a`.
- Exact-head CI and NUnit: NOT RUN. Local .NET SDK unavailable. Fuzzing and human specialist review remain open.


## Exact-head CI checkpoint — 2026-12-22

- PR #57 head `9698edbb48381ea717b95ef09b68e926070d8a37` CI run `51064575884` PASS: build succeeded, NUnit 62/62 passed, repository verification PASS, asset catalog PASS, and real server/WebSocket smoke PASS. Policy Gate also PASS.
- Gitleaks PASS; zizmor FAIL with inherited repository workflow unpinned-action findings. OSV-Scanner failed before scan startup because an inherited workflow uses deprecated `actions/upload-artifact` v3. Unity failed before test compilation because the legacy workflow requires missing `UNITY_LICENSE`; Android/iOS jobs were skipped.
- The parser regression tests are therefore validated by the .NET CI on this exact code head, but security/workflow and Unity gates remain open until the branch is rebased onto the updated CI/security integration.
- Fuzzing and malformed-frame WebSocket tests remain NOT RUN. PR #39 MatchReset v1 compatibility blocker remains unresolved.

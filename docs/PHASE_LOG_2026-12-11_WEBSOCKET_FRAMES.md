# WebSocket frame validation — 2026-12-11

## Objective

Close a protocol-validation gap in the authoritative server's real WebSocket receive path without changing gameplay rules, tick ownership, wire message schema, or dependencies.

## Repository baseline

- Repository: `live-egypt/ArenaStrike`
- Base branch: `main`
- Base SHA: `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`
- Work branch: `fix/websocket-frame-validation-20261211`
- Related open ingress work: PR #17, kept separate and unchanged.

## Finding

The receive loop decoded text frames using replacement-fallback UTF-8. Invalid byte sequences could therefore be converted to replacement characters before the hand-written protocol parser saw the payload. The protocol is text JSON (ADR-003 / ADR-004); binary WebSocket messages were silently ignored even though they are not part of the protocol.

## Changes

- `src/ArenaStrike.Server/ConnectionManager.cs`
  - Uses a strict UTF-8 decoder (`UTF8Encoding(false, true)`).
  - Ends the connection when a complete text message contains invalid UTF-8.
  - Rejects binary WebSocket messages instead of silently ignoring them.
  - Keeps fragmented text assembly in the existing receive loop; decoding occurs only after `EndOfMessage`.
- `tools/smoke-test.py`
  - Adds masked frame construction and complete server-frame reading for protocol probes.
  - Exercises a valid hello split across a text frame and continuation frame.
  - Requires malformed UTF-8 and binary frames to be rejected.
  - Verifies the fragmented-client close handshake and absence of a ghost player.
- `docs/IMPROVEMENT_ROADMAP.md`
  - Records this bounded Phase 1 implementation slice and its pending exact-head verification.

## Design constraints

- No new packages, services, serializers, or networking frameworks.
- No changes to `ArenaStrike.Core`, deterministic simulation, server tick, player authority, or message schema.
- No assumptions that an invalid UTF-8 peer must receive a particular close code: the smoke probe accepts a WebSocket close frame or a transport abort, but does not accept a still-open connection.
- Fragmented valid text messages remain supported by the existing .NET WebSocket receive API and are now covered by the live smoke.

## Verification

- Source changes were committed to the work branch; exact commit SHAs and CI results must be added after GitHub Actions completes.
- .NET build, NUnit, repository verifier, and real Kestrel/WebSocket smoke: **PENDING / NOT YET RUN ON THIS HEAD**.
- Security scans, fuzzing, load/soak, network impairment, Unity/IL2CPP, and physical-device validation: **NOT RUN**.
- Specialist network/security review: **NOT RECORDED**.

## Risks and open items

- The .NET WebSocket implementation may reject malformed UTF-8 before the application decoder sees it. The smoke test intentionally verifies observable rejection rather than relying on which layer rejects it.
- Binary-frame rejection is a protocol tightening. Existing supported clients must continue to send text JSON frames, as specified by the current protocol.
- This does not yet cover continuation-frame abuse, fragmented-message size boundaries, slow readers, outbound queue saturation, concurrent disconnect races, reconnect storms, or per-IP edge limits.
- Production proxy CIDRs and browser Origin allowlist remain operator inputs; this change does not configure production ingress.
- PR #17's unresolved scanner/review items remain independent and unresolved.

## Acceptance criteria

1. Exact-head Release build and NUnit pass.
2. Live Kestrel smoke passes fragmented hello, invalid UTF-8 rejection, binary-frame rejection, and existing lifecycle/protocol checks.
3. Repository invariant verifier passes.
4. No dependency or gameplay-authority changes are introduced.
5. The PR remains draft until required specialist review and all release gates are satisfied.

## Next step

Inspect the exact-head CI results, fix only reproducible failures, then update this log with the final SHA and evidence. Keep the PR draft; do not merge or deploy.

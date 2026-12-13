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

### Exact-head evidence (tested source head)

- Tested source SHA: `20c1e789a10ed3d5fc19b23ee2dad7f3faf64e66`.
- CI: **PASS** — [run 48872636752](https://github.com/live-egypt/ArenaStrike/actions/runs/48872636752), job `build-test-verify-smoke` (job ID `150292921327`).
- Release build: **PASS**, 0 warnings / 0 errors.
- NUnit: **PASS**, 44/44 discovered and passed.
- Repository invariant verifier: **PASS** (`VERIFY PASSED`).
- Asset concept catalog validator: **PASS** (CI job completed successfully).
- Real Kestrel/WebSocket smoke: **PASS**. Logs explicitly contain:
  - fragmented text hello reassembled and clean disconnect;
  - invalid UTF-8 frame rejected;
  - binary frame rejected;
  - unjoined socket receives no snapshots;
  - pending-join disconnect leaves no ghost player;
  - duplicate hello creates exactly one player;
  - snapshot and pong received;
  - bad-name rejection and rate-limit enforcement;
  - `SMOKE: all checks passed`.
- The earlier smoke failure was a test-harness ordering defect: the close probe expected Close as the first server frame, although queued snapshots may precede it. Commit `20c1e789a10ed3d5fc19b23ee2dad7f3faf64e66` changes the probe to drain valid text frames until Close or a bounded timeout. This fix passed the real smoke on the tested head.

### Other workflows and outstanding gates

- **PASS (execution):** Microsoft Defender for DevOps, Codacy, Anchore Syft SBOM, PSScriptAnalyzer, Bandit, Bearer, MobSF, OSSAR, and DevSkim — associated runs for this tested head completed successfully. A successful scanner process is not a claim of zero findings.
- **BLOCKED:** Security run [48872643951](https://github.com/live-egypt/ArenaStrike/actions/runs/48872643951), OSV-Scanner [48872639637](https://github.com/live-egypt/ArenaStrike/actions/runs/48872639637), and Hadolint [48872641814](https://github.com/live-egypt/ArenaStrike/actions/runs/48872641814) ended with `startup_failure`; root cause is not established by available evidence.
- Fuzzing, oversized fragmented payloads, continuation abuse, slow readers, outbound queue saturation, concurrent disconnect/reconnect stress, network impairment, load/soak: **NOT RUN**.
- Unity EditMode/PlayMode, Android IL2CPP, iOS export, physical-device and cross-runtime replay: **NOT RUN / NOT EVIDENCED**.
- Specialist network/security review: **NOT RECORDED**. The PR timeline contains a self-authored audit note, not an independent qualified specialist approval.
- No merge or deployment occurred.

### Repository movement caveat

At the time of this documentation update, `main` had advanced to `4696443740b395a569613226456a4a460edf2bce`. Compare API reported this work branch as 9 commits ahead and 23 behind, with merge base `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`. The PR API separately reported `mergeable=true` at the last PR metadata read. Do not infer that the branch is current with main. Reconcile the branch with the current base only through a reviewed, authorized branch update, then rerun all checks on the resulting exact head.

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

Reconcile this branch against the current main history through a controlled branch update, inspect the resulting diff for unrelated changes, and rerun exact-head CI. Obtain independent network/security review and expand adversarial protocol coverage before changing the PR draft state. Do not merge or deploy.


## Follow-up — oversized WebSocket message regression coverage (2026-12-13)

### Change
- Added real-server smoke probes for:
  1. An oversized single-frame `hello` message.
  2. An oversized fragmented `hello` message whose cumulative payload crosses the 256-byte limit.
  3. An oversized `input` message after a successful join; valid JSON is padded with whitespace to exceed the configured byte cap before protocol parsing.
- Each probe expects a WebSocket close or transport abort and verifies that the player count returns to zero, preventing ghost-player regressions.
- No production server code, Core simulation, protocol schema, dependency, or authority behavior changed.

### Evidence
- Source commit: `fe5684fec19060976e4b9ca734c0aa5bb02e527a`.
- Python syntax validation: NOT RUN.
- Exact-head .NET build/tests and real Kestrel smoke: PENDING.
- Existing earlier tested head `20c1e789a10ed3d5fc19b23ee2dad7f3faf64e66` passed the previous bounded frame-validation smoke, but does not validate this new oversized-message coverage.

### Next
Inspect exact-head CI and confirm the three new smoke probes are visible in the job log. If any probe fails, fix the receive-path or test-harness root cause without weakening size limits.


- Test-harness refinement: the oversized-input probe now drains already-queued valid snapshot text frames until the server close/transport abort, because a joined client may receive snapshots between sending the invalid input and observing the close. This preserves the fail-closed assertion without treating in-flight server data as acceptance of the oversized input. Commit: `94cd386a471943b5fc9c297d55c33d08666b9c05`.

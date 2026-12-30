---
name: websocket-protocol-security
description: Review and test ArenaStrike Server WebSocket protocol, framing, lifecycle, ingress, abuse limits, and security boundaries.
---

# WebSocket protocol and security

## Trigger

Use for server networking, protocol/wire changes, WebSocket middleware, reverse-proxy integration, connection lifecycle, rate limits, queue behavior, or security review.

## Mandatory constraints

- Read `docs/DECISIONS.md`, `docs/SECURITY.md`, and `docs/RUNBOOK.md`.
- Server is authoritative. Never trust client-reported hits, damage, kills, ammo, position, or match outcomes.
- Production uses WSS/TLS at a trusted reverse proxy. Local WS is development-only.
- Trust forwarded headers only from explicit KnownProxies/KnownNetworks.
- Enforce a browser Origin allowlist; define and test a separate native-client policy because native clients may omit Origin.
- Apply limits after WebSocket upgrade: concurrent connections, frame/message bytes, receive duration, message rate, per-player input rate, outbound queue capacity, idle timeout, and bandwidth.
- Do not log tokens, credentials, private payloads, or unbounded/high-cardinality identifiers.

## Test matrix

Test the real Kestrel endpoint and real protocol, not a mock alone:

- Valid handshake, allowed/disallowed Origin, trusted/untrusted proxy headers.
- Text/binary frames, fragmented messages, invalid UTF-8, malformed payloads, oversized frames/messages, duplicate hello.
- Concurrent connect/disconnect, disconnect during join, reconnect, slow reader, outbound queue saturation, cancellation and shutdown races.
- Rate/size/time limits and recovery behavior; prove queue saturation actually occurred before asserting a drop policy.
- Fuzz parser/validation boundaries and retain minimized regression corpus.

## Workflow

1. Threat-model entry points, trust boundaries, assets and abuse cases.
2. Identify the enforcement point for each limit (edge and application).
3. Add a regression test that exercises the real boundary.
4. Keep bounded queues and deterministic ownership; never silently lose critical state transitions.
5. Inspect logs and metrics for secret leakage and cardinality risks.
6. Run relevant .NET tests, protocol smoke, fuzz and exact-head CI.
7. Request independent network/security review for sensitive changes.

## Required evidence

Record exact SHA, endpoint/test harness, Origin/proxy configuration, payload sizes, rates, queue capacity and observed saturation, connection counts, timing, scanner job IDs and findings. A scanner startup failure is FAIL/BLOCKED, not a clean scan.

## Stop conditions

Stop if proxy trust cannot be established, production TLS assumptions are unclear, limits are not enforced after upgrade, a test uses mocks instead of the real boundary for its key claim, or the change overlaps an open PR.

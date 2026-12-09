# Phase log — 2026-12-10 — ArenaStrike Enhanced v2 selective review

## Scope

Verify the exact newly uploaded archive, run its repository verifier in an isolated temporary extraction, compare the claimed fixes with the current `import/phase2-source` branch, and decide whether any change can be applied without regressing the open import PR.

## Artifact identity and integrity

- Uploaded path: `/mnt/data/ArenaStrike-Enhanced-v2.zip`
- Actual SHA-256: `cce7ddfc8769ca79af52f7a752aa43f264eec68c6d5c8406a1b88f8be4efb8c7`
- User-declared SHA-256: `cce7ddfc8769ca79af52f7a752aa43f264eec68c6d5c8406a1b88f8be4efb8c7`
- Compressed size: 133,236 bytes
- ZIP entries: 132
- Expanded file bytes: 349,457
- ZIP integrity check: PASS (`ZipFile.testzip() == None`)
- Path/symlink scan: PASS (no absolute/traversal paths or symlink members found)
- Extracted only to a new temporary directory; no repository working tree was overwritten.
- `python tools/verify-repo.py`: **PASS** (`VERIFY PASSED`).

The artifact identity now matches the submitted declaration. This is a separate result from code build/test verification.

## Selective source review

### 1. `ConnectionManager.cs` — NOT ACCEPTED / BLOCKED for redesign

The v2 archive does fix the earlier use-before-definition ordering: `ipKey` and `trackIp` are set after the global cap check, accepted IP reservations are decremented in `finally`, and an explicit `unknown` value is not counted.

However, the implementation is not safe to transplant as-is:

- `Program.cs` passes `HttpContext.Connection.RemoteIpAddress`. When the application is behind a reverse proxy whose address is not configured in `ARENASTRIKE_TRUSTED_PROXY`, forwarded headers are ignored and the socket's remote address remains the proxy address. That address is not `unknown`; clients behind the same proxy can therefore be counted as one IP and collectively hit the eight-connection cap.
- The environment variable supports one parsed proxy IP only. There is no tested policy for multiple proxy addresses/networks or for the distinction between trusted forwarded addresses and native clients.
- The dictionary uses `AddOrUpdate(ipKey, 0, ...)` on decrement/rejection. This leaves zero-count keys resident indefinitely, allowing key cardinality to grow over time.
- No regression tests in the archive exercise concurrent per-IP reservations, cap rejection, disconnect/cancellation cleanup, proxy forwarding, or bounded key lifecycle.
- Existing branch policy assigns distributed connection flood controls to the reverse proxy and treats application per-IP controls as a separate ingress phase. The change needs an ADR and networking/security review before that boundary is changed.

**Decision:** do not import the archive's per-IP limiter. Keep the existing global in-process cap and proxy-level production requirement. Revisit only with an explicit trusted-address design, bounded counter lifecycle, and race/ingress tests.

### 2. `Wire.cs` / `WireTests.cs` — KEEP CURRENT PR IMPLEMENTATION

The archive has a helper named `FindKeyValueStart` and accepts JSON whitespace around scalar key/value separators. Its integer parser rejects out-of-range `Int32` values. But it does not implement the full escape-decoding behavior claimed in the upload:

- `TryFindString` skips a backslash and the following character while scanning, then returns the original substring unchanged; it does not decode escaped quote/backslash/control characters or `\\uXXXX`.
- `TryFindArrayObjects` uses the first literal `]` and `}` positions rather than scanning array/object structure while respecting quoted strings and escapes.
- Its tests cover whitespace in hello and integer overflow, but do not cover snapshot array whitespace or escaped-string decoding.

The current PR branch already has stronger implementation and regression coverage:
- scalar and snapshot-array whitespace handling;
- JSON string escape decoding, including `\\\"` and `\\uXXXX`;
- array/object boundary scanning that respects quoted and escaped characters;
- regression tests `Snapshot_AcceptsJsonWhitespaceAroundArraysAndObjectProperties`, `TryGetMessageType_DecodesEscapedJsonQuote`, and `Hello_DecodesUnicodeEscapeBeforeNameValidation`, alongside whitespace and overflow coverage.

**Decision:** no `Wire.cs` or `WireTests.cs` replacement or cherry-pick from this archive. Preserve the current PR implementation.

### 3. Unity workflow — DO NOT IMPORT

The archive path is `.github/workflows/unity-mobile.yml`; the active PR workflow is `.github/workflows/arenastrike-unity-mobile.yml`.

The archive pins `unityVersion: 6000.3.30f1` and `containerRegistryImageVersion: "4"`, but the active PR workflow already pins those values and additionally pins GameCI CLI `v0.1.77`.

More importantly, the archive retains:
- a tag-triggered release job;
- `contents: write`;
- automatic GitHub Release creation after the Android job.

The active PR workflow intentionally removed automatic release creation and uses artifacts only. Reintroducing the archive workflow would be a release-governance/security regression and would replace the workflow path already referenced by the PR.

**Decision:** do not import or rename the Unity workflow. Keep the active PR workflow and its manual publication boundaries. No GitHub Release or mobile artifact was published.

### 4. Remaining archive files

The archive is an older/alternate repository snapshot, not a patch-only bundle. It omits branch-owned additions including Unity Assembly Definition files and their metadata, and current project instruction/phase documentation. A wholesale overlay or `git add -A` would risk deleting or replacing reviewed work.

**Decision:** no source files from the archive were applied. No `.asmdef`, metadata, workflow, security, or documentation file was overwritten.

## Current GitHub repository state

- Repository: `live-egypt/ArenaStrike`
- PR #4: OPEN, DRAFT, NOT MERGED.
- PR #4 base: `main`, base SHA `68ed51a3848097a2bf98c03dc0f2c16db6d7d7d8`.
- PR #4 working branch: `import/phase2-source`.
- PR #4 head before this documentation update: `2224bc362fe5bd23550373b90dc78f70e7b51451`.
- PR #3: OPEN, NOT MERGED; independent DXF workflow PR.
- No direct update to `main`, no merge, no release, no package publication, and no deployment.
- PR #4 has 11 unresolved DevSkim inline threads. The only review submission currently listed is an automated GitHub Advanced Security COMMENTED review; no qualified networking, Unity/mobile, security, or QA specialist approval is recorded.

## Current CI evidence for PR #4 head `2224bc3...`

### Core CI — PASS

Run [48420737188](https://github.com/live-egypt/ArenaStrike/actions/runs/48420737188):
- Release .NET build: PASS.
- NUnit: **44/44 PASS**.
- Repository invariant verifier: PASS.
- Real server/WebSocket smoke: PASS. Evidence includes health/info endpoints, WebSocket handshake, no snapshots before join, pending-join disconnect without ghost player, duplicate hello creating one player, snapshot, pong, invalid-name rejection, and input rate limiting.

### Unity mobile — FAIL / BLOCKED BY LICENSING

Run [48420737184](https://github.com/live-egypt/ArenaStrike/actions/runs/48420737184):
- Core DLL build: PASS.
- .NET tests: PASS.
- GameCI pulled the pinned Unity editor image `ubuntu-6000.3.30f1-linux-il2cpp-4`: PASS.
- Unity Test Runner: FAIL before test discovery/execution. Log states `Licensing method: <none>` and `License activation strategy could not be determined`; no configured license/account activation variables were available to the runner.
- Unity test result artifacts: none were produced.
- Android and iOS jobs: SKIPPED because the prerequisite job failed.

A maintainer must configure the required Unity license in GitHub Actions settings. No license values should be sent in chat, placed in source, or committed. No EditMode/PlayMode pass is claimed.

### Security / external workflows

On the same PR head:
- **PASS:** MobSF, Microsoft Defender for DevOps, Codacy, DevSkim, OSSAR, Bearer, Bandit, PSScriptAnalyzer.
- **STARTUP_FAILURE:** SecurityCodeScan (run 48420747729), OSV-Scanner (48420745913), Hadolint (48420741973), njsscan SARIF (48420744041), and generic Security (48420739773). These runs created no job records; individual scanner execution/findings are therefore NOT RUN, not clean.
- **FAIL:** Contrast scan (run 48420737177). The workflow still supplies placeholder artifact `mypath/target/myartifact.jar` and lacks the required Contrast organization configuration. This is an unconfigured integration failure, not evidence of a confirmed ArenaStrike vulnerability.
- Existing 11 DevSkim review threads remain unresolved and need contextual triage; none was dismissed in this phase.

## Outcome and acceptance decision

- Archive SHA/integrity/path scan: **PASS**.
- Archive repository verifier: **PASS**.
- Selective source integration: **NOT APPLIED** — every proposed code/workflow change is either already better covered by the PR or creates an ingress/release regression.
- Current PR .NET CI and real WebSocket smoke: **PASS**.
- Unity EditMode/PlayMode and Android/iOS: **BLOCKED** by missing Unity activation; platform jobs did not run.
- Security workflow coverage: **PARTIAL / BLOCKED** by startup failures and unconfigured Contrast integration; remaining successful scanners do not substitute for the full security gate.
- Specialist review: **NOT RECORDED**.
- Merge/release/deploy: **NOT AUTHORIZED / NOT PERFORMED**.

## Next actions

1. Maintainer configures valid Unity licensing in repository Actions secrets; re-run Unity tests and require non-zero EditMode and PlayMode discovery counts before Android/iOS are considered.
2. Triage the five workflow startup failures from Actions setup/permissions/tool configuration; do not label them vulnerability-free.
3. Configure or disable the Contrast integration deliberately with the provider's required project/artifact/org details; do not fabricate a placeholder artifact.
4. Request networking/security review for the trusted-proxy and connection-limit design before any application-level per-IP counter is considered.
5. Triage all 11 DevSkim findings with code context and explicit dispositions.
6. Keep PR #4 in draft and PR #3 separate until evidence, required specialist reviews, and explicit maintainer approval are in place.

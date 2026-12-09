# Phase log — 2026-12-10 — corrected archive verification

## Scope

Verify the newly attached `ArenaStrike-Enhanced-Final.zip` against the SHA-256 and fixes stated in the accompanying user message, then compare it with the current import PR before any extraction, overwrite, or source synchronization.

## Actual attached artifact

- Mounted path: `/mnt/data/ArenaStrike-Enhanced-Final.zip`
- Actual SHA-256: `2da8f66d007aae4923d022e5d25ab880d2fddc789bd715ba44460b9a4d7fb8fd`
- ZIP entry count: 132
- Expanded bytes: 347,718
- Compressed file bytes: 132,906
- `ZipFile.testzip()`: PASS (no corrupt member)
- Archive paths inspected: no extraction performed in this phase.

**Mismatch:** the attached artifact does not match the claimed SHA-256 `a99da65520421374b4cf13db728fef4d878d52cc3bb03c74eb103632bddb5e6f`, nor the claimed 133 files / 133,215 bytes. The attached artifact is the older content variant, despite using the same filename.

## Checks against the three claimed fixes

### 1. ConnectionManager per-IP accounting — FAIL in attached ZIP

The attached `src/ArenaStrike.Server/ConnectionManager.cs` still:
- references `ipKey` in the global concurrent-connection rejection path before `ipKey` is declared;
- increments `_connectionsPerIp` after the global limit check;
- does not decrement the successful IP reservation in the connection `finally` block.

The claim that the IP counter decrement was moved to `finally` is therefore not true of the attached bytes.

### 2. Wire parser whitespace and escaped strings — FAIL in attached ZIP

The attached `src/ArenaStrike.Core/Wire.cs` still searches for compact key/colon and array-open sequences using literal needles such as `"key":` and `"key":[`. Its `TryFindString` reads until the next quote and does not decode JSON escapes. The attached `WireTests.cs` does not contain the named whitespace regression methods in the user message.

### 3. GameCI version pinning — FAIL in attached ZIP

The attached `.github/workflows/unity-mobile.yml` does not explicitly set `unityVersion` or `containerRegistryImageVersion`. It also retains an automatic tag-triggered GitHub Release job with `contents: write`.

## Comparison with current GitHub source

Repository: `live-egypt/ArenaStrike`

- PR #4: https://github.com/live-egypt/ArenaStrike/pull/4
- State: OPEN, DRAFT, NOT MERGED.
- Base: `main`
- Working branch: `import/phase2-source`
- Verified head at inspection: `65ab539b48ba325a31a4b1a57c26c9174716acb5`

Current branch already contains a distinct whitespace/overflow fix:
- `src/ArenaStrike.Core/Wire.cs` uses `TryFindValueStart` and `IsJsonWhitespace`.
- `tests/ArenaStrike.Tests/WireTests.cs` includes `Hello_AcceptsJsonWhitespace`, `Input_AcceptsJsonWhitespace`, and `TryFindInt_RejectsInt32Overflow`.
- The parser and regression tests are already part of the PR branch. Do not overwrite these with the older ZIP version.

Current branch `ConnectionManager.cs` has no per-IP counter at all. `Program.cs` currently invokes `HandleConnectionAsync(ws, host, context.RequestAborted)` without passing a client IP. Adding a per-IP policy requires a deliberate decision on the client IP source and trusted reverse-proxy boundary; do not import an IP counter that defaults every connection to the same `unknown` key. This must be reviewed alongside forwarded-header and trusted-proxy policy.

Current Unity workflow is `.github/workflows/arenastrike-unity-mobile.yml` (not the ZIP path `.github/workflows/unity-mobile.yml`). It already sets:
- `unityVersion: 6000.3.30f1`
- `cliVersion: v0.1.77`
- `containerRegistryImageVersion: "4"`
- manual/no automatic GitHub Release publication
- Android Windows runner and verified output path
- iOS Xcode export artifact only.

The branch also has Unity test Assembly Definitions under `UnityClient/Assets/Tests`; the attached ZIP does not.

## Latest observed CI evidence on PR #4 head

- **PASS — CI:** run [48416515440](https://github.com/live-egypt/ArenaStrike/actions/runs/48416515440). Build, NUnit tests, repository invariants, and real WebSocket smoke all succeeded.
- **PASS — MobSF:** run 48416515331.
- **PASS — Bearer, OSSAR, Bandit, Codacy, DevSkim, PSScriptAnalyzer, Microsoft Defender:** runs associated with head `65ab539...`.
- **FAIL — Unity Mobile Build:** run [48416515505](https://github.com/live-egypt/ArenaStrike/actions/runs/48416515505). .NET build and tests passed, GameCI selected and pulled the intended image, but Unity activation failed because neither a license file nor a supported account activation strategy was configured. Android/iOS jobs were skipped. This is a credentials/configuration blocker, not a Unity test result.
- **FAIL — Contrast scan:** run 48416515688. The template uses placeholder artifact `mypath/target/myartifact.jar` and has no configured Contrast organization ID; the log reports `Organization ID is required but not present`. This is a non-configured third-party template, not evidence of a confirmed ArenaStrike vulnerability.
- **STARTUP_FAILURE:** njsscan (48416526452), OSV-Scanner (48416524198), Security (48416522228), Hadolint (48416520294), SecurityCodeScan (48416518260). Root causes still require individual logs/triage.
- **Open review findings:** 11 unresolved DevSkim threads concerning HTTP URLs and localhost references. These have not been dismissed as false positives.
- **Human specialist reviews:** no networking, Unity/mobile, security, CAD or QA specialist review is recorded.

## Decision

- Do not extract or sync the attached ZIP.
- Do not run the proposed `unzip -o ... -d .` command against the working tree.
- Do not stage or commit any package files from this mismatching artifact.
- Keep PR #4 in draft; no merge, release, image publication or deployment was performed.
- Request a new upload whose actual SHA-256 is exactly `a99da65520421374b4cf13db728fef4d878d52cc3bb03c74eb103632bddb5e6f`, then verify it independently before comparing file-by-file against PR #4.
- After obtaining the matching archive, use a temporary extraction directory and selectively apply reviewed differences. Do not overwrite the complete Unity workflow, CODEOWNERS, security workflows, or Assembly Definitions from the PR branch with the package's older layout.

## Acceptance criteria for a future sync

1. Actual mounted archive SHA matches the declared SHA.
2. ZIP integrity, entry count, expanded size, path traversal and symlink checks pass.
3. Connection counting is correct on global-limit rejection, per-IP rejection, normal disconnect, cancellation, and exceptions; address source and proxy trust are explicit.
4. JSON parser handles the required JSON whitespace and escape cases without accepting malformed/control input; overflow and malformed-value tests pass.
5. Unity workflow changes preserve manual publication gates, pinned tools, correct image tag and valid output paths.
6. New branch CI passes; Unity Editor tests have non-zero discovered counts and pass once the maintainer configures a valid Unity license.
7. Relevant specialists review networking/proxy, Unity/mobile, security and QA changes before any merge consideration.

# Phase Log — Server Lifecycle Test Process Timeout

**Date:** 2026-12-22  
**Repository:** live-egypt/ArenaStrike  
**PR:** #44 — `vibe/fix-hello-window-37-a5d174`  
**Scope:** test harness process execution only; no server runtime behavior change.

## Finding

The lifecycle test helper synchronously called `ReadToEnd()` on stdout and stderr before applying `WaitForExit(timeout)`. A child process can block when one redirected pipe fills, and the timeout does not bound the synchronous reads.

## Change

- Start both output drains immediately with `ReadToEndAsync()`.
- Apply `WaitForExit(timeout)` while both streams are draining.
- On timeout, kill the child process tree, wait for termination, drain both tasks, and report captured output.
- Preserve the existing exit-code assertion and diagnostics.

## File changed

- `tests/ArenaStrike.Tests/ConnectionLifecycleTests.cs`

## Verification

- **NOT RUN:** exact-head .NET build and NUnit. The execution container does not have the .NET SDK.
- **NOT RUN:** exact-head GitHub CI for head `68b4c13a74d0829ea50607a273c50279bd22f504`.
- No timeout test or integration test is claimed PASS.

## Integration risks

- PR #44 changes `ConnectionManager.cs` and lifecycle tests; PR #13 adds a shared server integration test host and also changes overlapping server lifecycle/test infrastructure.
- Reconcile the branches and reuse the shared `ServerTestHost` rather than merging duplicate process harnesses.
- PR #44 still needs exact-head CI and independent server/networking review. No merge or release is authorized by this phase log.

## Acceptance

- [ ] Exact-head .NET build and NUnit pass.
- [ ] Lifecycle tests prove accepted hello disarms the timeout and pre-hello silent clients are closed.
- [ ] Child process output is drained concurrently and timeout reliably terminates the process tree.
- [ ] PR #13 shared test host overlap is reconciled.
- [ ] Independent server/networking specialist review and human approval are recorded.


## Exact-head CI checkpoint — 2026-12-22

- PR #44 source head `9a6c02eb55230273ea6f205e5dc0b33eb15489d9` CI run `51064502471` PASS: build succeeded, NUnit 46/46 passed, repository verification PASS, asset catalog PASS, and real server/WebSocket smoke PASS. Policy Gate PASS.
- Gitleaks PASS; zizmor FAIL with inherited unpinned-action findings. OSV-Scanner failed before scan startup because the inherited workflow uses deprecated `actions/upload-artifact` v3. These are base-workflow blockers, not a failure in the test helper change.
- Exact-head source tests validate the updated test harness; PR #44 still overlaps PR #13 and must reuse its shared ServerTestHost before merge.

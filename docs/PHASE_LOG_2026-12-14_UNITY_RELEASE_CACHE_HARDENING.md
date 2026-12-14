# Phase Log — Unity Release Cache Hardening

**Date:** 2026-12-14  
**Repository:** `live-egypt/ArenaStrike`  
**Base:** `main` at `4625e41ffaae3d8071335fe8cc454e3e9f2ff800` (PR creation base SHA)  
**Branch:** `security/unity-release-cache-hardening`  
**Implementation commit:** `0bd6b69b2b00d06bc147f400b5fe9a16d1662b3a`

## Objective

Address the three confirmed zizmor `cache-poisoning` findings and three `artipacked` findings in the Unity mobile workflow without disabling cache use for normal development builds or weakening any security gate.

## Evidence and design

The exact-head Security run on PR #15 (`9f74c74c05e43dbd0f67ef107d7dcee8dfe410bc`, run `49061264244`) reported:
- `cache-poisoning` at all three `actions/cache` steps in `.github/workflows/arenastrike-unity-mobile.yml`, because the workflow can publish release artifacts on tag pushes and the Unity Library cache is restored.
- `artipacked` at all three checkout steps because checkout credentials were persisted.

The zizmor documentation recommends disabling cache use in release workflows. GitHub's cache documentation explains branch scope and untrusted-trigger cache restrictions:
- https://docs.zizmor.sh/audits/#cache-poisoning
- https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching

## Changes

Only `.github/workflows/arenastrike-unity-mobile.yml` was changed:
1. Added `if: ${{ !startsWith(github.ref, 'refs/tags/') }}` to each of the three Unity Library cache steps. Normal PR, main push, scheduled and manual runs retain caching; version-tag release runs skip both cache restore and save.
2. Added `persist-credentials: false` to all three checkout steps. The Unity test runner's explicit `githubToken` input remains unchanged; no subsequent authenticated Git operation is required by these checkout steps.
3. No Unity version, build target, secrets, action pins, cache key, retention, permissions, build method, or release trigger was changed.

## Validation

| Check | Status | Evidence |
|---|---|---|
| GitHub source read-back | PASS | File re-read from branch; all 3 cache guards and all 3 credential flags verified. |
| YAML syntax | NOT RUN | Awaiting exact-head GitHub Actions Policy Gate / YAML validator. |
| zizmor | NOT RUN | Awaiting exact-head Security workflow. |
| Unity EditMode/PlayMode | NOT RUN | Workflow CI has not yet run for this branch; license secrets are not read or changed. |
| Android IL2CPP / iOS export | NOT RUN | No build evidence in this phase. |
| Device/performance validation | NOT RUN | Requires physical devices and separate QA evidence. |

## Risks / trade-offs

- Skipping Unity Library caching on tag builds may increase release build time and runner usage, but avoids restoring mutable cached build state in release-producing runs.
- Normal development runs retain the existing cache behavior and broad restore key. Cache isolation and source provenance must continue to be reviewed independently.
- This change addresses only six findings in one workflow. It does not remediate the remaining zizmor findings, including the Appknox `workflow_run` trigger, unpinned actions, excessive permissions, or credential persistence in other workflows.
- No security gate was suppressed or changed.

## Acceptance criteria

1. Exact-head YAML/Policy Gate passes.
2. Exact-head Security run no longer reports the three Unity `cache-poisoning` findings or the three Unity `artipacked` findings.
3. Unity Editor tests execute where repository secrets permit; Android and iOS build outcomes are recorded separately.
4. A qualified Unity/mobile and CI/security reviewer inspects the diff before merge.

## Next step

Review exact-head Actions results and request independent CI/security plus Unity/mobile review. Keep the PR draft and do not merge automatically.

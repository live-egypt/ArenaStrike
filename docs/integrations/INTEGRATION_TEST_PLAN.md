# ArenaStrike Integration Verification Plan

**Date:** 2026-12-14  
**Scope:** ChatGPT tools, external plugins, specialist skills, GitHub workflows and generated deliverables.

## 1. Provider capability checks
1. Discover current tool name and input schema.
2. Verify provider connection state and required scopes.
3. Run a harmless read-only probe.
4. Record exact response, provider IDs and timestamp.
5. Verify task-specific output is retrievable.
6. Test failure behavior: unavailable account, denied scope, timeout, malformed response, quota exhaustion and unsupported export.
7. Do not infer write access from successful reads.
8. Do not transmit secrets, license credentials or private player data.

Expected classifications: PASS, FAIL, BLOCKED, NOT RUN. Provider-level PASS does not mean game or asset output passed.

## 2. GitHub integration checks
- Read current main SHA and PR base/head SHA before every write.
- Confirm target branch exists and is not main when preparing changes.
- Re-read every file after write and inspect resulting diff.
- Confirm PR changed paths, additions/deletions and merge base.
- Retrieve Actions runs by exact head SHA and inspect individual jobs.
- Distinguish successful scan execution from clean findings.
- Record unresolved review threads and human approval separately.
- Never enable auto-merge or merge as part of an integration test.

## 3. Security tool checks
- Advisory results identify ecosystem, exact package and version.
- Record advisory IDs, affected ranges, fixed versions, EPSS/KEV evidence and source date.
- Empty results are not proof of absence of vulnerabilities.
- SAST/secret scanners retain findings and logs; no suppressions without reviewed rationale.
- Workflow scanners assess pinned action SHAs, permissions, trigger trust boundaries, checkout credentials, cache scope and artifact provenance.
- No security tool receives secret values or production credentials.

## 4. 3D/media asset acceptance
Each candidate asset must include:
- Editable source and deterministic export settings.
- Provider/model/tool version and task ID.
- Prompt/brief and reference provenance.
- License/rights and redistribution restrictions.
- Units, scale, axis, dimensions and pivot.
- Polygon count, topology/manifoldness, normals, UVs, materials and texture sizes.
- SHA-256 for source and exported artifacts.
- Unity import log and platform-specific validation.
- Independent technical-art and rights review.

Image preview or provider success status cannot pass this gate. Mobile performance must be measured on physical target devices.

## 5. Unity integration checks
- Unity version matches UnityClient/ProjectSettings/ProjectVersion.txt.
- Verify required built-in modules and package manifest.
- Run EditMode and PlayMode tests separately.
- Run Android IL2CPP build and inspect APK contents.
- Run iOS Xcode export separately.
- Run device smoke/performance tests; report frame time, GC, memory, thermal and battery.
- License activation passing does not prove project compilation or successful mobile build.

## 6. Runtime architecture protection
Integration work must not:
- Add a second simulation/tick or change authoritative ownership.
- Add a serializer or networking stack without ADR.
- Add external backend/database/analytics/hosting dependency without ADR.
- Introduce Unity APIs into Core.
- Move final damage/hit/kill/ammo decisions to the client.
- Weaken validation, tests or security gates.

## 7. Phase exit criteria
The integration registry phase can be accepted when:
1. All new documentation files exist on proposed branch and are read back.
2. Links and paths resolve within repository.
3. No runtime files, dependencies, secrets, workflows or infrastructure are changed.
4. PR diff is limited to integration documentation and roadmap/evidence updates.
5. Exact-head documentation/Policy Gate CI passes.
6. Maintainer and required specialist reviews are recorded.

This phase does not certify every provider, generated asset, Unity build, mobile device, security control or release gate.

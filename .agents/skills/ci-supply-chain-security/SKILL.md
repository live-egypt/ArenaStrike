---
name: ci-supply-chain-security
description: Audit ArenaStrike GitHub Actions, reusable workflows, permissions, secrets exposure, dependencies, artifacts, provenance, and software supply-chain controls.
---

# CI and software supply-chain security

## Trigger

Use for any change to `.github/workflows/`, reusable workflows, action references, CI permissions, build artifacts, container images, package manifests, dependency updates, SBOMs, signing, attestations, or release automation.

## Mandatory constraints

- Read `AGENTS.md`, `docs/DECISIONS.md`, `docs/SECURITY.md`, and `docs/RUNBOOK.md`.
- Do not edit workflow paths owned by an open PR or another active task. Coordinate in the owning PR first.
- Pin third-party actions to full immutable commit SHAs and retain a human-readable version comment. Verify the SHA belongs to the claimed upstream release.
- Set workflow- and job-level permissions to the minimum required. Prefer read-only defaults and grant write scopes only to the exact job that needs them.
- Treat pull-request code, artifacts, caches, outputs, branch names, issue text and workflow inputs as untrusted.
- Never expose secrets to fork PRs or untrusted code. Avoid `pull_request_target` unless the workflow is carefully isolated from PR-controlled code and independently reviewed.
- Set `persist-credentials: false` for checkout unless a narrowly justified later step requires authenticated Git operations.
- Use explicit environments and protected approvals for privileged release operations. Do not make a documentation or validation job capable of deploying.
- Use immutable image digests for production. Generate and retain SBOMs and provenance/attestation where supported; verify the subject digest matches the artifact being released.
- Do not suppress scanner findings or lower severity thresholds to obtain green CI.

## Audit workflow

1. Inventory workflow files, triggers, reusable workflow calls, action references, permissions, secrets, environments, artifacts and caches.
2. Draw trust boundaries for fork PRs, same-repository PRs, scheduled jobs, workflow dispatch, tags, reusable workflows and privileged release jobs.
3. Resolve every action reference to its upstream repository and immutable commit; inspect the referenced source and release metadata.
4. Check token permissions, checkout credential persistence, untrusted expression interpolation, script injection, cache poisoning, artifact substitution and secret propagation.
5. Verify artifact upload/download actions use supported versions and compatible major versions; pin them by full SHA.
6. Check dependency lockfiles/manifests, update automation, license/provenance, vulnerability status and transitive dependency changes.
7. Run workflow linters and security analyzers (for example zizmor) and dependency scanners (for example OSV-Scanner). Preserve raw output and distinguish scanner startup failure from findings.
8. Fix the root cause in a dedicated, non-overlapping PR. Re-run every affected workflow on the exact new head SHA.
9. Request independent security/CI specialist review before merge for privileged or trust-boundary changes.

## Required evidence

Record exact base/head SHA, changed workflow paths, trigger context, effective permissions, action repository/ref/SHA, scanner versions, complete job/run IDs and URLs, findings by severity, suppressed findings with prior approved rationale, artifact digest/SBOM/provenance links, and independent review evidence.

## Stop conditions

Stop and mark BLOCKED if an overlapping workflow PR exists, action provenance cannot be verified, secret exposure cannot be ruled out, privileged permissions are unexplained, or a proposed fix requires infrastructure/secret changes outside the approved scope. Never merge or deploy.

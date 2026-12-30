---
name: tdd-systematic-debugging
description: Reproduce ArenaStrike defects and fix them with minimal test-first changes, evidence, and regression protection.
---

# TDD and systematic debugging

## Trigger

Use for bugs, flaky tests, CI failures, regressions, review findings, race conditions, or unexplained behavior.

## Workflow

1. **Baseline:** record repository, branch, HEAD SHA, working-tree state, relevant PRs, changed paths, review threads, and exact-head CI.
2. **Classify:** distinguish source defect, test defect, environment/toolchain failure, infrastructure failure, and missing evidence.
3. **Reproduce:** create the smallest stable failing test, harness, command, or captured replay. Preserve the original failure output.
4. **Hypothesize:** write one falsifiable root-cause hypothesis and identify evidence that would disprove it.
5. **Test first:** add or update a regression test and demonstrate that it fails against the buggy implementation when feasible.
6. **Fix narrowly:** change the root cause, not the assertion, scanner configuration, or unrelated architecture.
7. **Verify:** rerun the focused test, full relevant suite, repository checks, and exact-head CI.
8. **Review:** inspect the final diff and ensure the regression test fails on the old behavior and passes on the new behavior.
9. **Document:** record cause, scope, tests, SHA, unresolved risks and rollback.

## Debugging rules

- Do not infer a root cause from a workflow title; inspect failing job and step logs.
- Do not treat skipped tests as passed.
- Do not retry a failure without preserving the first result and explaining what changed.
- Use git bisect only when the history and reproduction are reliable.
- Keep flaky-test quarantine separate from deletion or weakening; quarantine needs owner, issue, expiry and non-flaky replacement evidence.
- For concurrency defects, test ordering, cancellation, duplicate events, reconnect and disposal races.
- For deterministic defects, capture seed, configuration, inputs and first divergent tick.

## Required evidence

Include exact command, exit code, test count, old/new behavior, commit SHA, CI run URL/ID, and environmental limitations. Mark unexecuted checks NOT RUN and inaccessible checks BLOCKED.

## Stop conditions

Stop when the defect cannot be reproduced, a required environment is unavailable, the proposed fix changes an architecture decision without an ADR, or scope exceeds the approved change class.

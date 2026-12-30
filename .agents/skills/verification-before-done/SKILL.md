---
name: verification-before-done
description: Require fresh, exact-commit evidence before reporting any ArenaStrike task, test, review, build, security scan, or phase complete.
---

# Verification before done

## Trigger

Use for every task, including documentation-only work, and before any completion claim.

## Mandatory preflight

- Read `AGENTS.md` and applicable project docs.
- Inspect actual remote branch and latest commit; record exact base SHA.
- Inventory open PRs and changed files; inspect relevant review comments/threads.
- Retrieve recent workflow runs for the target SHA, not merely the branch or a previous commit.
- Confirm task branch and paths do not overlap open PRs or concurrent work.
- If a mandatory check cannot be performed, stop before writing and explain the blocker.

## Workflow and verification protocol

1. State acceptance criteria before implementation.
2. After editing, read every changed file back from GitHub and inspect the complete diff.
3. Validate paths, links, YAML/frontmatter and formatting with available tools.
4. Run focused checks and all relevant repository tests.
5. Retrieve Actions results by exact head SHA; inspect individual jobs and logs for failures.
6. Separate tool execution status from finding status. Example: scanner ran successfully but reported findings = execution PASS, security gate FAIL.
7. Recheck branch head after writes; ensure no concurrent commit changed it.
8. Record reviewer identity/role and actual review evidence. An AI review is not a qualified human specialist approval.
9. Report each check as PASS, FAIL, BLOCKED or NOT RUN with reason and evidence.
10. Update the phase log and the canonical roadmap only when no open PR owns the roadmap file.

## Truth constraints

- No claims of test/build/review/approval/deployment without exact evidence.
- No “all green” when required jobs are missing, skipped, stale, or failed.
- No merge, release, production deployment, infrastructure mutation, secret access/rotation, or gate bypass.
- Do not mark a phase complete while required evidence or independent review is missing.

## Stop conditions

Stop and report BLOCKED when a mandatory baseline or permission check is unavailable, a required file overlaps another open PR, the current head changes unexpectedly, exact-head CI evidence cannot be retrieved, or an independent approval is required but absent. Do not proceed by guessing or by substituting stale evidence.

## Required evidence and final report format

Include repository, branch, base/head SHA, PR URL, changed files, commit, CI run IDs/URLs, status per check, known failures/blockers, unresolved risks, human approval still required, and next action. Cite only checks actually executed against the reported SHA.

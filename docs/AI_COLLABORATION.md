# AI agent collaboration protocol

## Before starting
- Inspect all open PRs, their changed files, and the latest review comments relevant to the task.
- Compare the intended file set with open PRs. If a file overlaps another PR or active agent task, stop and coordinate in that PR before editing it.
- Use a dedicated short-lived branch created from the approved current main SHA. Never push to main or another agent's branch.

## During work
- Keep one focused change type per PR and stay within the approved file/line scope.
- Do not modify existing PR branches, merge PRs, deploy, change infrastructure, or access/rotate secrets.
- Treat generated code and agent output as untrusted until the complete diff and applicable checks have been inspected.
- Report each check as PASS, FAIL, BLOCKED, or NOT RUN. A status is VERIFIED only when evidence exists for the exact commit SHA.

## After work
- Record the tool/provider, task scope, human/manual verification actually performed, and associated commit SHA in docs/AI_USAGE_LOG.md.
- Include branch, base SHA, PR head SHA, CI run URL/ID, test commands/results, and unresolved risks in the PR description.
- Request qualified human review for security, CI policy, Core, Server, Unity, or other specialist-sensitive changes.
- Keep the PR unmerged until explicit human approval and all required checks pass.

## Manual review gates (not CI-enforced)
- Size thresholds are documented human-review rules; Policy Gate does not calculate diff size or infer approval from labels.
- Maintainers must verify the written plan and explicit human approval in the PR history before merge.
- Specialist review is a manual merge gate; Policy Gate does not verify reviewer identity, qualifications, or approval.
- Branch protection must require human review and required checks. Verify it in repository settings before merge.
- If authorized GitHub access cannot read branch-protection settings, mark the check BLOCKED and obtain confirmation from a repository administrator.

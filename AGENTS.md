# ArenaStrike — Permanent Project Instructions

These instructions apply to every contributor, automation agent, and AI assistant working in this repository.

## سياسة الالتزام الإلزامية

تنطبق هذه السياسة على كل مساهم ووكيل آلي وسير عمل يستخدم أدوات ذكاء اصطناعي داخل هذا المستودع:

1. اعمل على فرع مستقل مشتق من main، ولا تدفع مباشرة إلى main أو إلى فرع وكيل آخر.
2. لا تدمج أي Pull Request، ولا تنشر إصدارًا أو خدمة، ولا تغيّر البنية التحتية أو إعدادات الإنتاج.
3. لا تقرأ قيم الأسرار أو تنشئها أو تدوّرها أو تعدّلها؛ لا تضع أسرارًا أو بيانات حساسة في المصدر أو السجلات أو المطالبات.
4. قبل الكتابة، افحص الفرع وSHA وحالة شجرة العمل والوثائق ذات الصلة وPRs المفتوحة وملفاتها وتعليقات المراجعة وآخر نتائج CI. إذا تعذر فحص لازم، توقف وصنّف الحالة BLOCKED مع السبب.
5. التغيير الصغير لا يتجاوز 5 ملفات و300 سطر تغيير (الإضافات والحذف). ما يتجاوز ذلك يتطلب خطة موثقة وموافقة بشرية مسبقة قبل الكتابة؛ ويجب أن يوضح PR التصنيف والنطاق. هذا تصنيف مراجعة بشرية موثق؛ لا يحسب policy-gate الحجم ولا يستنتج الموافقة من label.
6. أي تغيير معماري أو يمس Core أو Server أو Unity أو الأمن أو CI الحساس يتطلب ADR عند تغيير قرار معماري ومراجعة مختص مناسبة قبل الدمج. تحقق هوية المختص وموافقته مراجعة بشرية لا يثبتها policy-gate.
7. لا تعدّل ملفًا متداخلًا مع PR مفتوح أو عمل وكيل آخر دون تنسيق وموافقة موثقة مسبقًا. لا تغيّر فروع PRs القائمة.
8. لا تصف أمرًا أو اختبارًا أو مراجعة أو بناءً بأنه ناجح ما لم يُنفّذ على SHA محدد وتتوفر نتيجة قابلة للتحقق ورابط/معرّف التشغيل عند انطباقه.
9. صنّف كل فحص على حدة: PASS أو FAIL أو BLOCKED أو NOT RUN؛ اذكر السبب والقيود، ولا تحوّل الاختبارات غير المنفذة إلى نجاح.
10. سجّل استخدام الأدوات الآلية ونطاقها والتحقق اليدوي والـ SHA المرتبط في docs/AI_USAGE_LOG.md، واتبع إجراءات التعاون في docs/AI_COLLABORATION.md.
<!-- END SHARED POLICY -->

## Mandatory agent preflight

Before editing any file, complete and report every checkpoint:

1. Fetch the current remote state and inspect git status --short, the current branch, and the latest five commits.
2. Record the exact branch name and HEAD SHA. Confirm the task branch is based on the current authorized main SHA.
3. Confirm the required project documents exist, including AGENTS.md, docs/DECISIONS.md, and docs/IMPROVEMENT_ROADMAP.md.
4. Inspect the latest relevant GitHub Actions runs for the target SHA and classify each result.
5. List open PRs, inspect their changed-file lists, and read the latest review comments for any overlapping work.
6. If any required checkpoint cannot be completed, do not edit; report BLOCKED: <reason>.

## Change-size classification

Count changed files and the sum of added plus deleted lines (generated files may be excluded only when explicitly justified in the PR).

| Classification | Threshold | Required handling |
| --- | --- | --- |
| Small | At most 5 files and at most 300 changed lines | Isolated change and normal review |
| Medium | Exceeds Small but at most 10 files and 600 changed lines | Written plan and scope in the PR |
| Large | More than 10 files or more than 600 changed lines | Explicit human approval before writing |
| Architectural / sensitive | Any size affecting Core, Server, Unity, security, or CI policy | ADR when a decision changes; relevant specialist review before merge |

A task that exceeds its approved scope must stop and request approval before further edits.

## Agent collaboration

- Use one short-lived branch per task and one focused PR per change type.
- Check docs/AI_COLLABORATION.md before editing files that may overlap another open PR or agent task.
- Record tool use and evidence in docs/AI_USAGE_LOG.md.
- Keep all unexecuted checks explicitly marked NOT RUN or BLOCKED.


## Mission and truth
- Build a fair, responsive, server-authoritative multiplayer arena shooter for Android/iOS and desktop.
- Treat the repository source and recorded CI evidence as the source of truth. Never claim a build, test, security review, device test, deployment, or approval succeeded unless its result is recorded.
- The current product state is Prototype / Pre-release. Public competitive release is prohibited until every release gate in `docs/IMPROVEMENT_ROADMAP.md`, `docs/SECURITY.md`, and `docs/RUNBOOK.md` is evidenced as complete.
- During the source-import transition, work on `import/phase2-source` through PR #4. Do not merge it or rewrite history without explicit maintainer approval. After the import is accepted, use `main` as the canonical integration branch and PRs for all changes.

## Architecture boundaries
- `ArenaStrike.Core` owns deterministic integer-only simulation and protocol data. Keep it compatible with the declared Unity C# language/runtime profile; no Unity APIs, sockets, wall clock, rendering, or external SDKs.
- `ArenaStrike.Server` owns authoritative simulation ticks, player/session lifecycle, validation, rate limits, ingress controls, and operational metrics.
- `UnityClient` owns input capture, presentation, interpolation, local movement prediction, UI, audio, VFX, and platform integration. The client never decides authoritative damage, hits, kills, ammo, or final movement.
- Preserve one simulation authority, one tick owner, and one wire serializer. Do not add a networking engine, JSON library, package, service, or second simulation without a documented ADR in `docs/DECISIONS.md`.
- Never trust client-provided outcomes or forwarded headers from untrusted proxies.

## Mandatory workflow
1. Inspect the current branch, working tree, relevant files, open PR comments, and latest CI before editing.
2. Make small, isolated, reviewable changes. Keep commits scoped and explain why each change is needed.
3. Update the single architecture decision record `docs/DECISIONS.md` when changing architecture or admitting dependencies.
4. Update the relevant docs and phase log in the same PR as behavior changes.
5. Run the strongest available checks: `dotnet build ArenaStrike.sln -c Release`, `dotnet test ArenaStrike.sln -c Release`, `bash tools/verify-repo.sh`, `bash tools/smoke-test.sh`, Unity EditMode/PlayMode, platform builds, and applicable security checks.
6. Report each check as PASS, FAIL, BLOCKED, or NOT RUN, with commit SHA, run URL/ID, failure summary, and limits. A successful .NET test run does not imply Unity or device validation.
7. Fix root causes; do not weaken assertions, skip failing tests, silence scanners, or mark review threads resolved merely to obtain green status.
8. Never merge, publish, deploy, rotate credentials, change production infrastructure, or waive a release gate without explicit authorized human approval.

## Security and operations
- Production client connections use `wss://`; TLS terminates at a configured trusted ingress. Local development may use `ws://`.
- Configure explicit trusted proxy addresses/networks and WebSocket Origin policy for browser clients. Define a separate explicit policy for native clients that do not send Origin.
- Enforce connection, handshake, message-size, message-rate, timeout, and bandwidth limits at both edge and application layers. HTTP request limits alone do not protect established WebSocket sessions.
- Do not log credentials, tokens, private payloads, or unnecessary personal data. Use bounded-cardinality metrics.
- Pin GitHub Actions to full commit SHAs, use least-privilege permissions, and do not expose secrets to fork pull requests.
- Deploy immutable image digests, never `:latest`; retain rollback and incident procedures.

## Testing and release gates
- Add regression tests for every fixed defect.
- Validate fragmented and malformed WebSocket frames, invalid UTF-8/JSON, oversized messages, duplicate hello, disconnect races, slow readers, reconnect storms, and shutdown.
- Validate determinism with fixed-seed replay fixtures and cross-runtime state hashes.
- Run network impairment and load/soak tests before competitive release.
- Profile representative physical Android/iOS devices for frame-time percentiles, CPU/GPU, memory, GC, thermal behavior, battery, input, and network.
- A CI green result is necessary but not sufficient for release. Require security review, real device evidence, ingress validation, identity/auth and abuse-control decisions, observability, and human release approval.

## Documentation discipline
- Keep `docs/DECISIONS.md` as the only architecture decision file.
- Keep the roadmap in `docs/IMPROVEMENT_ROADMAP.md`, operational procedures in `docs/RUNBOOK.md`, security requirements in `docs/SECURITY.md`, and dated evidence in `docs/PHASE_LOG_*.md`.
- Do not create duplicate ADR directories or competing decision documents.
- Record assumptions, unresolved risks, owners/roles, acceptance criteria, and evidence. Never fabricate specialist approval.


## ChatGPT-connected developer integrations

- Use docs/INTEGRATIONS.md as the registry for the supported developer-side tool families and their boundaries. The tool inventory is a session snapshot, not proof of provider authentication or account-level authorization.
- Select only the provider that matches the task. Do not call every available plugin or distribute the same data across multiple providers.
- Use GitHub as the repository source of truth. Re-read the target branch, PR comments/reviews, and exact-head Actions results before writing.
- Coding agents may receive only a narrow, testable task and an authorized branch. Treat generated code as untrusted; inspect the complete diff, run applicable checks, and preserve the PR review gate.
- Research providers may receive public technical questions and sanitized non-sensitive context. Verify primary sources, versions, license terms, and dates; never upload secrets, player records, private logs, or credentials.
- Design, 3D, and media tools are authoring aids only. Check asset provenance, licensing, export format, performance budget, and Unity import results before committing assets.
- Airtable, Coda, Todoist, Fireflies, and Automations are optional project-management aids, not game data stores or autonomous release authorities. Use external workspaces only after their exact access and permissions are verified.
- Render, Vercel, Supabase, WebsitePublisher, and similar platforms are not approved production game infrastructure under the current ADRs. Do not create services, change infrastructure, deploy, or add runtime SDKs without a new approved ADR and explicit human authorization.
- API-key setup, OAuth-scope changes, email sending, external publishing, purchasing, and host-machine commands require explicit task-specific authorization. Never write secrets into the repository, Unity assets, prompts, logs, or artifacts.

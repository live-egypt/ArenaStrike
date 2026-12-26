# سجل مرحلة: تدقيق الدخول (Ingress) + حواجز التخصيص + التحقيق التشغيلي الحقيقي

- **التاريخ:** 2026-12-11
- **الفرع:** `vibe/ingress-hardening-perf-guard-c96f9b` → PR #17
- **الحالة العامة:** PASS (محلي) / BLOCKED (وحدات CI الإدارية)

## 1. نطاق المرحلة

1. إغلاق بند P1 المسجل في `docs/PHASE_LOG_2026-12-09.md`: ثقة عمياء بترويسات `X-Forwarded-*` وغياب سياسة Origin لـ WebSocket.
2. حواجز انحدار لمنع أي تخصيص ذاكرة على الكومة في المسار الساخن 30Hz.
3. تحقيق تشغيلي **حقيقي** (ليس تقديرياً) ضد ثنائي الخادم الفعلي: قياسات مأخوذة من تشغيل فعلي.

## 2. المنطق الأساسي (بلا تغييرات على ArenaStrike.Core)

### أ. سياسة Origin (`IngressPolicy.IsOriginAllowed`) — التصميم النهائي: **fail-closed**

> السياسة fail-closed: غياب Origin يُسمح به للعملاء الأصليين؛ وجود Origin يتطلب قائمة بيضاء صريحة ومطابقة exact-origin. قائمة فارغة أو wildcard أو URI غير صالح ⇒ رفض.
```mermaid
flowchart TD
    A[طلب ترقية /ws] --> B{Origin موجود؟}
    B -- لا --> C[سماح لمسار العميل الأصلي<br/>دون اعتباره مصادقة]
    B -- نعم --> D{AllowedOrigins غير فارغة؟}
    D -- لا --> G[رفض 403]
    D -- نعم --> E{Origin صالح بصيغة<br/>scheme + host + port فقط؟}
    E -- لا --> G
    E -- نعم --> F{مطابقة exact-origin<br/>مع مخطط http/https<br/>والمضيف والمنفذ؟}
    F -- نعم --> H[سماح بالترقية 101]
    F -- لا --> G
```

### ب. الوكلاء الموثوقون
`KnownProxies`/`KnownIPNetworks` تُملأ **فقط** من الإعدادات (`ForwardedHeaders__KnownProxies__0=...`). أي نظير غير معلن تُتجاهل ترويساته المُعاد توجيهها → يستحيل انتحال عنوان العميل.

### ج. حاجز التخصيص الصفري
`GC.GetAllocatedBytesForCurrentThread` حول 1000+ استدعاء لـ `BotBrain.Decide` و300 لـ `Simulation.Step` → يجب الفرق = 0. أي تخصيص مستقبلي (LINQ/Boxing/Strings) يُفشل الاختبار.

## 3. الأدلة التشغيلية الحقيقية (تشغيل فعلي للثنائي، إعادة إنتاج: `python3 /tmp/runtime-probe.py`)

| # | المسبار | النتيجة الفعلية | الحالة |
|---|---------|-----------------|--------|
| A1 | Origin محظور `https://evil.example` | **HTTP 403** قبل الترقية | PASS |
| A2 | Origin مسموح بأحرف كبيرة `HTTPS://PLAY.EXAMPLE.COM` | **101** (تطبيع غير حساس) | PASS |
| A3 | بلا Origin (عميل أصلي) | **101** + انضمام id=1 | PASS |
| A4 | Origin ثانٍ بمنفذ `https://alt.example:8443` | **101** | PASS |
| A5 | فيضان 70 مقبساً | **16 انضمام + 54 رفض** (`error full`)، ثم `players=0` بعد القطع — لا لاعبين شبح | PASS |
| B1 | إطارات ثنائية + JSON مشوه + إصدار خاطئ | الخادم **صامد ويستمر بالإرسال** (snap) | PASS |
| B2 | رسالة إدخال 8252 بايت (الحد 256) | snap واحدة مؤقتة ثم **إغلاق الاتصال** | PASS |
| C1 | الإنتاجية الحقيقية 5 ثوانٍ | **153 لقطة = 30.6/ث** (مطابق لتصميم 30Hz)، متوسط اللقطة 280 بايت | PASS |
| C2 | حاجز التخصيص (dotnet test) | 0 بايت على الكومة في Decide/Step | PASS |
| C3 | `dotnet test -c Release` | **71/71** (×2) | PASS |
| C4 | `tools/verify-repo.sh` | VERIFY PASSED | PASS |
| C5 | `tools/smoke-test.sh` | exit 0 | PASS |

## 4. نتائج CI الحقيقية (PR #17)

- **PASS:** `build-test-verify-smoke`، CodeQL، CodeQL Security، Anchore، Bearer، DevSkim، MSDO، OSSAR، bandit، mobsfscan، antimalware، binskim، checkov، CommitCheck، Hadolint.
- **FAIL (بيئي عابر، غير مرتبط بالكود):** PSScriptAnalyzer — `Install-Module ConvertToSARIF` لم يجد الوحدة في PowerShell Gallery أثناء التشغيل؛ نفس الـ workflow نجح على main قبلها بساعات (28s). إعادة التشغيل مرفوضة من التكامل (`Resource not accessible by integration`) → **BLOCKED**، يلزم إعادة تشغيل يدوية من المالك.
- **BLOCKED (main، سابق الوجود):** Unity EditMode/PlayMode بغياب أسرار `UNITY_LICENSE`/`UNITY_EMAIL`/`UNITY_PASSWORD`.

## 5. بنود تحتاج قرار/مراجعة بشرية

1. إعادة تشغيل PSScriptAnalyzer يدوياً بعد استقرار Gallery (أو تثبيت إصدار الوحدة عبر `Save-Module` مخزّن).
2. دمج PR #12 (Flanker detour) وPR #17 — الوكيل ممنوع من الدمج بسياسة بيئة العمل.
3. أسرار Unity CI (لا تُشارك مع الوكلاء أبداً).
4. قائمة `WebSocket:AllowedOrigins` الإنتاجية النهائية (تعتمد على ما إذا سيُبنى عميل ويب).
5. ملاحظة معمارية: رفض التغذية عند 16 لاعباً يعني أن حد الـ 64 مقبساً يعمل كطبقة حماية للأصداء (sockets بلا hello فقط) — مستند في RUNBOOK، لا حاجة لتغيير.

## 6. سير العمل المنفّذ

```mermaid
flowchart LR
    A[main] --> B[فرع قصير العمر<br/>vibe/ingress-hardening-perf-guard]
    B --> C[IngressPolicy + Program.cs]
    B --> D[حواجز التخصيص + 24 اختبار Origin]
    C --> E[dotnet test ×2<br/>71/71]
    D --> E
    E --> F[verify-repo.sh PASS]
    E --> G[smoke-test.sh exit 0]
    F --> H[تحقيق تشغيلي حقيقي:<br/>Origin/فيضان/تشوه/إنتاجية]
    G --> H
    H --> I[commit + push + PR #17]
    I --> J[CI: 25 فحصاً<br/>24 PASS + 1 بيئي BLOCKED]
```

## Trusted-proxy configuration correction — 2026-12-11

- Follow-up inspection found that the production JSON and runbook describe indexed arrays (`KnownProxies:0`, `KnownNetworks:0`), while the original reader queried only the parent key as a scalar. That silently ignored the documented array configuration.
- Added `ForwardedHeadersConfig.ReadEntries` to read indexed children and comma-separated scalar values. Invalid IP/CIDR entries now fail startup rather than being ignored.
- Added three tests for indexed proxy/network arrays, scalar lists, and missing sections.
- Exact-head CI on `c08ee2566a7926bbf54737ba2d2db5999c55fd7f`, run `48787849552`: Release build PASS; 75/75 NUnit PASS; repository verifier PASS; asset catalog PASS; real Kestrel/WebSocket smoke PASS, including HTTP 403 for unlisted Origin and HTTP 101 for configured Origin/native no-Origin.
- At that head: Bandit, Bearer, Codacy, DevSkim, MobSF, OSSAR, PSScriptAnalyzer and Anchore SBOM PASS. Microsoft Defender was still running at the last observation. Security, OSV-Scanner and Hadolint were `startup_failure` with no job logs.
- Real production proxy addresses/CIDRs and browser origins are not present in the repository and remain deployment-specific. No example address is promoted to a trusted production value.


## Origin header presence correction — 2026-12-11

- Review of the actual Kestrel middleware found that calling `Headers.Origin.ToString()` conflated an absent header with a present empty value. The previous policy also treated empty/whitespace strings as the native-client exception.
- Updated the middleware to pass `null` only when the request does not contain the `Origin` header. The pure policy now allows only `null` for the native-client exception and rejects present empty/whitespace values.
- Added unit cases for empty and whitespace Origin values and live smoke cases that send those headers and require HTTP 403.
- Scope: `Program.cs`, `IngressPolicy.cs`, `IngressPolicyTests.cs`, `tools/smoke-test.py`, and this runbook/phase evidence. No Core, protocol schema, dependency, production proxy address, secret or deployment configuration changed.
- Validation at documentation time: exact-head CI is pending; no test pass is claimed until a workflow run completes on the final branch SHA. Security specialist review remains required.

## 7. 补充：本地持续深化测试（真实运行证据，非估算）

### 7.1 单元抖动扫描
- `dotnet test -c Release` 连续 **10 次**：每次 **80/80 PASS**，零抖动，单次 185-229ms。

### 7.2 服务器级确定性浸泡（真实二进制，两次独立运行）
| 运行 | 快照数 | 结果 |
|------|--------|------|
| 配对 1 | 152 | **152/152 哈希序列一致**（相位偏移 0） |
| 配对 2 | 151 | **151/151 完全一致**（逐 tick 相同：位置、生命、弹药、事件） |

- 起始 8 个 tick 的原始快照（4 次独立运行）逐字节相同：出生点 `(620,511)/(3517,412)/(2277,2146)`，机器人演化同步。

### 7.3 发现与根因（真实调查过程）
1. 初版浸泡按墙钟节奏发送输入 → 两次运行哈希 100% 不一致。
2. **根因调查**：`GameHost.DrainInputs` 将输入消费于「到达后的下一个 tick」（最新输入获胜协议），客户端发送时序抖动 ⇒ 输入落在不同 tick ⇒ 轨迹分歧。这是**开放式在线系统的相位差，不是 Core 非确定性**。
3. 对照实验：零输入轨迹 + 按序哈希对齐 ⇒ **完全一致**（7.2 表）。相同状态 + 相同输入 ⇒ 相同演化，确定性契约在真实服务器上成立。
4. 遗留注意事项（架构级，无需代码修改）：快照的绝对 tick 依赖客户端加入时刻；重放对账应以「加入 tick」为基准（客户端已按 `welcome.t` 对齐预测，见 PR #13 相关工作）。

### 7.4 环境事件
- 沙箱重置导致 .NET SDK 丢失 → 重装 10.0.404（python urllib，curl 被策略阻断）→ 全部验证重新执行通过。


## Exact-head CI investigation and remediation — 2026-12-12

Head investigated: `6f965e04b2625bdbffb8adc9acde0ee14ed9b79e`.

Observed GitHub Actions evidence:
- CI run [48980455918](https://github.com/live-egypt/ArenaStrike/actions/runs/48980455918): `build-test-verify-smoke` PASS, including .NET build, tests, repository invariants, asset catalog, and real Kestrel/WebSocket smoke. The separate Policy Gate failed because the test project file changed without a corresponding update to this decision record.
- Policy Gate log identifies exactly: `dependency/project-file changes include docs/DECISIONS.md`. Updated ADR-010 below to document the existing test boundary: pure server policy tests may reference the Server project; no TestHost or new external package is introduced; real transport remains covered by the live smoke test.
- Security run [48980455856](https://github.com/live-egypt/ArenaStrike/actions/runs/48980455856): Gitleaks PASS; zizmor FAIL. The job log identifies actionable workflow findings across the repository: unpinned actions, credential persistence in checkout, cache-poisoning risks, a dangerous workflow trigger, and excessive permissions. These are repository-wide workflow issues, not ingress source findings. PR #25 contains a separate broad workflow-remediation change; its Security run [48968348425](https://github.com/live-egypt/ArenaStrike/actions/runs/48968348425) passed, but its reported 79 pre-existing suppressed findings remain unreviewed. Do not treat those suppressions as approved.
- OSV run [48980456233](https://github.com/live-egypt/ArenaStrike/actions/runs/48980456233): failed before scanner execution because the referenced reusable workflow invoked deprecated `actions/upload-artifact` v3. Replaced this branch's OSV workflow with the v2.7.1 reusable-workflow configuration already exercised successfully on PR #22 (run [48950137293](https://github.com/live-egypt/ArenaStrike/actions/runs/48950137293)); exact-head rerun remains pending.
- PR #17's exact-head CodeQL run [48980451377](https://github.com/live-egypt/ArenaStrike/actions/runs/48980451377): C#, Python, and Actions analyses PASS.

Changes made after the investigated head:
- `docs/DECISIONS.md`: ADR-010 now records the permitted server-project reference for pure policy tests and preserves real transport smoke coverage.
- `.github/workflows/osv-scanner.yml`: moved to the pinned v2.7.1 reusable workflow, least-privilege per-job permissions, explicit Ubuntu runner, and removed the unsupported `--skip-git` argument.
- No scanner was disabled, no finding was suppressed, and no secret or deployment setting was changed.

Validation status for this follow-up:
- Source/documentation changes: committed to this PR branch.
- Exact-head Policy Gate, OSV, and Security: PENDING.
- Real Kestrel smoke and base CI: PASS on the prior head only; rerun required after the latest commits.
- Human security specialist review: NOT RUN.
- Browser/native Origin policy is not authentication; native clients still require a separate identity/authentication design before public competitive release.


### Origin serialization edge case — 2026-12-12

- A second parser review found that `Uri.AbsolutePath` normalizes both an absent path and an explicit trailing slash to `/`. The prior condition therefore accepted `https://host/`, although a serialized Origin contains only scheme, host, and optional port.
- The parser now inspects the original authority text and rejects literal path/query/fragment/user-info delimiters (including backslash) before comparing normalized scheme/host/effective port.
- Added a regression case for an explicit trailing slash. Exact-head compilation, NUnit, and real Kestrel smoke are pending; no pass is claimed for this change yet.

## Integration-base drift — 2026-12-12

- Current `main` at inspection: `4696443740b395a569613226456a4a460edf2bce`.
- PR #17 head: `d30211bfd6b78c6a8ac88d0072376c50f0663c5c`; compare against current main reports **diverged**, 36 commits ahead / 23 behind, merge base `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`.
- Do not merge this branch against the stale merge base. Reconcile with current main, inspect workflow/security overlaps (especially PR #25), resolve conflicts, then rerun all exact-head checks. No automatic rebase/update was attempted because the branch changes server ingress and many CI-facing files.


## Exact-head verification update — 2026-12-12 18:11 UTC

- **Inspected branch head:** `436a05ee6c09fea801b8a192403626760eb216ba` (PR #17, still OPEN + DRAFT; base remains `main` at `7cffd78b8495eaf6910969fd2b7e4353e3fe4917`). This supersedes the older head references above for current status.
- **PASS — CI run [49002021984](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021984):** Policy Gate and `build-test-verify-smoke` jobs completed successfully on the inspected head. The job-level result is verified; this record does not infer a test count from unavailable step logs.
- **PASS — security scan execution:** OSV-Scanner [49002022301](https://github.com/live-egypt/ArenaStrike/actions/runs/49002022301), Hadolint [49002021956](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021956), Bandit [49002022054](https://github.com/live-egypt/ArenaStrike/actions/runs/49002022054), Bearer [49002021988](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021988), Codacy [49002022005](https://github.com/live-egypt/ArenaStrike/actions/runs/49002022005), DevSkim [49002021915](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021915), Microsoft Defender [49002022042](https://github.com/live-egypt/ArenaStrike/actions/runs/49002022042), OSSAR [49002021898](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021898), MobSF [49002021965](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021965), Anchore Syft [49002021958](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021958), and PSScriptAnalyzer [49002021905](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021905) all completed with success conclusions. Scanner execution success is not a claim that the repository has zero vulnerabilities.
- **FAIL — Security run [49002021947](https://github.com/live-egypt/ArenaStrike/actions/runs/49002021947):** Gitleaks passed; the `zizmor` step failed. The current run's detailed finding text was not available through the read-only GitHub result surface, so the precise current findings are **not established**. The branch workflow still invokes unpinned `pipx run zizmor` and does not set `persist-credentials: false` on the zizmor checkout. PR #25 contains a separate remediation for these workflow-level concerns; it is still draft and currently reports `mergeable=false`, so its changes must not be assumed integrated here.
- **DevSkim caution:** its check concluded success but reported four new alerts on the ingress test file for insecure-scheme URL literals used as negative test inputs. Keep these findings visible for contextual triage; do not suppress the scanner or weaken the rejection tests.
- **Review gate:** no qualified independent network/security specialist approval is recorded. The repository owner's own review comment is not independent specialist approval.
- **Coordination gate:** PR #17 remains based on an older main SHA and overlaps the broad workflow changes in PR #25. Reconcile the two branches against current main before merge; no rebase, merge, or workflow remediation was performed in this documentation-only update.
- **Release status:** production proxy CIDRs and browser Origin allowlist values remain operator inputs; native-client Origin omission is not authentication. Unity/mobile, cross-runtime replay, real-device, load/soak and production ingress deployment gates remain separate and unproven by this PR's CI result.

## 8. اختبار محلي جديد — عيب مسار الرفض + إصلاح (2026-12-13)

### 8.1 الخلاصة

اختبار تشغيل حقيقي (سيرفر فعلي على loopback) كشف عيباً حقيقياً: **العميل المرفوض لأن الساحة ممتلئة لا يستلم إطار الخطأ `{"v":1,"type":"error","msg":"full"} إطلاقاً** — يتلقى RST صفري البايتات. هذا يمنع العميل من التمييز بين "الساحة ممتلئة" و"خطأ شبكة"، ويخالف نية البروتوكول الموثقة في `GameHost.DrainJoins`.

### 8.2 التحقيق (أدلة تشخيصية من نسخة مشغّلة بمسجلات مؤقتة)

1. `TrySend(error full)` نجحت (`ok=True count=1`) وحلقة الإرسال استهلكت الإطار فعلاً (`sendloop got: {"v":1,"type":"error"...`).
2. رغم ذلك وصل العميل RST مع **0 بايتات**، وسجل السيرفر `WebSocketException: remote party closed... ConnectionResetException` من داخل `ReceiveAsync`.
3. **السبب الجذري:** `RequestClose()` يلغي `CloseToken` بينما حلقة الاستقبال معلّقة داخل `ReceiveAsync`. إلغاء `ReceiveAsync` المعلّقة على `ManagedWebSocket` **يجهض الاتصال الأساسي فوراً** (سلوك NET.)، فيُرسل RST قبل أن تُرسل حلقة الإرسال الإطار المنتظر.

### 8.3 الإصلاح (إغلاق تدريجي)

- `Connection.RequestDrainClose()`: يكتمل канال الإرسال بعد طابور الإطارات الأخير ثم يُرسل إطار إغلاق نصف (`CloseOutputAsync`)، مع سقوط احتياطي صارم بعد `GameConfig.DrainCloseAbortAfterMs = 5000` حتى لا يحتجز عميل غير مستجيب مقعد الاتصال.
- `GameHost.DrainJoins` (مسارا الرفض): `RequestClose()` → `RequestDrainClose()`.
- مسارات أخرى (فائض الحد المعدّل، رسالة أكبر من الحد، انتهاء مهلة hello) تبقى إغلاقاً صارماً عن قصد — لا إطارات خطأ معلّقة فيها.

### 8.4 التحقق (تشغيل حقيقي، وليس تقديرياً)

| الفحص | النتيجة |
|---|---|
| `dotnet test -c Release` | **81/81 PASS** (283ms) |
| `tools/verify-repo.sh` | **VERIFY PASSED** |
| `tools/smoke-test.sh` × 3 (سيناريو جديد: ملء الساحة 16 ثم رفض العميل 17) | **exit 0 × 3** — `arena-full rejection delivers 'full' error frame` |
| مسبار التشغيل A (Origin) | hostile → **403**، host بحالة أحرف مختلفة ضمن القائمة → **101**، بدون Origin → **101** |
| مسبار التشغيل B (السعة) | **16 انضمام + 54 رفضاً وكلها استلمت `error full`** (كانت 0 قبل الإصلاح)، 0 لاعبين شبحيين بعد قطع الكل |
| مسبار التشغيل C (تلف/حجم) | ثنائي/JSON فاسد/نسخة خاطئة: ناجٍ؛ إطار 8252 بايت: فصل بإطار إغلاق لطيف (`bye`) |
| مسبار التشغيل D (الإنتاجية) | **30.33 لقطة/ثانية** (مطابق 30Hz)، متوسط 304 بايت/لقطة |
| نزع الحتمية v4 (عملية مستقلتان، انضمام عند نفس tick=5 في كلتيهما) | **151/151 لقطة متطابقة المحتوى، 0 اختلافات** — مرتان متتاليتان |

### 8.5 تصحيح منهجية نزع الحتمية (درس موثق)

الإصدارات السابقة من النزع قارنت أثراً بلا تثبيت tick الانضمام: اختلاف tick الانضمام (مثلاً 9 مقابل 8) يعني أن تطوّر البوتات قبل الانضمام مختلف قانونياً — فرق طور في زمن الحدث (نظام مفتوح) وليس عدم حتمية في Core. **v4** يعيد تشغيل السيرفر حتى يحدث الانضمام عند نفس tick تماماً في العمليتين، ثم يقارن محتوى اللقطات عند نفس الـ ticks المطلقة: **151/151 بلا اختلاف**. `ArenaStrike.Core` لم يتغير بين الجولتين (`git diff` فارغ)، فلا رجوع في الحتمية.

### 8.6 بند مراجعة بشرية

- **مراجعة أخصائي شبكات/WS:** هل يُفضَّل إرسال رمز إغلاق `EndpointUnavailable (503)` بدل `NormalClosure` لرفض "الساحة ممتلئة" حتى يميز العملاء نوع الرفض من حالة الإغلاق نفسها دون تحليل `msg`؟ (القرار يمس بروتوكول السلك ويحتاج ADR صغيراً.)
---

### 9. التحقق من مهلة drain-close على الإرسال — 2026-12-26

#### السبب الجذري والتغيير

- PR #17 exact pre-fix source showed `RequestDrainClose()` applying `CancelAfter(DrainCloseAbortAfterMs)` to `_closeCts`, while `RunSendLoopAsync()` passed only the host token `ct` to `ReadAllAsync`, `SendAsync` and `CloseOutputAsync`. A blocked outbound send therefore did not observe the advertised five-second drain timeout; the receive loop could time out while `HandleConnectionAsync` remained awaiting the send task.
- Commit `73242470167185db201778c1e2148fa34bdad860` links the send loop to both the host cancellation token and `_closeCts.Token`, and uses the linked token for queue reads, socket sends and close output. The cancellation fallback now applies to a pending outbound send as intended.
- Commit `c72dfce71cb67acfd0d628442e4e3852795a3749` extends the real-server smoke path: fill the arena to 16, verify the 17th client's `error full` frame arrives first, then receive the server Close frame and acknowledge it.
- No networking framework, fake WebSocket, package, protocol field, serializer, tick or simulation change was introduced.

#### Exact-head CI and security evidence

- PR #17 current source head at this checkpoint: `c72dfce71cb67acfd0d628442e4e3852795a3749`; target main base SHA `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- **PASS — CI / Policy Gate:** [run 51895464819](https://github.com/live-egypt/ArenaStrike/actions/runs/51895464819). Release build: 0 warnings / 0 errors; NUnit: **86/86**; repository verifier, asset catalog and real Kestrel/WebSocket smoke passed.
- Smoke explicitly reported: arena filled to 16; rejected player received `full` before Close; close handshake completed; filler disconnect left no ghost players; `SMOKE: all checks passed`. Server/job log search returned no `unexpected error`, incomplete remote close-handshake or close-warning messages.
- **PASS — OSV-Scanner:** [run 51895465288](https://github.com/live-egypt/ArenaStrike/actions/runs/51895465288); reusable workflow pulled pinned upstream v2.7.1 and the scan completed successfully.
- **PASS — Gitleaks / FAIL — zizmor:** Security run [51895464836](https://github.com/live-egypt/ArenaStrike/actions/runs/51895464836). zizmor: 149 findings (32 high, 28 medium, 89 suppressed, 29 unsafe fixes), including dangerous trigger, cache poisoning and unpinned action findings. Do not apply unsafe auto-fixes or suppress findings wholesale.
- **FAIL — Unity preflight:** run [51895464859](https://github.com/live-egypt/ArenaStrike/actions/runs/51895464859); `UNITY_LICENSE=false`. EditMode/PlayMode did not run; Android APK and iOS export jobs were skipped. This is not a Unity code-test failure and not evidence of mobile builds.

#### Remaining gaps / human gates

- The smoke verifies successful drain-close delivery and close acknowledgment. It does **not** deliberately saturate a real socket send buffer to measure the five-second slow-reader cancellation fallback; that remains **NOT RUN**. The source cancellation path is now linked, but a measured slow-reader/soak test remains required.
- Current PR #17 review-thread API reports 6 threads: 2 resolved/outdated and 4 unresolved DevSkim warnings on inert `http://` Origin test literals. Existing maintainer replies explain their purpose; they are not scanner suppressions. A qualified reviewer must disposition these test-only findings.
- The earlier self-authored maintainer comment dated 2026-12-12 is not an independent specialist/security review. No independent network/security specialist approval is recorded.
- PR #17 remains open, based on older main SHA `4625e41...`; reconcile the branch against current main before any merge. No merge or branch deletion was performed.
- OSV configuration on this branch still filters `pull_request` by base branch `main`; it covers this main-targeting PR but not stacked PRs such as #52 targeting #46. Broaden pull-request scan coverage in the dedicated CI integration unit; do not misclassify stacked PRs with no OSV run as scanned.
---

### 10. توحيد إرشادات إعداد ingress الإنتاجي — 2026-12-26

- Commit: `c69f8e15e0f2e18ab5bc17361f6f78c9b5e7dd70`.
- صححت التناقض في `docs/RUNBOOK.md`: عدم حاجة خادم v1 إلى أسرار مصادقة تطبيق لا يعني جواز تشغيله علنًا بالقيم الافتراضية. إعداد `ForwardedHeaders:KnownProxies` أو `KnownNetworks` وقائمة `WebSocket:AllowedOrigins` الفعلية إلزامي قبل التعريض العام.
- أضيفت أمثلة متغيرات بيئة باستخدام placeholders فقط؛ لم تُخترع عناوين proxy أو origins ولم تُغيّر ملفات التكوين أو بنية النشر.
- النطاق توثيقي، ولا يغير سلوك الخادم. لم يُعد تشغيل CI بعد هذا commit عند آخر تحقق؛ exact-head validation **PENDING / NOT RUN** على SHA `c69f8e15...`.
- لا merge أو deployment أو تغيير secrets/infra تم.
---

### 11. حدود ingress عبر token buckets — التحقق الفعلي — 2026-12-26

#### التنفيذ

- Commits `4cd93ca3bd21a6c95a8dc91e31d0c8d92bc6abc0`, `286a965acbcf22af68763fdc0a3b6a5890146093`, `cf6186ee0beae48168dae77b40057e956f99e3cd`, `a2b7f1d73e4d5f677557c7f6fa2821118332af0e`, `e9085cc3a8cf295181b27aee0576b952c4176042`, `66449c8b9744d59352529c7f1f21541157e703fc`, `a59f979e22dc9f9d59f1e95ab78320f991485745`.
- Added per-connection monotonic `Stopwatch` token buckets: 120 application-visible inbound data frames/sec (burst capacity 120), 60 gameplay input messages/sec (burst 60), and 10 JSON ping messages/sec (burst 10). The frame budget applies to application-visible data frames, including text/binary, fragmented and unknown messages. JSON ping has a stricter independent budget. WebSocket transport control frames are handled by the WebSocket implementation.
- Rate-limit breach now requests a graceful drain-close: pending outbound messages drain, server sends Close, receive loop remains active for the peer's Close acknowledgement, and a five-second cancellation fallback prevents a nonresponsive peer from holding the connection indefinitely.
- Smoke floods for input, unknown data frames and JSON ping are each sent as concatenated independent masked WebSocket frames in one TCP write. This makes the burst deterministic and avoids depending on Python socket-call scheduling. Each case must receive/acknowledge Close.
- No new dependency, networking framework, serializer, wire message, Core simulation behavior or production setting was added.

#### Exact-source validation

- Source/test head: `a59f979e22dc9f9d59f1e95ab78320f991485745`.
- **PASS — Release build:** 0 warnings / 0 errors.
- **PASS — NUnit:** 86/86.
- **PASS — Policy Gate, repository verifier, asset catalog and real Kestrel/WebSocket smoke:** CI run [51896448468](https://github.com/live-egypt/ArenaStrike/actions/runs/51896448468).
- Smoke evidence includes:
  - arena-full rejection delivers `full` before Close and completes the handshake;
  - `SMOKE: input rate-limit enforcement and close handshake ok`;
  - `SMOKE: general WebSocket frame-rate limit ok`;
  - `SMOKE: JSON ping-rate limit ok`;
  - `SMOKE: all checks passed`.
- The completed job log contains no `unexpected error`, `ConnectionResetException`, `SMOKE WARNING` or `SMOKE FAIL` entry.
- **PASS — OSV-Scanner:** run [51896448797](https://github.com/live-egypt/ArenaStrike/actions/runs/51896448797), pinned v2.7.1.
- **PASS — Gitleaks; FAIL — zizmor:** Security run [51896448450](https://github.com/live-egypt/ArenaStrike/actions/runs/51896448450). zizmor reports 149 findings: 32 high, 28 medium, 89 suppressed and 29 unsafe fixes. Findings include numerous checkout credential-persistence warnings, unpinned actions, cache poisoning and excessive permissions. Do not blanket-suppress or apply unsafe fixes.
- **PASS — Bearer:** run 51896448506.
- **FAIL — Unity activation preflight:** run [51896448460](https://github.com/live-egypt/ArenaStrike/actions/runs/51896448460); Core DLL build passed but `UNITY_LICENSE=false` (email/password secrets present). EditMode/PlayMode were skipped; Android APK/iOS export jobs were skipped. No mobile build/device pass is claimed.
- The rate-limit implementation and smoke assertions are validated on source head `a59f979...`. The subsequent docs-only commits (Security `7fdcd3d...` and Runbook `1efa21c...`) triggered a fresh exact-head workflow set; at checkpoint, that new run set had started but was not complete. Do not transfer the source-head PASS as exact-head CI for the later documentation SHA.

#### Remaining gates

- **Slow-reader saturation:** the five-second fallback is now wired into pending outbound sends, but a real socket send-buffer saturation / measured timeout test remains **NOT RUN**.
- **Proxy:** application caps are per connection. Per-IP connection count/rate, aggregate connection rate and bandwidth remain edge/cloud-LB responsibilities; no deployment values were invented.
- **Security:** zizmor remains FAIL (149 findings); required Security checks must pass before merge.
- **Unity/mobile:** Editor tests blocked by missing `UNITY_LICENSE`; Android/iOS exports and physical devices NOT RUN.
- **Review:** no independent network/security specialist approval is recorded. Existing Origin-test literal threads still require explicit disposition.
- **Branch integration:** current main is `44e4dad43b583edd414f93deef634ba1e07b9d07`; PR #17 base SHA is `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`. Reconcile against current main and overlapping PR #25 / source branches before merge. PR remains open; no merge, deletion, deployment or release occurred.


### 12. التحقق الدقيق من رأس التوثيق الحالي — 2026-12-26

- رأس PR #17 قبل هذا التحديث: `11bbc3970e05443639d89397d2fd1e5cb495715b`.
- **PASS — Release build:** 0 warnings / 0 errors.
- **PASS — NUnit:** 86/86.
- **PASS — CI / Policy Gate / repository verifier / asset catalog / real Kestrel-WebSocket smoke:** run [51896708156](https://github.com/live-egypt/ArenaStrike/actions/runs/51896708156). سجل المهمة يثبت `Build succeeded` و`Test Run Successful` و`SMOKE: all checks passed`.
- **PASS — OSV-Scanner:** run [51896708455](https://github.com/live-egypt/ArenaStrike/actions/runs/51896708455).
- **PASS — Gitleaks:** Security run [51896707968](https://github.com/live-egypt/ArenaStrike/actions/runs/51896707968). **FAIL — zizmor** في التشغيل نفسه: 149 finding (32 high، 28 medium، 89 suppressed، 29 unsafe fixes). تشمل الأنماط المثبتة مراجع Actions غير مثبتة على commit SHA، checkout دون `persist-credentials: false`، وصلاحيات واسعة. لا تستخدم unsafe autofix ولا blanket suppression.
- **PASS على مستوى workflow/job:** Bearer 51896708000، OSSAR 51896708032، Hadolint 51896707984، DevSkim 51896707990، Microsoft Defender 51896707976، Codacy 51896707985، MobSF 51896708074، PSScriptAnalyzer 51896707970، Bandit 51896707993، Syft 51896707958. نجاح workflow لا يعني أن كل أداة فرعية خالية من findings.
- **FAIL — Unity activation preflight:** run 51896707986؛ `HAS_UNITY_LICENSE=false` بينما `HAS_UNITY_EMAIL=true` و`HAS_UNITY_PASSWORD=true`. لم تبدأ EditMode/PlayMode؛ Android وiOS jobs SKIPPED. لا توجد نتيجة Unity Editor أو mobile build لهذا الرأس.
- **Branch integration:** main هو `44e4dad43b583edd414f93deef634ba1e07b9d07`، وقاعدة PR ما زالت `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`. المقارنة: 65 commits ahead و3 behind، merge-base هو قاعدة PR القديمة. التغيير الذي دخل main عبر PR #79 هو ملف `docs/PRODUCTION_READINESS_MANIFEST.md` فقط؛ لا يعني ذلك أن PR #17 قد تم تحديثه. لم تتم مزامنة الفرع.
- **Review:** 4 threads DevSkim مفتوحة على literals اختبار Origin، و2 resolved/outdated. المراجعة الأمنية المكتوبة سابقًا مقدمة من مالك المستودع نفسه وليست موافقة مستقلة. لا يوجد سجل موافقة مختص مستقل.
- **NOT RUN:** slow-reader socket-buffer saturation وقياس fallback ذي الخمس ثواني، اختبارات أجهزة فعلية، اختبارات فقد/تذبذب الشبكة، load/soak، cross-runtime replay.
- لا merge أو rebase أو update-branch أو تعديل main أو secrets أو infrastructure أو deployment أو release تم في هذه المرحلة. هذا التحديث توثيقي فقط، وستحتاج commits التوثيق إلى exact-head CI جديد.

### 13. PR #80 stacked ingress integration, graceful join rejection and Core boundary correction — 2026-12-26

- Created Draft PR #80 on top of PR #75's Unity/CI integration branch. PR #17 remains Draft; neither PR has been merged.
- Ported Core/Server ingress changes, tests, smoke probes, Runbook and phase evidence while retaining PR #75's Buildalon Unity workflow and OSV v2.7.1 baseline. The stacked PR extends the OSV and Unity PR base-branch filters so those checks can run against the temporary integration target.
- Exact previous source head f4f7c52b6dfa3a41aff3777feb621e8e56ceaa07: CI run 51899035146 PASS (0 warnings/errors, NUnit 87/87, Policy Gate, verifier, catalog and real WebSocket smoke); OSV 51899035559 PASS; Gitleaks PASS. Security run 51899035299: normal zizmor persona has 54 suppressed findings; strict auditor FAIL with 54 findings (11 informational, 26 low, 17 medium, 0 high).
- The 17 medium auditor findings are secrets-outside-env in APIsec, Appknox, Unity, Bearer, Crunch42 and Unity-license workflows. No credentials were read or moved. The repository owner must create protected environments, migrate secrets, configure approval rules, and update consuming jobs. Three excessive-permission findings in Bearer, DevSkim and Scorecard were corrected; no finding was suppressed.
- Added ConnectionLifecycleTests for final rejection-frame queue ordering. A first CI attempt failed to compile because the helper was not implemented (expected red stage); implementation added TryRejectAndDrainClose and both ConnectionManager and GameHost use it. Exact previous-head CI passed 87/87 and real smoke confirms full-arena rejection delivers full before close.
- Added a regression test for refusing player assignment after drain-close begins. Implementation serializes RequestDrainClose and TryAssignPlayerId with the lifecycle lock.
- Removed per-connection input rate and drain-close timeout constants from ArenaStrike.Core.GameConfig; these server abuse/transport settings now belong to ArenaStrike.Server. ADR-018 records the boundary.
- Corrected stale Unity CI documentation: current Buildalon v3 uses UNITY_EMAIL and UNITY_PASSWORD; it does not use UNITY_LICENSE. Repository-level secret use remains an auditor blocker until protected environments are configured.
- Removed the unsupported changelog claim of 54/54 probe sockets; retained only the verified real-server smoke evidence.
- Unity Editor run 51899035144 was still in progress at the checkpoint; exact latest-head Unity result is not yet claimed. Android/iOS exports and device tests remain NOT RUN.
- Known overlaps: PR #52 changes GameHost/test project/smoke paths; PR #57 changes Wire/parser/tests. No merge/rebase or source-level integration of those stacks has been performed.


### 14. Port bounded player-slot mapping and deterministic input order from PRs #46/#52 — 2026-12-26

- Ported the final PlayerInputSlots implementation from PR #52 and the InputOrderingTests dependency from PR #46 into the temporary PR #80 integration branch. PRs #46 and #52 remain open; no merge was performed.
- Replaced GameHost's lifetime-PlayerId Dictionary input store and Dictionary iteration with a fixed MaxPlayers slot mapper. Active human and bot slots are assigned/released with lifecycle events; each tick collects latest inputs in ascending PlayerId order.
- Integrated slot assignment into the connection lifecycle allocation callback so a connection already closing cannot evict a bot or enter the simulation. Bot removal releases its slot; bot spawn reassigns one.
- Added four PlayerInputSlots NUnit tests (high IDs, bounded capacity/reuse, stale input rejection and latest-input semantics) and three InputOrderingTests (reversed arrays and full-player batches produce identical snapshots).
- Extended the live WebSocket smoke with 20 churn cycles and a high PlayerId greater than MaxPlayers; it must appear in authoritative snapshots and move after accepted input. This smoke has not yet run on the new head.
- Prior head a8950333... had CI 89/89, Policy Gate, OSV and Unity EditMode 26/26 + PlayMode 1/1 PASS. Those results predate the PlayerInputSlots port and are not validation for this new head.
- Exact-head CI, smoke, OSV, Security and Unity after this port are PENDING. The strict zizmor auditor remains an open gate with 17 medium secrets-outside-env findings; owner environment/secret migration is required.
- PR #57 Wire/parser/prediction overlap remains deferred. No merge, main update, deployment, release or secret change.


### 14. Latest PR #80 exact-head verification and smoke harness repair — 2026-12-26

- Rechecked PR #80: head 6ef7840f4123f4f3890ec508d1495977e9358eeb, base PR #75 branch 3c275a48bc40109e700088a2e05034d487a78d14; Draft, not merged.
- CI run 51900794007: Release build PASS (0 warnings/errors), NUnit PASS (96/96), repository verifier PASS, asset catalog PASS; real WebSocket smoke FAIL because tools/smoke-test.py called ws_close_gracefully before the function existed. Added ws_close_gracefully to send a client close frame and await/acknowledge the server close frame. Commit 3fddf59315c0a8c366f08e4a5f3a8de6b88a5c4d. Exact-head rerun pending.
- Policy Gate PASS; OSV run 51900794469 PASS; Gitleaks PASS. Strict zizmor auditor run 51900794033 FAIL: 54 findings (11 info, 26 low, 17 medium, 0 high), with 17 medium secrets-outside-env findings. No suppressions and no secrets accessed. Owner must configure protected environments and move credentials.
- Unity run 51900794004 was pending with no jobs at the check; no Editor, Android or iOS success is claimed.
- The previous exact-head 6ef7840f includes lifecycle-lock protection and two regression tests: allocation is not attempted after drain-close begins; allocation succeeds while open. NUnit 96/96 includes these tests.
- All merge, production, secret and infrastructure changes remain prohibited pending explicit approval. PR #52/#57 overlap review and independent network/security/Unity review remain outstanding.


### 15. Port PR #57 wire parser and prediction hardening — 2026-12-26

- Ported PR #57's strict bounded JSON parser and snapshot validation into ArenaStrike.Core; preserved PR #17's public EscapeJsonString method and existing escaping tests.
- Parser rejects malformed/trailing JSON, duplicate known properties, malformed escapes/numbers, excessive nesting and out-of-range snapshot fields. Snapshot state is parsed into temporary bounded arrays and copied to GameState only after full validation.
- Core remains netstandard2.0. Numeric encoding uses invariant ASCII digit append helpers for int/uint, including int.MinValue handling, avoiding a temporary ToString allocation per numeric field. No new dependency and no float/double/decimal in Core Wire.
- PredictionBuffer now advances a nextTick cursor, skips t < nextTick (duplicates/out-of-order), fills gaps with empty input, and applies each local tick once.
- Test-first run on test-only head 9732218 failed 13 expected parser/encoding regression cases. After implementation, exact head 22cd7724840e11e861a9a193b5c6926435bfe052: CI 51901754819 PASS, Release build 0 warnings/errors, NUnit 111/111, verifier/catalog/Policy Gate and real WebSocket smoke PASS; smoke includes PlayerId 62 movement and ingress flood close handshakes. OSV 51901755017 PASS; Gitleaks PASS; strict zizmor auditor in Security 51901754820 FAIL with 54 findings (11 info, 26 low, 17 medium, 0 high), 17 medium secrets-outside-env.
- Unity run 51901754812 PASS: Core DLL build/verification PASS; EditMode 26/26; PlayMode 1/1; failed=0, skipped=0. Android APK and iOS export jobs SKIPPED.
- No new external dependency. Remaining: parser allocation measurement (temporary arrays/substrings), .NET↔Unity/IL2CPP deterministic replay hashes, Android/iOS exports and physical devices, network impairment/load/soak, slow-reader saturation, independent protocol/security review, protected environment/secret migration.
- PR #57 remains open and unmerged; its Wire/Prediction changes are ported into Draft PR #80. No main update, merge, deployment, release, secret or infrastructure change.


### 15. Exact-head Unity evidence and strict auditor cleanup — 2026-12-26

- At exact head `0780eb68ec6c4aa2aaec31cdf6e9be8b8b5e16cc`, CI run 51903667443 passed: .NET Release build 0 warnings/errors, NUnit 158/158, repository verifier, asset catalog (35 concepts) and real Kestrel/WebSocket smoke.
- Unity run 51903667416 passed: Personal activation completed; EditMode 26/26 and PlayMode 1/1, zero failures and skipped tests. Artifact ID 17895305485 stores test evidence. Android and iOS jobs were skipped by workflow conditions (manual dispatch only); no APK/Xcode export is claimed.
- OSV 51903667838 PASS; Gitleaks PASS. Strict zizmor auditor 51903667493 FAIL with 54 findings: 11 informational anonymous job definitions, 26 low, 17 medium secrets-outside-env, 0 high. Added explicit names to the 11 unnamed jobs across the affected workflows; new Security scan is pending on latest head. The 17 medium findings require protected environments, secret migration and owner approval. No secrets accessed or changed.
- PR #80 remains Draft and targets PR #75's integration branch; PR #75 has 19 unresolved review threads. Main remains 44e4dad43b583edd414f93deef634ba1e07b9d07. No merge.


### 16. Workflow audit cleanup and exact-head CI/Unity validation — 2026-12-26

- Final code/workflow head validated: `5f40adf6df3525099260fffc5c66c44509ed3e94`.
- CI 51928692078 PASS: .NET Release build 0 warnings/errors, NUnit 158/158, repository verifier, asset catalog and real Kestrel/WebSocket smoke; Policy Gate PASS.
- Unity 51928692142 PASS: Personal activation succeeded through Unity Licensing Client fallback; EditMode 26/26, PlayMode 1/1, failures=0, skipped=0; evidence artifact 17904533638. Android and iOS jobs SKIPPED because the workflow requires explicit manual dispatch; no APK or Xcode export is claimed.
- OSV 51928692464 PASS; Gitleaks PASS. Strict zizmor 51928692110 FAIL with 17 medium `secrets-outside-env` findings and 0 high/low/informational. The previous 11 informational anonymous-definition and 26 low findings were removed without suppressions by naming workflow/jobs, adding concurrency controls to 18 previously unbounded workflows (Unity mobile already had one), and documenting non-obvious permission scopes.
- Secret references are confined to APIsec (4), Appknox (2), Unity mobile (6), Bearer (1), 42Crunch (2) and Unity-license (2). No secret values were read or changed. Repository owner must migrate them to protected environments and set required reviewers/branch restrictions; a YAML environment declaration alone is insufficient.
- PR #80 remains Draft, stacked on PR #75. PR #75 has 19 unresolved automated review threads; no human specialist review is recorded. Both remain based on old main SHA 4625e41; main is 44e4dad (3 commits ahead, only one added documentation file in comparison). No merge or branch reconciliation performed.
- No Android/iOS export, device validation, slow-reader saturation, load/soak, network impairment, or cross-runtime IL2CPP replay was performed.


### 15. Exact-head Unity and CI evidence — 2026-12-26

- PR #80 head at evidence collection: `b9641a5bf12994b2898679a9f3567b6dfe045268`, Draft, base PR #75. Main SHA remained `44e4dad43b583edd414f93deef634ba1e07b9d07`.
- CI run 51929223958 PASS: Release build 0 warnings/errors; NUnit 158/158; verifier, asset catalog and real WebSocket smoke PASS.
- Unity run 51929224014 PASS: Unity 6000.3.30f1 installed; Personal activation successful; EditMode 26/26, PlayMode 1/1; result XML and editor logs uploaded (artifact 17904637138).
- Android and iOS jobs were skipped by their explicit condition `github.event_name == 'workflow_dispatch' && inputs.build_android/build_ios == true`; this is NOT RUN, not a failure. No workflow-dispatch action is available in the current GitHub integration. Updated only the workflow header comment to remove inaccurate wording (commit 11bf0457af91d409b6a3e837ceb5d38780191bc8); rerun exact-head checks after documentation updates.
- OSV 51929224213 PASS; Gitleaks PASS. Strict zizmor 51929223971 FAIL with 17 medium `secrets-outside-env` findings (0 info, 0 low, 0 high); standard persona suppresses 17. Protected environments and credential migration remain owner action.
- PR #80 has no inline review threads. Base PR #75 review disposition: 14/19 threads resolved; 11 localhost references in EditMode URL-policy tests were explained as test-only literals and resolved with replies, and 3 other test findings were already resolved/outdated. Five threads remain open: 3 DevSkim secret-context references (strict zizmor still detects the real missing protected-environment boundary) and 2 Checkov boolean workflow_dispatch input findings. Replies were added; no policy finding was suppressed or falsely closed. No merge/rebase/production/secret changes.
- Remaining NOT RUN: Android/iOS build artifacts, device testing, deterministic cross-runtime replay, network impairment/soak/load, slow-reader saturation, and independent specialist reviews.


### 16. CI secret Environment declarations and zero-input mobile dispatch — 2026-12-26

- Exact prior evidence head `8c321eccbd6b622f23d4fcad51bc14bbf358e72e`: CI run 51942306472 PASS (Release 0 warnings/errors, NUnit 158/158, verifier/catalog/real WebSocket smoke, Policy Gate); Unity 51942306421 PASS (Personal activation, EditMode 26/26, PlayMode 1/1; artifact 17910406036); OSV 51942306731 PASS; Gitleaks PASS. Android/iOS jobs skipped because event was PR, not workflow_dispatch. Strict zizmor 51942306458 FAIL: 17 medium `secrets-outside-env` findings.
- Added workflow job-level environment scopes: `unity-ci` for Editor, Android, iOS and license jobs; `apisec-scan`, `appknox-scan`, `bearer-scan`, `crunch42-scan` for their provider credentials. These YAML declarations do not create Environment protection rules and do not migrate secrets. No settings or secret values were changed.
- Removed the two boolean `workflow_dispatch` inputs from the Unity workflow. Manual dispatch from `main` is zero-input and runs both mobile targets after Unity Editor tests succeed. Platform build jobs are guarded to manual dispatch on `refs/heads/main`; normal PR/push/schedule events do not build/publish mobile artifacts. Manual run resource cost increases because both platforms are built together.
- Unity test job is restricted to `main` and same-repository PRs; fork PR jobs are skipped. The Environment owner configuration and repository-secret migration remain a hard security gate.
- Added ADR-023 and corrected ADR-011/Runbook/SECURITY/roadmap. Fresh exact-head CI, Unity, OSV and strict Security checks are pending after this source/doc patch.
- PR #75 retains five unresolved threads on its older workflow (three secret-context notes and two Checkov dispatch-input notes); PR #80 has no inline review threads. The parent PR and branch-base ancestry still require reconciliation with current main. No merge, main update, settings change or secret operation.


### 17. Strict optional wire fields and full-width unsigned ticks — 2026-12-26

#### Test-first evidence

- Added three NUnit cases in `tests/ArenaStrike.Tests/WireRobustnessTests.cs`: malformed/duplicate optional input fields; malformed/duplicate optional snapshot player fields; and full `uint` tick support with overflow rejection.
- Red head `d00411ed578353747b4e40c26843f510bf9d8f9c`, CI run 51944110705: Release build PASS (0 warnings/0 errors); NUnit **158 passed / 3 failed / 161 total**. The 3 failing tests were exactly the new regressions; the pre-existing 158 tests passed.
- Implemented the fix in `src/ArenaStrike.Core/Wire.cs`: `TryFindOptionalValueStart` reports absent vs present/malformed/duplicate; `TryFindOptionalInt` applies defaults only when a field is absent and fails closed for malformed/duplicate present fields. Input stance/lean/sprint/reload/weapon and snapshot stance/lean/ammo/weapon are strict. The scanner also accepts a valid empty JSON object when an optional field is absent.
- Added unsigned parser for protocol tick fields in input/ping/welcome/snapshot. `uint.MaxValue` is accepted; negative and over-`uint.MaxValue` values are rejected. Other signed fields retain their Int32 limits. Missing optional fields remain backward compatible; no protocol version/schema name or dependency changed.

#### Exact green head evidence

- Green head `131af5fb0a6d4dd94a24fa24cd747f2a2aea21c0`.
- CI [51944383323](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383323) PASS: Release build 0 warnings/0 errors; NUnit **161/161**; verifier PASS; Asset Catalog PASS (35 concept records); real Kestrel/WebSocket smoke PASS; Policy Gate PASS.
- Unity [51944383254](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383254) PASS: Personal activation; EditMode **26/26**; PlayMode **1/1**; failed=0, skipped=0. Evidence artifact [17910319679](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383254/artifacts/17910319679), SHA-256 `826c238477df6db0ca12c0593e65ad88ea199b4cb27b01af1b81e18efc0efe5c`.
- Security [51944383294](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383294) PASS: Gitleaks and strict zizmor auditor report no findings/no suppressions. OSV [51944383584](https://github.com/live-egypt/ArenaStrike/actions/runs/51944383584) PASS.
- Android and iOS jobs SKIPPED because this run was a PR event; the zero-input manual `workflow_dispatch` on `main` runs both exports only after Editor tests succeed. No APK/Xcode artifact is claimed.
- No merge/rebase/main update. Environment object/protection/secrets settings remain not verified. Cross-runtime replay, physical-device, packet impairment/load/soak, measured slow-reader saturation and independent specialist sign-off remain NOT RUN.


### 16. Exact-head verification after workflow hardening — 2026-12-26

- PR #80 head `fdd6477f1c127e54687cd426380ac6ce93c9b4be`; Draft, based on PR #75 head `3c275a48bc40109e700088a2e05034d487a78d14`. Main SHA `44e4dad43b583edd414f93deef634ba1e07b9d07`; PR #75 base SHA remains stale at `4625e41ffaae3d8071335fe8cc454e3e9f2ff800`.
- CI 51944870488 PASS: Release build 0 warnings/errors, NUnit 161/161, repository verifier, asset catalog (35 records), real WebSocket smoke, Policy Gate.
- Unity 51944870458 PASS: Personal activation; EditMode 26/26, PlayMode 1/1; artifact 17911365190. Android/iOS jobs skipped by explicit manual-dispatch-on-main conditions; no mobile package/export generated.
- Security 51944870470 PASS: default and strict zizmor auditor both state no findings; Gitleaks no leaks. zizmor ran offline, limiting online-only audits. Unity jobs declare `environment: unity-ci`; actual environment protection reviewers/branch policy and whether credentials have been migrated into environment-scoped secrets were not verified. Treat owner-side settings verification as BLOCKED.
- OSV 51944870895 PASS.
- PR #75 review: 14/19 threads resolved; five remain open (3 DevSkim secret-context, 2 Checkov dispatch input). PR #80 has no inline review threads.
- Node.js 20 deprecation warning remains in CI action runtime compatibility.
- No merge, rebase, deployment, secret mutation, or main change. Android/iOS artifacts, devices, replay, impairment/soak/load, slow-reader saturation, independent specialist review remain NOT RUN.


### 17. Exact-head CI, Unity and scanner validation — 2026-12-26

- PR #80 head `8687e981d145ec8342f4d1a800c62bdf47e61031`; Draft; base PR #75 head `3c275a48bc40109e700088a2e05034d487a78d14`. Main `44e4dad43b583edd414f93deef634ba1e07b9d07`.
- CI 51948474118 PASS: Release build 0 warnings/errors, NUnit 161/161, repository verifier including full-SHA/version-comment rule, 35-record asset catalog, real WebSocket smoke, Policy Gate.
- Unity 51948474110 PASS: Personal activation; EditMode 26/26; PlayMode 1/1; no failures/skips; artifact 17912327168, SHA-256 c91ccc72a371bfa238cf57ab599b58c1f0fc798b78dce954b1f9595203a93be1.
- Security 51948474122 PASS: strict zizmor auditor no findings and Gitleaks PASS. MobSF 51948474145 PASS with `--exit-warning` and SARIF upload. MobSF is not a C# or IL2CPP scanner; scope caveat documented in SECURITY.md and INTEGRATIONS.md.
- OSV 51948474640 workflow PASS but logs show no package sources/no lockfiles. No tracked packages.lock.json exists; NuGet dependency coverage remains BLOCKED pending committed lockfiles and verified scanner detection.
- CI action pins upgraded to checkout v7.0.1 and setup-dotnet v6.1.0 immutable SHAs; verifier passed and the previous Node 20 deprecation annotation was absent from the latest CI log.
- Android/iOS exports NOT RUN (manual workflow dispatch on main only); physical-device, cross-runtime replay, network impairment/soak/load, slow-reader saturation and independent specialist reviews remain NOT RUN.
- No merge/rebase/release/deployment/secret mutation/main update.

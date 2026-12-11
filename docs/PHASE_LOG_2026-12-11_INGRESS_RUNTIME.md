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

> تنقيح: جلسة متوازية طوّرت السياسة لتكون fail-closed — وجود Origin بلا قائمة بيضاء مُهيّأة ⇒ **رفض** (لا تعطيل صامت لحماية CSWSH)، غياب Origin (عميل أصلي) ⇒ سماح، البدل `*` مرفوض دائماً (يجب تعداد الأصول بدقة).
```mermaid
flowchart TD
    A[طلب ترقية /ws] --> B{AllowedOrigins مُهيّأة؟}
    B -- لا --> C[سماح: السياسة opt-in<br/>العملاء الأصليون لا يرسلون Origin]
    B == "*" --> D[سماح للجميع]
    B -- نعم --> E{Origin موجود؟}
    E -- لا --> C
    E -- نعم --> F{تحليل Uri صالح<br/>http/ws أو https/wss فقط؟}
    F -- لا --> G[رفض 403]
    F -- نعم --> H{مطابقة فئة المخطط<br/>+ المضيف غير حساس لحالة الأحرف<br/>+ المنفذ الموحّد}
    H -- نعم --> I[سماح 101]
    H -- لا --> G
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

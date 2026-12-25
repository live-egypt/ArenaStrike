# ArenaStrike — خطة التنفيذ المرحلية وبوابات الاعتماد

**مرتبطة بتقرير:** `ARABIC-ENGINEERING-AUDIT-2026-12-09.md`
**مبدأ التنفيذ:** مراحل صغيرة، PR واحد لكل تغيير مستقل، اختبار قبل دمج، ولا دمج لتغيير لا يمكن التراجع عنه أو لا يملك معيار قبول.

## بوابة الصفر — تثبيت مصدر الحقيقة

### 0.1 أرشفة النسخة
- حفظ SHA-256 للأرشيف الأصلي وسجل التعديلات المحلية.
- استخراج نسخة نظيفة إلى مجلد جديد.
- منع خلط هذه النسخة مع `CostOfStaying` أو أي مشروع آخر.
- تسجيل commit base وUnity/.NET versions في التقرير.

### 0.2 تهيئة المستودع
- رفع ملفات المصدر الكاملة إلى `live-egypt/ArenaStrike` بعد مراجعة clean diff.
- عدم إضافة ملفات `Library/`, `Temp/`, `Build/`, `obj/`, `bin/`, secrets أو credentials.
- التحقق أن المستودع يحتوي source والـ workflows والوثائق، وليس README فقط.
- إعداد ruleset للفرع `main`: PR required، checks required، منع force push والحذف، وCODEOWNERS للمجلدات الحساسة.

**بوابة النجاح:** clean checkout يحتوي كل الملفات اللازمة ويعرض نفس hash/versions المسجلة. لا يمكن بدء CI فعلي قبل رفع المصدر؛ المستودع الحالي في GitHub لا يحتوي بعد إلا README وفق التحقق الذي أجري أثناء المراجعة.

## المرحلة 1 — إصلاح قابلية البناء والاختبارات (P0 للعملية)

### 1.1 .NET
- تشغيل `dotnet restore` ثم `dotnet build ArenaStrike.sln -c Release`.
- تشغيل `dotnet test ArenaStrike.sln -c Release`.
- الاحتفاظ TRX/log artifacts والـ test count.
- فشل build/warnings-as-errors يمنع المرور.

### 1.2 Unity
- فتح clean checkout بالإصدار `6000.3.30f1`.
- تثبيت Test Framework من Package Manager وتسجيل النسخة الدقيقة في `manifest.json` و`packages-lock.json`.
- إنشاء asmdef واضح لـ runtime وEditMode وPlayMode، وضبط references/optionalUnityReferences والـ platform constraints.
- إنشاء/حفظ ProjectSettings الأساسية وملفات `.meta`.
- تشغيل Unity Test Runner مع كل test suites.
- اختبار `MobileBuild.BuildAndroidApk` و`BuildIosProject`.

### 1.3 CI artifacts
- تحقق من Android APK file path `Build/Android/ArenaStrike.apk`.
- تحقق من iOS export directory `Build/iOS`.
- استخدم artifact name/hash في التقرير.
- تحقق من release workflow على tag تجريبي قبل إصدار version tag رسمي.

**بوابة النجاح:** نجاح build/test .NET وUnity من clean runner، artifact موجود وقابل للتنزيل، لا أخطاء import/compile أو missing reference.

## المرحلة 2 — حماية الشبكة والخادم (P0)

### 2.1 TLS/Proxy
- نشر reverse proxy واحد محدد (Nginx/Caddy/Cloudflare Tunnel/managed LB حسب الاستضافة الفعلية).
- إنهاء TLS عند الحافة وتحويل `wss://` إلى backend HTTP على شبكة خاصة.
- تعريف `KnownProxies` أو `KnownNetworks` بالمصدر الحقيقي للبروكسي فقط.
- منع الوصول العام المباشر إلى `:8080`.
- اختبار X-Forwarded-For/Proto spoofing والتأكد أن proxy فقط هو المقبول.

### 2.2 Socket protection
- تعريف سياسة Origin allowlist فقط للعملاء المتصفح؛ لا تعتمد عليها للمصادقة.
- تعريف handshake authentication قبل قبول الاتصال/أول payload موثق.
- حد connections per account/IP والحد العام عند proxy.
- server message size cap / timeout / ping-pong / idle cleanup.
- rate limiter للرسائل بعد upgrade، وليس HTTP فقط.
- اختبارات 64/65 اتصالًا، flood، invalid frames، unauthorized origin، expired token، replay.

### 2.3 Identity
- prototype لا يدعم account identity؛ لا تضف account database ارتجالًا.
- أعد ADR لمصدر identity provider، عمر token، refresh/revoke، bans/abuse reports، privacy and deletion.
- لا تطلق ranked mode دون identity and server-side persistence.

**بوابة النجاح:** threat model محدث، tests ضد المحاولات غير المصرح بها تنجح، TLS/proxy settings موثقة ومراجعة.

## المرحلة 3 — ثبات عميل Unity (P1)

### 3.1 Bounded transport queues
- تصميم `Incoming` على نوع الرسالة: control queue محمي + latest snapshot slot/coalescing.
- تحديد حد للـ control queue؛ عند امتلائه يُغلق الاتصال أو تنتقل state إلى failure، لا إسقاط welcome/error بصمت.
- دمج outgoing inputs: لا ترسل backlog قديم؛ احتفظ بأحدث input/sequence قابل للإرسال وفق البروتوكول.
- metrics: incoming/outgoing queue high-water mark, dropped snapshots, coalesced inputs.

### 3.2 Fragmented frame cap
- حساب `receivedBytes` لكل WebSocket message.
- عند `receivedBytes > MaxSnapshotMessageBytes`: close with `MessageTooBig` أو abort حسب state.
- رفض binary frame إذا كان protocol نصيًا.
- reset counter/StringBuilder بعد EndOfMessage.
- fuzz fragmented messages عند सीमा، فوقها، وUTF-8 multi-byte.

### 3.3 Reconnect/lifecycle
- state machine صريح + cancellation + exponential backoff and jitter.
- لا تكرر `hello` أو join عند reconnect دون session protocol واضح.
- عند عودة الاتصال: استقبل welcome/full snapshot ثم reconcile prediction.
- اختبر app pause/resume وWi-Fi ↔ cellular والشبكة الضعيفة.

**بوابة النجاح:** no unbounded queues، no stale-snapshot backlog، لا Unity API من worker thread، no unobserved task exceptions، اختبارات lifecycle على Android.

## المرحلة 4 — الرصد والأداء (P1/P2)

### 4.1 Metrics
- Exporter: OpenTelemetry .NET.
- التصدير عبر OTLP إلى collector أو Prometheus endpoint حسب بيئة النشر.
- Dashboard: tick p50/p95/p99/max، overrun count، active connections، message violations، queue drops، memory/CPU/restarts.
- Alert policy: tick p99 > budget مستمر، max connection threshold، abnormal disconnect/flood, OOM/restart.

### 4.2 Benchmark
- BenchmarkDotNet لـ Core/Wire/Prediction.
- Unity Profiler/Memory Profiler على Android منخفض ومتوسط وعالي.
- سجل baseline قبل تحسين allocations أو تبديل data structure.
- حدّد الميزانيات الفعلية بناءً على أجهزة مرجعية بعد أول قياس.

### 4.3 Load and soak
- simulated clients مع deterministic input traces.
- 16 player + bots، 64 connections + 65th rejection.
- 30–60 minute soak وnetwork impairment matrix.
- خزن snapshots/trace/seed عند فشل determinism.

**بوابة النجاح:** ثبات tick p99 والذاكرة والـ frame time أثناء الحمل، مع تقارير قابلة لإعادة الإنتاج.

## المرحلة 5 — جودة اللعبة والمظهر (P2)

1. تثبيت Art Direction: readability first، silhouette/contrast، colorblind palette، readable Arabic UI.
2. تطوير map kit modular بدل scene primitive sprawl؛ استخدم atlases/material sharing/pooling بعد القياس.
3. تحسين حركة اللاعب: acceleration/deceleration، aim response، hit feedback، recoil، hit pause، camera follow.
4. تحسين القتال: weapon classes بفرق gameplay واضح، projectile/trace model مضبوط، damage/TTK balance عبر data-driven tests.
5. Audio layers: UI/gameplay/ambience، mixing/ducking، accessibility controls.
6. إضافة map layout metrics: spawn fairness، line-of-sight، travel time، cover distribution، heatmaps من bot/human traces.
7. اختبار readability على شاشة صغيرة و60Hz/90Hz مع واجهة عربي/إنجليزي.

**لا تُضف حزمة assets لمجرد أنها مجانية؛** تحقق من الرخصة، مصدر الملف، platform constraints، import settings، الحجم، وحقوق إعادة التوزيع.

## المرحلة 6 — توسيع نطاق المنتج (قرار منفصل)

لا تبدأ هذه المرحلة إلا بعد ثبات beta:
- حسابات وحفظ progression.
- matchmaking/rooms/regions.
- reconnect/resume/match continuity.
- moderation/bans/reporting.
- multi-instance orchestration/autoscaling.
- analytics privacy-reviewed.
- store signing/AAB/iOS signing, crash reporting and release track.

قارن Nakama وPhoton Fusion/Unity Multiplayer فقط عند وصولنا لهذه المتطلبات. قارن تكلفة التشغيل، الاعتماد الخارجي، latency، المنطقة الجغرافية، ownership للسيرفر، lock-in، ومقدار إعادة كتابة الكود.

## تقسيم العمل إلى حزم صغيرة (PR units)

| ID | PR/الحزمة | حجم العمل | المخرج | شرط الدمج |
|---|---|---:|---|---|
| A0 | artifact path validation | صغير | workflow paths corrected | linux path tests |
| A1 | Unity test package & asmdefs | متوسط | manifest + lock + asmdefs | Unity clean test runner |
| A2 | Unity ProjectSettings/meta | متوسط | deterministic Unity import | two clean machines import same project |
| N1 | receive fragmentation cap | صغير | guarded receiver | boundary/fuzz tests |
| N2 | bounded queues & coalescing | متوسط | transport backpressure | load/soak + control delivery tests |
| N3 | reconnect state machine | متوسط | robust mobile lifecycle | mobile network-switch tests |
| S1 | trusted proxy config | صغير/متوسط | config & deployment docs | spoofing integration tests |
| S2 | token handshake | كبير | identity interface and validation | auth threat tests + ADR |
| S3 | edge/global rate limits | متوسط | reverse proxy / provider config | flood tests from multiple clients |
| O1 | OpenTelemetry export | متوسط | metrics pipeline | dashboard + alert test |
| O2 | simulation benchmarks | متوسط | baseline reports | repeatable CI artifact |
| T1 | fuzz/property test suite | متوسط | seeds/corpus/regressions | no crash/hang/OOM in defined corpus |
| T2 | network impairment harness | كبير | scripted network scenarios | published result matrix |
| R1 | image SBOM/attestation/signing | متوسط | signed immutable image | verify signature and digest |
| G1 | GitHub rulesets/CodeQL/secret protection | صغير/متوسط | repository governance | settings evidence + required checks |

## أدوار المراجعة البشرية المطلوبة

هذه ليست استشارات تم تنفيذها؛ إنها نقاط توقيع يجب طلبها من أصحاب الاختصاص قبل إغلاق المرحلة:

- **Game networking engineer:** tick rate، prediction/reconciliation، TCP-vs-UDP decision، network impairment results.
- **Application security engineer:** WebSocket threat model، token lifecycle، proxy trust، DoS budget، penetration test.
- **Unity mobile engineer:** package manifest/asmdef/import settings، Android IL2CPP/AAB، iOS signing، profiler results.
- **Gameplay/level designer:** map fairness، TTK، spawn protection، weapon balance، player readability.
- **SRE/DevOps engineer:** proxy/WAF، deployment digest، observability, alerting, rollback, secrets.
- **QA engineer:** device matrix، release regression، long-run tests، acceptance checklist.

أي قرار مختلف عن هذه الخطة يُسجل في `docs/DECISIONS.md` كـ ADR: المشكلة، الخيارات، القياسات، القرار، الآثار، والتراجع.

## سياسة الإغلاق والعزل

| الحالة | معناها | السماح بالدمج/النشر |
|---|---|---|
| `DONE` | الاختبار/الأثر مثبت برابط artifact أو سجل CI | نعم حسب قواعد الفرع |
| `IN_REVIEW` | الكود جاهز لكن مراجعة specialist أو اختبار مستقل ينتظر | لا merge إلى release branch |
| `BLOCKED` | نقص أداة/سر/بيئة/متطلب خارجي | لا |
| `FAILED` | فشل اختبار أو حد أداء/أمان | لا، يعاد فتح العمل |
| `DEFERRED` | قرار مقصود مؤجل مع سبب وشرط إعادة التقييم | خارج release scope |

لا يتم تجاوز `BLOCKED` يدويًا بمجرد أن build المحلي يبدو ناجحًا. كل تغيير في auth/crypto/network protocol/physics authority يحتاج reviewer مستقل واختبارات regression.

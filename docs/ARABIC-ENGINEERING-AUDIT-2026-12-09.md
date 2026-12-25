# ArenaStrike — تقرير المراجعة الهندسية الشاملة

**تاريخ المراجعة:** 9 ديسمبر 2026
**المصدر:** `ArenaStrike-Production-Final.zip`
**SHA-256 للأرشيف الأصلي:** `09dad3647b586f246df317729e989daca759d21e99c55f762833f3555d6e39d8`
**الحجم المفكوك:** 349,238 بايت تقريبًا، 99 ملفًا قبل إزالة ملفات Python bytecode المولّدة.
**الحالة:** نموذج أولي متقدم / ما قبل الإنتاج. لا توجد أدلة كافية لإعلانه جاهزًا للنشر العام أو اللعب التنافسي.

## 1. الملخص التنفيذي

المشروع يملك أساسًا معماريًا مناسبًا للعبة تصويب علوية صغيرة: محاكاة مشتركة مستقلة عن Unity، خادم authoritative، خطوة لعب ثابتة 30Hz، حسابات صحيحة integer-only في النواة، ورسائل WebSocket ذات حدود على الخادم. كما يحاول إبقاء الاعتماديات منخفضة: لا حزم NuGet تشغيلية إضافية للخادم أو النواة، ولا إطار شبكات ثانٍ يكرر سلطة المحاكاة.

لكن توجد فجوات تمنع وصف الحزمة بأنها إنتاجية:

1. **عيب مؤكد في مسار artifacts على Linux:** `MobileBuild.cs` ينتج `Build/Android` و`Build/iOS`، بينما Workflow كان يرفع `build/Android` و`build/iOS`. تم تصحيح المسارات وإضافة فحوص وجود الناتج في هذه النسخة المراجعة.
2. **عميل WebSocket لا يفرض حدودًا على طابوري الاستقبال والإرسال.** تراكم الرسائل إذا تباطأ Unity أو الاتصال قد يزيد الذاكرة ويزيد زمن عرض snapshots القديمة.
3. **تجميع الرسالة المجزأة في العميل لا يوقف التراكم عند تجاوز حد الرسالة إلا بعد اكتمال الرسالة.** يجب احتساب البايتات عبر كل fragment وإغلاق الاتصال عند تجاوز السقف.
4. **حزمة Unity غير قابلة لإعادة الإنتاج بدرجة كافية:** `manifest.json` فارغ، لا توجد `*.asmdef`، ولا ملفات `*.meta`، و`ProjectSettings` يحوي `ProjectVersion.txt` فقط. يلزم تحقق Unity فعلي وإكمال ملفات الإعدادات/الاختبارات.
5. **الأمان التشغيلي غير مكتمل:** لا توجد هوية أو مصادقة، ولا تحديد معدل عالمي أو عند الحافة، ولا allowlist لأصول المتصفح، وTLS معتمد على reverse proxy خارجي.
6. **المراقبة غير مكتملة:** يوجد Histogram داخلي لزمن tick لكنه لا يُصدّر إلى backend؛ لا توجد لوحة metrics أو إنذارات أو اختبارات تحميل WebSocket واقعية.
7. **لا يوجد reconnect/backoff أو استعادة جلسة للعميل.** هذا مهم خصوصًا مع انتقال تطبيق الهاتف إلى الخلفية وتغير الشبكة.
8. **المظهر الفني ما زال blockout مولّدًا برمجيًا.** وجود مؤثرات وواجهة وخريطة مصغّرة لا يساوي جودة رسومية نهائية أو قياس أداء على أجهزة حقيقية.

**الإجراء:** تصحيح آمن محدود في workflow و`.gitignore`، ثم فصل العيوب التي تحتاج بناء واختبارات تشغيلية إلى مراحل مغلقة حتى توفر Unity/.NET runtime/بيئة staging. لا يتم إدخال مكتبة شبكات أو نظام حسابات أو قاعدة بيانات قبل ظهور حاجة مقاسة وقرار معماري موثق.

## 2. جرد تقني مثبت من الحزمة

| المجال | الوضع الحالي | الأثر |
|---|---|---|
| المحاكاة | `ArenaStrike.Core`، `netstandard2.0`، C# 9، integer-only | مناسب للمشاركة بين Unity والخادم وتقليل اختلافات floating point |
| الخادم | ASP.NET Core / .NET 10، WebSocket، حلقة authoritative واحدة | واضح وبسيط لمباراة/ساحة واحدة |
| الزمن | 30 tick/ثانية، 33.33ms لكل tick | يجب قياس p95/p99 وليس المتوسط فقط |
| السعة | 16 لاعبًا في المحاكاة، 64 اتصالًا متزامنًا في عملية الخادم | السعة المعلنة ليست نتيجة load test |
| المقذوفات | 64 حدًا أعلى | جيد كنموذج صغير؛ يلزم stress profile مع كل المؤثرات |
| الرسائل | hello/input حتى 256 بايت؛ snapshot حتى 65,536 بايت على الخادم | الحد موجود؛ يلزم تطبيق متكافئ على العميل خلال التجميع المجزأ |
| مدخلات اللاعب | 60 input/ثانية لكل اتصال | حماية محلية بالاتصال؛ ليست سياسة edge/global |
| ضغط الإرسال | قناة outgoing لكل اتصال سعتها 4 مع `DropOldest` | قرار منطقي للـ snapshots لأن أحدث حالة أهم من الأقدم |
| التخزين | الذاكرة فقط | إعادة تشغيل الخادم تمسح حالة المباراة |
| الهوية | اسم عرض فقط | غير مناسب للتصنيف التنافسي/الشراء/التقدم الدائم |
| العميل | Unity 6.3.30f1، `ClientWebSocket`، prediction للمحلي وinterpolation للآخرين | لا يحتاج إطار شبكات إضافيًا في حجم اللعبة الحالي |
| Android | IL2CPP، ARM64، حد أدنى API 31، APK | APK مناسب للاختبار؛ لا يساوي إعداد نشر متجر مُوقّع/AAB |
| iOS | IL2CPP، iOS 15.0، Xcode export | يجب بناء/توقيع/اختبار فعلي على macOS وأجهزة iOS |

## 3. نتائج المراجعة مرتبة حسب الشدة

### P0 — بوابات إطلاق تمنع النشر العام

**P0-1 — نقل الاتصال إلى WSS وضبط reverse proxy**
التطبيق يستمع على HTTP داخليًا `:8080` ويعتمد على إنهاء TLS خارج العملية. لا تُفتح هذه الخدمة مباشرة للإنترنت. يجب أن يكون المسار الخارجي `wss://` فقط، مع proxy موثوق معلوم العنوان، وحصر منفذ backend على شبكة خاصة/localhost. إعداد `ForwardedHeaders` الحالي لا يحدد `KnownProxies` أو `KnownNetworks` صراحة؛ الإعداد الافتراضي يقبل loopback كموثوق، لذا يجب إدخال عنوان/شبكة البروكسي الفعلية في إعداد deployment دون تعطيل التحقق وقبول جميع الوكلاء.

**P0-2 — قرار هوية ومصادقة قبل المنافسة العامة**
رسالة `hello` تحمل اسمًا فقط. هذه مقبولة للـ prototype/جلسة تجريبية مغلقة؛ لا توفر ملكية حساب أو حظرًا أو حماية تقدم/ترتيب. قبل public competitive: إصدار access token قصير العمر، تحقق قبل قبول WebSocket أو أول رسالة موثقة عبر WSS، session expiry/revocation، والتحقق من صلاحيات كل رسالة/أمر. لا تضع token في URL ولا تسجل محتوى الرسائل السرية.

**P0-3 — أمن WebSocket عند الحافة**
الحد الحالي 64 اتصالًا هو حد لكل عملية، و60 input/sec لكل اتصال، وليس حدًا عالميًا أو لكل IP عند proxy. HTTP rate limiter لا يضبط تلقائيًا رسائل اتصال WebSocket بعد upgrade. قبل فتح الإنترنت: حد اتصالات لكل IP/مستخدم في proxy/WAF، rate limit على الرسائل، idle timeout وheartbeat، حظر/إبطاء السلوك العدائي، سياسات origin allowlist عند إضافة browser client، وفصل metric/log عن payloads. لا تستخدم Origin بوصفه بديلًا عن authentication.

### P1 — ثبات وتشغيل قبل beta

**P1-1 — طوابير العميل غير محدودة**
`UnityWebSocketClient` يستخدم `ConcurrentQueue<string>` غير محدودة لكل من `_incoming` و`_outgoing`. يجب استبدالها بسياسة backpressure محددة: snapshots من نوع state قابلة للدمج إلى أحدث snapshot، مع طابور صغير محجوز لرسائل welcome/error/control لا تُسقط بصمت، وحد أقصى لرسائل input مع دمج آخر input لنفس اللاعب/الـ tick حسب بروتوكول موثق. يجب عدّ كل إسقاط وقياس queue depth.

**P1-2 — حد الرسائل المجزأة في العميل**
العميل يضيف fragment إلى `StringBuilder` ويختبر الحجم فقط عند `EndOfMessage`. يجب جمع عدد البايتات المستلمة لكل رسالة، وإيقاف الاستقبال/إغلاق socket فور تجاوز `GameConfig.MaxSnapshotMessageBytes`، مع رفض binary frames غير المتوقعة وسياسة close code واضحة. أضف اختبار fragmentation بأطوال 64KB و64KB+1 وfragmented oversize.

**P1-3 — Unity test project غير مثبت التبعيات والتقسيم**
`UnityClient/Packages/manifest.json` لا يصرح بأي dependency، رغم وجود NUnit وUnity PlayMode test files. لا توجد `*.asmdef` في الشجرة ولا `*.meta`. لا يمكن استنتاج أن Unity Test Runner سيكتشف/يبني كل الاختبارات من ملفات المصدر وحدها. أضف `com.unity.test-framework` بنسخة متوافقة مع Unity 6000.3، وasmdef منفصل للاختبارات مع Test Assemblies والاعتمادات الصحيحة، ثم افتح المشروع في Unity 6.3 وشغّل EditMode وPlayMode. لا تخترع رقم حزمة دون التحقق عبر Package Manager/وثائق النسخة المثبتة.

**P1-4 — ملفات Unity غير مكتملة لإعادة البناء**
`ProjectSettings` يحتوي حاليًا `ProjectVersion.txt` فقط. Unity قد ينشئ إعدادات افتراضية عند فتح المشروع، لكن بناء نظيف على runner لا ينبغي أن يعتمد على حالة محلية خفية. احفظ ملفات الإعدادات ذات الصلة (PlayerSettings/Graphics/Quality/Input/EditorBuildSettings) وملفات `.meta` لكل مجلد/ملف Unity مناسب. لا تقم بتوليد إعدادات عشوائية؛ أنشئها من Editor موثوق ثم commit مع اختبار clean checkout.

**P1-5 — لا توجد إعادة اتصال أو سياسة foreground/background**
أضف state machine: Connecting → Connected → Degraded → Reconnecting → Offline/Failed، مع exponential backoff + jitter، حد محاولات/نافذة، cancellation، عدم تكرار Join، مزامنة snapshot كامل عند العودة، وتجميد/إيقاف input عند فقد الاتصال. اختبر تبديل Wi-Fi/بيانات الهاتف وتعليق التطبيق واستئنافه.

**P1-6 — proxy وhost limits**
أضف `MaxConcurrentUpgradedConnections` في Kestrel بما يتسق مع سقف 64، وحدود header/timeouts المناسبة على الطرفين، مع قياس اتصال/مستخدم عند الحافة. لا تعتمد على `MaxRequestBodySize` لضبط WebSocket messages؛ حددها داخل بروتوكول الرسائل.

### P2 — جودة هندسية، كفاءة، وقدرة صيانة

**P2-1 — لا يوجد exporter للمقاييس**
`GameHost` ينشئ `Meter` و`TickDurationMs` ويسجل الزمن، لكنه غير مربوط بExporter ظاهر في المستودع. أضف OpenTelemetry .NET metrics exporter/collector عند اختيار بيئة التشغيل، وعرّض على الأقل: tick duration histogram، tick overrun/lag، tick rate، active connections، humans/bots، rejected joins، input rate-limit hits، invalid/oversize messages، dropped snapshots/inputs، queue depth، reconnects. لا تستخدم player ID/IP كـ metric label حتى لا تنفجر cardinality. ابدأ بلوحة Grafana/Prometheus أو OpenTelemetry Collector مُدار، ولا تضف stack كاملًا للتطوير المحلي إن لم يوجد deploy مستقر.

**P2-2 — profiling قبل micro-optimizations**
`ClientBootstrap` ينسخ قوائم prediction إلى arrays عبر `ToArray()`، و`PredictionBuffer.Replay` ينشئ arrays صغيرة داخل مسار التحديث. سجّل Unity Profiler على Android متوسط ومنخفض المواصفات، وMemory Profiler/GC allocations أولًا. ثم أعد استخدام arrays/ring buffer إذا ثبت تخصيص متكرر أو GC spike. لا تستخدم DOTS/ECS أو Burst لإعادة كتابة 16 لاعبًا قبل دليل أن GameObject path عنق زجاجة.

**P2-3 — benchmark للمحاكاة والرسائل**
أضف BenchmarkDotNet لمجموعة السيناريوهات: 1/4/8/16 لاعبًا، 0/16/64 مقذوفًا، snapshots، `Simulation.Step`, `Wire.EncodeSnapshot`/decode، prediction replay. قِس allocations، throughput، p50/p95/p99، وحدد baseline/version. BenchmarkDotNet للـ benchmark وليس بديلًا عن load test للخادم أو Unity Profiler.

**P2-4 — اختبارات احتمالات وعشوائية/شبكات**
اختبارات NUnit الحالية مهمة، لكنها لا تثبت behavior تحت latency/loss/reorder أو pressure على WebSocket. أضف property-based/fuzz tests لبروتوكول Wire وValidation مع حفظ كل seed فاشل؛ اختبارات property للدقة الرياضية/الحدود/tick wrap؛ network impairment profiles: 0/50/100/200ms latency، jitter، 0.1/1/3% loss، reconnect storm، malformed/fragmented frames، 1/16/32/64/65 اتصالات، slow consumers، process restart.

**P2-5 — deployment image supply chain**
Dockerfile يستخدم tags لـ .NET SDK/runtime؛ الوثيقة تذكر تثبيت digests لكن Dockerfile لا يثبتها. GHCR workflow يدفع `latest` وSHA tag لكنه لا يسجل digest output أو SBOM/attestation/signature. في release pipeline: resolve and pin base image digest، نشر immutable tag، حفظ digest، generate SBOM (SPDX/CycloneDX)، provenance/attestation، image signing via OIDC/keyless، وفحص image/OS packages. لا تنشر اعتمادًا على `latest` في الإنتاج؛ انشر بالـ digest.

**P2-6 — أدوات GitHub**
الموجود بالفعل: Actions CI، Security scan، Dependabot، GHCR publish، Mobile build، issue/PR templates، CODEOWNERS. المطلوب تفعيل إعدادات المستودع يدويًا/عبر admin: branch protection/ruleset على `main`، required CI + security checks، منع force push/delete، Require pull request، secret scanning + push protection، Dependabot alerts/security updates، CodeQL أو equivalent SAST، dependency review على PR، وقياس OSSF Scorecard للمستودع المفتوح. لا تثبت تطبيق GitHub خارجيًا لمجرد وجوده؛ ابدأ بخدمات GitHub المدمجة ثم أضف أداة عند حاجة مثبتة.

## 4. قرار المحرك والشبكات والمكتبات

### القرار الحالي: الاحتفاظ بالنواة والخادم كما هما

لمستوى v1 الموثق (ساحة واحدة، حتى 16 لاعبًا في المحاكاة، قواعد بسيطة، 30Hz)، التصميم المخصص الحالي هو الخيار الأقل وزنًا والأقل ازدواجية. احتفظ بـ:

- `ArenaStrike.Core` بوصفها source of truth لقواعد اللعب.
- الخادم authoritative وGameState بمالك واحد/حلقة واحدة.
- prediction محلي للحركة فقط، وhealth/combat authority على الخادم.
- snapshots مع interpolation للخصوم، مع backpressure وإسقاط snapshots الأقدم.
- بروتوكول واحد وserializer واحد حتى تتضح الحاجة لتغييرهما.

لا تضف Mirror/FishNet/NGO/Photon فوق transport الحالي كحزمة إضافية. هذه أطر تغيّر نظام النقل والتزامن والـ replication وطرق prediction، وقد تنشئ authoritative tick/serializer ثانيًا وتضاعف سطح الاختبار. الانتقال إليها يكون **استبدالًا معماريًا** بقرار ADR وتجربة مقارنة، لا دمجًا فوق الموجود.

### مقارنة بمشاريع مفتوحة ومناقشات متخصصة

هذه المشاريع مراجع لفهم أنماط التصميم، وليست اعتمادًا تلقائيًا لكودها أو حكمًا بأنها آمنة/جاهزة للإنتاج:

- **Aptyll/Multiplayer — Multiplayer Arena:** مثال قريب جدًا من نوع اللعبة؛ WebSocket خام مع authoritative server وclient prediction وreconciliation وentity interpolation. المفيد هو دراسة فصل المحاكاة عن العرض وتسلسل reconciliation، ثم مقارنة ذلك بتطبيقنا. لا تنسخ JavaScript/renderer إلى C# Unity.
  https://github.com/Aptyll/Multiplayer
- **Mahdi-mortazavi/overrun — OVERRUN:** top-down arena shooter يشارك simulation واحدة بين offline وserver authority، ويستخدم Durable Object لكل مباراة ويولد الأصول برمجيًا. مفيد لدراسة الفصل بين simulation والـ host، وAI flow fields، وprocedural content. اختلاف Cloudflare Workers/JavaScript عن ASP.NET Core يعني أن النقل ليس مباشرًا.
  https://github.com/Mahdi-mortazavi/overrun
- **Ashlay83/NetArena-Netcode:** مشروع test-bench معلن لتجربة lag compensation وdelta-compressed snapshots وmatchmaking وreplays وmetrics/load testing. قيمته كقائمة أنظمة يمكن قياسها، وليس كمكتبة جاهزة تستورد مباشرة. افحص تاريخ commits والترخيص والـ test evidence قبل أي اقتباس.
  https://github.com/Ashlay83/NetArena-Netcode
- **lucasgaspar/ninja-battle-nakama:** عينة Unity/Nakama deterministic multiplayer/rollback صغيرة. تُستخدم لفهم دمج deterministic simulation مع backend authoritative، خصوصًا عندما نصل لاحتياج account/match orchestration؛ ليست سببًا لإضافة Nakama إلى v1.
  https://github.com/lucasgaspar/ninja-battle-nakama
- **Photon Fusion Simple FPS / Topologies:** مرجع عملي للـ prediction وlag compensation وdedicated-server mode. استخدمه كخط مقارنة UX/networking عند التفكير في استبدال transport، مع إدخال التكلفة والاعتماد على المنصة في القرار.
  https://doc.photonengine.com/fusion/v2/game-samples/simple-fps/overview
  https://doc.photonengine.com/fusion/v2/manual/network-topologies

مناقشات المجتمع مفيدة لفهم المشكلات الشائعة لكنها **ليست معيارًا رسميًا**:

- نقاش Unity Discussions حول test assemblies يوضح أن test assembly ينبغي أن تشير إلى assembly اللعبة، وأن وضع الاختبارات في التجميعة الافتراضية قد يسبب إدخال الاختبارات ضمن player build أو صعوبة اكتشافها. يجب تثبيت النمط الصحيح من وثائق Unity وإثباته على الإصدار 6000.3 قبل التعديل.
  https://discussions.unity.com/t/unity-testing-framework-documentation/750751
  https://discussions.unity.com/t/unity-testing-framework-project-references-to-main-project/933905
- نقاش r/gamedev حول TCP/WebSocket مقابل UDP يوضح أن الحكم متعلق بنمط اللعب والمنصة ومعدل الرسائل والـ backpressure والفقد؛ لا توجد إجابة عامة أن UDP دائمًا أسرع/أفضل أو أن WebSocket كافٍ لكل shooter. لذلك القرار هنا هو network impairment benchmark على الموبايل قبل الاستبدال.
  https://www.reddit.com/r/gamedev/comments/ltvmh9
  https://www.reddit.com/r/gamedev/comments/10rnt8j

### متى ندرس بدائل؟

| التقنية | أين تفيد | قرار ArenaStrike |
|---|---|---|
| Unity Netcode for GameObjects | لعبة GameObject-centric وتكامل Unity أسرع | خيار migration إذا أردنا جعل Unity network stack هو الأساس؛ ليس إضافة بسيطة إلى WebSocket الحالي |
| Netcode for Entities / DOTS | عدد كيانات أعلى بكثير، prediction/re-simulation وECS | مؤجل؛ لا توجد قياسات تثبت أن 16 لاعبًا تستدعي هذا التعقيد |
| Unity Transport | UDP/transport منخفض المستوى وتكامل Unity Multiplayer | تجربة مستقبلية إذا أثبت اختبار loss/latency أن WebSocket/TCP يضر زمن الاستجابة |
| Nakama authoritative | accounts/presence/matchmaking/rooms/server match loop | دراسة عند بدء الحسابات والمطابقة والتوسع؛ هو backend وليس drop-in للشبكة الحالية |
| Photon Fusion 2 | dedicated server أو shared/host topologies وأدوات prediction جاهزة | بديل تجاري محتمل، يتطلب تقييم تكلفة/اعتماد/ترحيل وتوافق الخادم والعميل |
| OpenTelemetry | metrics/traces/log correlation | إضافة صغيرة ومجدية للخادم بعد تحديد collector/hosting |
| BenchmarkDotNet | أداء .NET allocations/throughput | إضافة dev/test فقط، لا runtime server dependency |

### قواعد قبول أي مكتبة/إضافة

1. لا تضف مكتبة قبل توثيق المشكلة والهدف القابل للقياس.
2. تحقق من release cadence، دعم Unity 6000.3/.NET 10، advisories، التراخيص، SBOM، والناشر.
3. اختبرها في branch منفصل مع baseline وrollback path.
4. افحص حجم build، cold start، memory/GC، tick p95، mobile CPU/GPU/battery، والتوافق IL2CPP/ARM64.
5. ارفض أي إضافة تُدخل serializer أو authority ثانية بلا ضرورة صريحة.
6. لا تنسخ كودًا/Assets من منتديات دون رخصة صريحة، provenance، attribution، وفحص ملفات المشروع.

## 5. تصميم الاختبارات ومحرك التحليل/المحاكاة

### مستويات الاختبار

| المستوى | الأداة/البيئة | معيار النجاح المطلوب |
|---|---|---|
| Static | verify-repo، format/analyzers، zizmor، gitleaks | لا مخالفة معروفة، وتقرير واضح للـ suppressions |
| Unit | NUnit/.NET 10 | كل قواعد Simulation/Validation/Wire مغطاة بحدود وnegative tests |
| Determinism | تشغيل input replay نفسه في .NET وUnity/IL2CPP | hash نهائي متطابق لكل seed/sequence |
| Fuzz | fuzz harness لـ Wire/Validation | لا crash/hang/OOM؛ كل مدخل فاشل seed محفوظ كاختبار regression |
| Integration | smoke-test مع خادم حقيقي وWebSocket client | join/input/snapshot/leave، timeout/oversize/reconnect سليم |
| Concurrency | 1، 16، 32، 64، 65 sockets + churn | لا orphan players أو deadlocks أو unbounded memory؛ الـ 65 مرفوض بطريقة سليمة |
| Network simulation | latency/jitter/loss/reorder/blackhole | reconnect مضبوط، لا stale state طويل، لا فساد simulation |
| Load/Soak | 30–60 دقيقة ب16 لاعبًا اصطناعيًا | لا memory growth، لا queue growth، tick p99 ضمن budget متفق عليه |
| Unity Editor | EditMode + PlayMode على clean checkout | كل الاختبارات تُكتشف وتنجح، scene تُنشأ، لا console errors |
| Device | Android ARM64 low/mid/high؛ iOS لاحقًا | frame time p95، GC spikes، thermal/battery، memory ضمن ميزانيات موثقة |
| Security | OWASP ZAP/WebSocket scripts + manual abuse | origin/auth/oversize/rate-limit/flood/slow-client/replay tests |
| Release | signed store artifact + SBOM + provenance | hashes/signature/metadata/release notes + rollback artifact |

### قواعد نجاح زمن اللعبة

- ميزانية tick الاسمية: 33.33ms عند 30Hz. الهدف التشغيلي المقترح: `p99 < 16.7ms` في حمولة 16 لاعبًا على المرجع المستهدف، و`p99 < 25ms` خلال soak؛ أي تجاوز متكرر لميزانية tick يجب أن يوقف إطلاق build. هذه **أهداف قبول مقترحة وليست نتائج قياس**.
- يجب تسجيل missed/late ticks لا histogram مدة الجسم فقط؛ مدة قصيرة لا تكفي إذا كان الجدول نفسه يتأخر.
- حد الذاكرة: حدد baseline لكل عملية server ولكل عميل Android بعد قياس أول نسخة؛ امنع نمو steady-state بعد warm-up خلال soak.
- قياس Unity: frame time p95/p99، GC.Alloc/frame، batches/draw calls، overdraw، texture memory، native memory، حرارة الجهاز والبطارية.
- لا تختَر UDP لمجرد أن اللعبة تصويب؛ اختبر packet loss وhead-of-line blocking عبر شبكات هاتف حقيقية أولًا.

## 6. سياسات التشغيل والصيانة

- **Deploy:** لا تنشر الخادم إلا خلف WSS proxy موثوق؛ backend port خاص؛ health/readiness؛ حد الموارد؛ restart policy؛ immutable image digest.
- **Observability:** alerts على tick p99/overruns، connection saturation، rejected/invalid message spike، process memory، restart loops، disconnect storm. لا تسجل tokens أو payloads كاملة.
- **Incident:** rollback إلى آخر image digest معروف، إيقاف فتح sessions الجديدة عند تدهور الخادم، حفظ crash dump/log metadata، وإغلاق الثغرة ثم regression test.
- **Security:** weekly dependency/advisory scan، monthly image base update، secret rotation، مراجعة access، وtest release من clean commit.
- **Maintenance:** لا تحديث تلقائي لحزم Unity/.NET على main مباشرة؛ Dependabot PRs مع test gates؛ تحديث محرك Unity فقط عبر branch مخصص وbuild كامل.
- **Data:** لا توجد بيانات مستديمة الآن؛ عند إضافة accounts/progression يلزم privacy retention/deletion/backup/restore/consistency plan قبل اعتماد قاعدة البيانات.
- **Quarantine:** أي test فاشل، vulnerability غير محلولة، build غير reproducible، أو قياس أداء يتجاوز budget يوسم BLOCKED ولا يمر إلى إصدار عام.

## 7. ملاحظات مراجعة إضافية

- Core uses `int` coordinates in centimeters and deterministic integer arithmetic; هذه ميزة معمارية يجب عدم إضعافها بإدخال Unity types/float داخل Core.
- 30Hz يعني snapshots دورية؛ جودة التحكم تتوقف على prediction/interpolation/latency budget، وليس على tick rate وحده.
- `Connection` يملك قناة outbound محدودة بسعة 4 و`DropOldest`: قرار جيد لحالة العالم. يجب الحفاظ على فصل welcome/control عن snapshots عند تحسين العميل.
- `GameHost` يستخدم channel inputs بسعة 1024 و`DropOldest`، لكن لا يظهر في هذه الطبقة عدّاد صريح للمدخلات المسقطة. أضف counters/diagnostics أو سياسة latest input لكل لاعب مع sequence validation.
- `BotCount` يقرأ قائمة bots التي يعدلها tick thread؛ حافظ على single-thread ownership ولا تعرض القائمة مباشرة لخيوط أخرى.
- protocol `Wire` hand-written JSON يقلل الاعتماديات لكنه يتطلب fuzzing دقيقًا؛ لا تحوّل إلى serializer آخر دون benchmark وسبب موثق.
- Client prediction arrays/list copying نقطة profiling، وليست optimization blocker قبل القياس.
- جودة العرض الحالية أقرب إلى greybox/procedural prototype. يلزم art direction منفصل: palette/lighting/camera readability, sprite/mesh style, hit feedback, impact/audio readability, accessibility/Arabic layout, animation polish. أي asset خارجي يحتاج license/provenance.

## 8. الأعمال التي نُفذت في هذه المراجعة

1. تعيين `buildsPath: Build` صراحة في GameCI Android/iOS jobs؛ وتوحيد artifact paths إلى `Build/Android` و`Build/iOS` المتوافقة مع custom build method.
2. إضافة خطوة تحقق `test -s Build/Android/ArenaStrike.apk` قبل رفع APK.
3. إضافة تحقق من وجود ملفات iOS export قبل رفعه.
4. إضافة `.gitignore` لـ `__pycache__/` و`*.py[cod]` وإزالة ملفات bytecode المولدة من الحزمة.
5. إنشاء هذا التقرير وخطة التنفيذ التالية.
6. فتح GitHub Issue #1 لتوثيق أن رفع المصدر الكامل ما زال غير مكتمل، وربط بوابات الإطلاق بالعمل المتبقي: https://github.com/live-egypt/ArenaStrike/issues/1

**لم تُنفذ** تغييرات على بروتوكول الشبكة، مصادقة، telemetry exporter أو Unity project settings؛ لأنها تحتاج تشغيل/build/اختبارات حقيقية غير متاحة في بيئة التدقيق الحالية.

## 9. ما لم يمكن إثباته

في بيئة التدقيق لم تكن أوامر `dotnet` و`docker` وUnity Editor متاحة. لذلك لم يُنفذ:

- `dotnet build` / `dotnet test` على .NET 10.
- تشغيل smoke test على خادم حقيقي.
- Docker build أو تشغيل image.
- Unity import / EditMode / PlayMode / Android build / iOS export.
- قياس FPS/GC/GPU أو network impairment/load.
- اختبار أمني ديناميكي أو penetration test.

نجاح `tools/verify-repo.sh` هو نجاح فحص invariants ساكنة داخل الحزمة فقط، ولا يعوض الاختبارات أعلاه.

## 10. حالة مستودع GitHub

تم التحقق عبر GitHub API من المستودع `live-egypt/ArenaStrike`: المستودع عام والفرع `main` موجود، لكن حجم المستودع المبلغ عنه صفر، ومحتواه المتحقق منه هو `README.md` فقط، كما أن قائمة GitHub Actions runs فارغة. لذلك **الأرشيف المحلي لم يُرفع إلى المستودع**. فُتح Issue #1 لتتبّع استيراد المصدر وإغلاق بوابات الإطلاق: https://github.com/live-egypt/ArenaStrike/issues/1

## 11. مصادر التحقق الخارجي

تم الرجوع إلى وثائق هذه الجهات في 9 ديسمبر 2026؛ قد تتغير تفاصيل الإصدارات والواجهات لاحقًا، لذلك تثبت النسخة المناسبة عند التنفيذ:

- OWASP WebSocket Security Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html
- Microsoft Kestrel security / WebSocket: https://learn.microsoft.com/aspnet/core/fundamentals/servers/kestrel/security-considerations?view=aspnetcore-10.0
- Microsoft Forwarded Headers / trusted proxies: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0
- GameCI Unity Builder (`buildsPath`, `buildName`, custom build methods and artifact output): https://game.ci/docs/github/builder/
- Unity project organization and version control: https://unity.com/how-to/organizing-your-project
- Unity Multiplayer / Netcode: https://docs.unity.com/multiplayer/netcode/netcode
- Unity competitive game architecture: https://docs.unity.com/multiplayer/game-types/competitive-games
- Nakama authoritative multiplayer: https://heroiclabs.com/docs/nakama/concepts/multiplayer/authoritative/
- Photon Fusion topologies: https://doc.photonengine.com/fusion/v2/manual/network-topologies
- OpenTelemetry .NET metrics: https://opentelemetry.io/docs/languages/dotnet/metrics/
- BenchmarkDotNet diagnosers: https://benchmarkdotnet.org/Configs/Diagnosers.htm
- Unity 6.3 profiling: https://docs.unity.com/en-us/engine/6000.3/manual/analysis

---

**قرار المراجعة:** اعتماد البنية الحالية كأساس prototype/beta مغلقة بعد إتمام اختبارات clean build. منع public competitive release إلى حين إغلاق P0. لا يتم ترقية أي عنصر من BLOCKED إلى DONE دون artifact أو log/metric يثبت نجاحه.


---

## ملحق المراجعة والاستكمال — 2026-12-09

### تصحيح حالة GitHub
أظهر الاستعلام المباشر عن `https://api.github.com/repos/live-egypt/ArenaStrike/git/trees/main?recursive=1` أن فرع `main` يحتوي 29 مدخلًا فقط: README وملفات `.github/workflows` الأمنية، ولا توجد فيه `src/` أو `UnityClient/` أو `tests/`. لذلك وصف المشروع بأنه مرفوع أو أن CI الأساسي للعبة يعمل سيكون غير صحيح. كذلك يوجد 327 تشغيلًا مسجلًا في Actions؛ من أحدث مجموعة push فشلت عدة workflows أمنية/تجارية بسبب إعدادات أو متطلبات غير متوفرة، بينما نجحت بعض الفحوص مثل OSV-Scanner وScorecard وDevSkim وBandit وPSScriptAnalyzer. يجب تدقيق كل workflow قبل الإبقاء عليه، وليس تفعيل كل تطبيق أمني دفعة واحدة.

### تعديل عميل WebSocket في الحزمة المحلية
تم تعديل `UnityWebSocketClient.cs` و`ClientBootstrap.cs` كما يلي:
- incoming control queue محدودة إلى 16 رسالة، وoutgoing control queue إلى 8.
- `snap` و`input` قابلان للاستبدال؛ يحتفظ العميل بأحدث snapshot وأحدث input بدل تراكم backlog.
- يتم فرض حد حجم الرسالة على البايتات المتراكمة قبل كتابة الجزء إلى الذاكرة.
- يتم فك UTF-8 بعد اكتمال الرسالة كاملة، حتى لا يتلف الحرف الذي ينقسم بين أجزاء WebSocket.
- الرسائل الثنائية غير مدعومة في البروتوكول النصي وتؤدي إلى إنهاء الاتصال.
- تجاوز حد التحكم أو حجم الرسالة يؤدي إلى إيقاف الاتصال بدل إسقاط رسالة تحكم بصمت.

هذه تغييرات مصدر محلي، ولم تُختبر بمترجم Unity أو على جهاز. لذلك لا تُعد مكتملة/معتمدة قبل Unity compile وEditMode/PlayMode وnetwork stress tests. كما أن سياسة latest-input قد تتجاوز بعض ticks تحت الضغط؛ يجب تأكيد ذلك باختبار reconciliation والـ server input semantics قبل إصدار موبايل.

### نقاط ما زالت BLOCKED
1. لا توجد مصادقة/هوية؛ anonymous join غير مقبول للترتيب التنافسي العام.
2. ForwardedHeaders لا يحدد KnownProxies/KnownNetworks؛ يجب ضبطها حسب بنية الاستضافة الحقيقية.
3. حد 64 اتصالًا و60 input/s لكل اتصال حدود عملية واحدة، لا تحمي من distributed abuse عند الحافة.
4. الخادم يستخدم bounded outbound channel بسعة 4 مع DropOldest، لكن لا توجد metrics منشورة لعدد الإسقاطات أو slow clients.
5. لا يوجد reconnect/resume protocol موثق.
6. لا يوجد exporter فعلي للـ metrics أو benchmark baseline منشور.
7. Unity project settings وasmdef وmeta غير مكتملة بحسب الأرشيف؛ لا يجوز اعتماد بناء موبايل قبل clean import/test.
8. Docker tags لا تثبت base image digest ولا تنتج SBOM/provenance/signature في workflow الأساسي.

### معايير قبول transport قبل دمج التعديل
- Unity compile على 6000.3.30f1 بلا أخطاء أو تحذيرات جديدة.
- اختبارات حدود fragmentation عند `limit-1`, `limit`, `limit+1`، مع UTF-8 multibyte boundary.
- إثبات أن `snap` coalescing لا يؤخر `welcome` ولا يحجب `error`.
- إثبات عدم تراكم outgoing inputs مع slow send socket.
- لا exceptions غير ملحوظة، ولا Unity API من worker thread.
- اختبار 30 دقيقة على شبكة متذبذبة مع ثبات الذاكرة وعدم نمو queue.

**الحكم:** التحسين المحلي خطوة باتجاه ثبات النقل فقط. لا يُغلق P1-1 أو P1-2 نهائيًا قبل اختبارات runtime. ولا يتغير قرار منع public competitive release حتى إغلاق P0.

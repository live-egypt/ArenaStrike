# ArenaStrike — لعبة قتال الساحة التكتيكية

لعبة تصويب جماعية حتمية تعمل بسرعة `30 Hz` مع سيرفر مرجعي (Authoritative Server) وذكاء اصطناعي متعدد الوكلاء، ومصممة للاستهداف المباشر لمنصات الموبايل (**Android 12+** و**iOS 15+**) وسطح المكتب.

## حالة الإصدار الحالية

**الحالة: Prototype / Pre-release — غير معتمد للنشر التنافسي العام.**

- تصميم المحاكاة والخادم موثق، لكن يلزم إثبات clean build واختبارات Unity على الإصدار المحدد قبل اعتماد إصدار قابل للتوزيع.
- تغييرات نقل WebSocket الأخيرة تتضمن طوابير محدودة ودمج snapshots/inputs وحدًا لرسائل fragments؛ وهي بانتظار Unity runtime/network stress tests.
- يلزم قبل النشر العام: WSS مع proxy موثوق، هوية ومصادقة، حدود اتصال ورسائل عند الحافة، مراقبة metrics، واختبارات حمل وأجهزة فعلية.
- الأرشيف المحلي لا يعني أن المصدر موجود في GitHub؛ تحقق من فرع المستودع ونتائج CI قبل أي إصدار.

## المزايا الرئيسية
* **نواة محاكاة حتمية (`ArenaStrike.Core`):** حسابات بالأعداد الصحيحة فقط (`int`/`long` بالسنتيمتر والـ Tick) لضمان تطابق النتائج 100% بين `.NET 10` و`Unity 6.3 IL2CPP`.
* **حركات ومعدات تكتيكية كاملة:** الوقوف، القرفصاء، الانبطاح، الركض السريع (`Sprint`)، الميول الجانبي (`Lean`)، الذخيرة وإعادة التلقيم، وسلاحين (**رشاش** و**دفعة ثلاثية**).
* **عالم بصري متكامل:** أرضية شبكية تكتيكية (`40m × 30m`)، 4 مخابئ حقيقية، مبانٍ متعددة الطبقات، مركبات ودراجات نارية، أشخاص، حيوانات، وطيور محيطة، وخريطة مصغرة تكتيكية (`Minimap`) ومؤثرات صوتية وبصرية إجرائية.
* **ذكاء اصطناعي متعدد الوكلاء (`BotBrain.cs`):** 3 أدوار تكتيكية (`Aggressor` و`Flanker` و`Guardian`) مع تصويب استباقي ومراوغة المقذوفات والالتفاف حول العوائق، بالإضافة إلى وضع **تجربة أوفلاين بالذكاء الاصطناعي** على الهاتف.
* **تحكم باللمس بنمط الألعاب الشهيرة:** عصا تحكم عائمة متعددة اللمس (`fingerId`) وزر إطلاق وأزرار الحركات على الجانب الأيمن.

## التشغيل السريع
```bash
# 1. بناء واختبار النواة والسيرفر والتحقق من القواعد
dotnet test ArenaStrike.sln -c Release
python3 tools/verify-repo.py

# 2. تشغيل السيرفر محلياً
dotnet run --project src/ArenaStrike.Server -c Release

# 3. تجهيز مكتبة النواة لمحرك Unity
bash tools/build-core-dll.sh
```

## هيكل المستودع
| المسار | الوصف |
| :--- | :--- |
| `src/ArenaStrike.Core/` | المحاكاة المشتركة، الذكاء الاصطناعي (`BotBrain`)، البروتوكول (`Wire`)، والتنبؤ (`Prediction`). |
| `src/ArenaStrike.Server/` | سيرفر WebSocket مبني على ASP.NET Core بدون حزم خارجية. |
| `tests/ArenaStrike.Tests/` | اختبارات NUnit الشاملة للمحاكاة والبروتوكول والذكاء الاصطناعي وقوانين العالم. |
| `UnityClient/` | عميل Unity 6.3 (`6000.3.30f1`) للموبايل مع واجهة اللمس والصوتيات والعالم ثلاثي الأبعاد. |
| `.github/workflows/` | خطوط CI/CD لبناء واختبار `.NET` وتوليد **Android 12+ APK** وتصدير **iOS** تلقائياً. |
| `docs/` | التوثيق المعماري، البروتوكول، الأمان، قواعد العالم (`WORLD-RULES.md`)، وخارطة الطريق التجارية (`COMMERCIAL-ROADMAP.md`). |

## تعليمات التطوير وإدارة المشروع
- تعليمات دائمة للمساهمين والوكلاء: [AGENTS.md](AGENTS.md).
- تعليمات جاهزة للصقها في Project instructions داخل ChatGPT: [docs/CHATGPT_PROJECT_INSTRUCTIONS_AR.md](docs/CHATGPT_PROJECT_INSTRUCTIONS_AR.md).
- خارطة التحسين المرحلية: [docs/IMPROVEMENT_ROADMAP.md](docs/IMPROVEMENT_ROADMAP.md).
- سجل إعادة التحقق من CI وقواعد حماية main بتاريخ 2026-12-15: [docs/PHASE_LOG_2026-12-15_CI_REVALIDATION.md](docs/PHASE_LOG_2026-12-15_CI_REVALIDATION.md).
- خطة التنفيذ والتحكم المرحلي الحالية (لقطة 2026-12-14): [docs/EXECUTION_CONTROL_2026-12-14.md](docs/EXECUTION_CONTROL_2026-12-14.md).
- سجل نتائج المرحلة الحالي: [docs/PHASE_LOG_2026-12-09.md](docs/PHASE_LOG_2026-12-09.md).
- Current repository inventory and verified CI evidence: [docs/PHASE_LOG_2026-12-10_REPOSITORY_INVENTORY.md](docs/PHASE_LOG_2026-12-10_REPOSITORY_INVENTORY.md).
- GameCI validation and workflow cleanup: [docs/PHASE_LOG_2026-12-10_GAMECI_VALIDATION.md](docs/PHASE_LOG_2026-12-10_GAMECI_VALIDATION.md).
- Unity Personal license and GameCI setup: [docs/GITHUB_ACTIONS_UNITY_SETUP.md](docs/GITHUB_ACTIONS_UNITY_SETUP.md).

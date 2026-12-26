# دليل التشغيل والـ CI وتطبيقات GitHub — ArenaStrike

> حُدّث هذا الدليل لمطابقة Workflows الفعلية (2026-12-19). المرجع العملياتي التفصيلي: `docs/RUNBOOK.md`.

## 1. خطوط العمل الفعلية على GitHub (`.github/workflows/`)
| الملف | الوظيفة | المحفزات (`Triggers`) | الصلاحيات |
| :--- | :--- | :--- | :--- |
| `arenastrike-ci.yml` | بناء `.NET 10`، الاختبارات، `verify-repo`، **Policy Gate**، والاختبار الحي `smoke-test.sh`. | `pull_request`، `push` على `main`، وجدول أسبوعي. | `contents: read` |
| `arenastrike-security.yml` | فحص الأسرار (`gitleaks` على التاريخ الكامل) وفحص أمان الـ Workflows (`zizmor`). | `pull_request`، `push` على `main`، وجدول أسبوعي. | `contents: read` |
| `arenastrike-unity-mobile.yml` | اختبارات Unity EditMode/PlayMode، بناء **Android 12+ APK**، تصدير **iOS Xcode** كـ artifacts. **لا ينشر GitHub Release تلقائياً** (لا يوجد job نشر في Workflow). | `workflow_dispatch`، `push` على `main` والوسوم `v*`، `pull_request` (لمسارات Core/UnityClient)، وجدول weekly. | `contents: read` |
| `arenastrike-ghcr-publish.yml` | بناء ودفع صورة السيرفر إلى GHCR **يدوياً فقط** بعد إدخال كلمة التأكيد `PUBLISH`، ويسجل الـ digest الثابت. **لا محفزات push إطلاقاً.** | `workflow_dispatch` فقط. | `contents: read` + `packages: write` في وظيفة النشر فقط |

## 2. الإعدادات المطلوبة داخل GitHub (`live-egypt/ArenaStrike`)
1. **الأسرار (`Settings > Secrets and variables > Actions`):**
   * `UNITY_LICENSE`، `UNITY_EMAIL`، `UNITY_PASSWORD`.
   * **الحالة الحالية (مؤكدة من logs CI):** `UNITY_EMAIL` و`UNITY_PASSWORD` مَعتمدان، و**`UNITY_LICENSE` ناقص** — لذلك تفشل خطوة «Validate Unity Personal activation secrets» قبل تشغيل اختبارات Unity.
2. **Dependabot:** مفعّل لتحديث حزم NuGet وإجراءات GitHub أسبوعياً (لا يغطي صور Docker base).
3. **Branch Protection / Ruleset على `main`:** PR + review + required checks. ملاحظة بنيوية: `CODEOWNERS` يحدد `@live-egypt` مالكاً وحيداً، لذا يلزم **مالك/collaborator ثانٍ** لتمكين موافقة مراجعة مستقلة (حالياً GitHub يرفض الدمج الآلي لذلك).

## 3. توزيع العمل على الوكلاء والمهارات
* **وكيل المحاكاة والفيزياء (`ArenaStrike.Core`):** حتمية الأعداد الصحيحة، العوائق، الوضعيات، المقذوفات.
* **وكيل الذكاء الاصطناعي (`BotBrain.cs`):** 3 أدوار تكتيكية + التصويب الاستباقي والالتفاف.
* **وكيل المراقبة المبكرة (`ClientWatchdog.cs`):** FPS، توقف اللقطات، تباعد التنبؤ، وسلامة الحدود.
* **وكيل البناء (`MobileBuild.cs` + `arenastrike-unity-mobile.yml`):** بناء Android 12+ وiOS.

## 4. العناصر المقفلة / المؤجلة لبوابات CI
* **تشغيل Unity الفعلي (EditMode/PlayMode):** مُقفل حالياً بسبب غياب secret `UNITY_LICENSE` (انظر القسم 2). المسار البديل Buildalon قيد التقييم في PR مفتوح.
* **توقيع ملف `.ipa` النهائي لـ iOS:** يتطلب Runner من نوع `macos` وشهادات Apple Developer؛ التصدير يتم كــ Xcode project artifact فقط، والتوقيع مؤجل لمرحلة App Store Connect بموافقة بشرية.

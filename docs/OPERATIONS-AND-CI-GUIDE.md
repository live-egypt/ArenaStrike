# دليل التشغيل والـ CI وتطبيقات GitHub والحالة النهائية — ArenaStrike

## 1. خطوط العمل المطلوبة على GitHub (`.github/workflows/`)
| الملف | الوظيفة | المحفزات (`Triggers`) | الصلاحيات |
| :--- | :--- | :--- | :--- |
| `ci.yml` | بناء `.NET 10`، اختبارات الوحدة والإجهاد، فحص `verify-repo.py`، والاختبار الحي `smoke-test.sh`. | `pull_request`, `push` على `main`, وجدول أسبوعي (`cron`). | `contents: read` |
| `security.yml` | فحص الأسرار (`gitleaks`) وفحص أمان الـ Workflows (`zizmor`). | `pull_request`, `push` على `main`, وجدول أسبوعي. | `contents: read` |
| `unity-mobile.yml` | بناء `ArenaStrike.Core.dll`، اختبارات `EditMode + PlayMode`، تخزين `Library` مؤقتاً، بناء **Android 12+ APK**، تصدير **iOS Xcode**، ونشر **GitHub Release** عند وسوم `v*`. | `workflow_dispatch`, `push` على `main` و`v*`, `pull_request`, وجدول أسبوعي. | `contents: read` (`contents: write` حصراً في مهمة `publish-release-apk`) |
| `ghcr-publish.yml` | بناء صورة Docker للسيرفر ودفعها تلقائياً إلى `ghcr.io`. | `workflow_dispatch`, `push` على `main` و`v*`. | `contents: read`, `packages: write` |

---

## 2. التطبيقات والإعدادات المطلوبة داخل GitHub (`live-egypt/ArenaStrike`)
1. **الأسرار (`Settings > Secrets and variables > Actions`):**
   * `UNITY_LICENSE`، `UNITY_EMAIL`، `UNITY_PASSWORD` (لتشغيل `game-ci/unity-test-runner` و`unity-builder`).
2. **التطبيقات والأتمتة المفعّلة:**
   * **Dependabot (`.github/dependabot.yml`):** مفعّل لتحديث حزم NuGet وإجراءات GitHub أسبوعياً.
   * **GitHub Actions + GHCR:** مفعّل لنشر الـ APK في Releases وحاوية السيرفر في Packages.
   * **Branch Protection / Ruleset على `main`:** تفعيل `Require a pull request before merging` + `Require review from Code Owners` (`@live-egypt`) + إلزام نجاح فحوصات `build-test-verify-smoke` و`gitleaks` و`zizmor`.

---

## 3. توزيع العمل على الوكلاء والمهارات
* **وكيل المحاكاة والفيزياء (`ArenaStrike.Core`):** مسؤول عن حتمية الأعداد الصحيحة، العوائق، الوضعيات، والمقذوفات.
* **وكيل الذكاء الاصطناعي (`BotBrain.cs`):** 3 أدوار تكتيكية (`Aggressor`, `Flanker`, `Guardian`) + التصويب الاستباقي والالتفاف.
* **وكيل المراقبة المبكرة (`ClientWatchdog.cs`):** يراقب FPS، توقف اللقطات، تباعد التنبؤ، وسلامة الحدود على الهاتف.
* **وكيل البناء والتجربة (`MobileBuild.cs` & `unity-mobile.yml`):** يضمن بناء Android 12+ وiOS وتقليص الحجم تلقائياً.

---

## 4. تقرير العناصر المقفلة / المؤجلة لبوابات CI (Quarantined Items)
* **تجميع المحرك الفعلي (Unity 6.3 IL2CPP) واختبارات `PlayMode`:** لم يُشغّل محلياً لعدم توفر محرر Unity داخل حاوية الفحص؛ تم التحقق نحوياً ومعمارياً، ومُقفل للتنفيذ الفعلي على GitHub Actions (`unity-mobile.yml`).
* **توقيع ملف `.ipa` النهائي لـ iOS:** يتطلب Runner من نوع `macos-15` وشهادات Apple Developer؛ تم تصدير مشروع Xcode تلقائياً وتأجيل التوقيع لمرحلة النشر على App Store Connect.

# سجل المرحلة 2026-12-11 — التفاف Flanker حول العوائق (مصفوفة شاملة)

الحالة: **Prototype / Pre-release** — لا نشر عام. هذا السجل يوثق تغيير السلوك، الأدلة، ونتائج البحث الخارجي.

## 1. ملخص التغيير
- **المشكلة:** كان Flanker عالقًا في دورة حدّية أمام أي غطاء بينه وبين هدفه (`SteerAroundObstacle` يعيد استخدام إشارة `moveY` المتذبذبة من هدف التصويب) — لا يعبر الجدار أبدًا.
- **الحل:** `BotBrain.TryComputeCornerDetour` (Flanker فقط) بقواعد خروج من الظل حتمية:
  - داخل ظلّ X فقط → خروج أفقي من أقرب حافة ظل (مع إبقاء دفع X للأهداف القطرية غير-aligned).
  - بجانب العائق (داخل ظلّ Y فقط) → انزلاق على Y نحو الوجه الواقع في جهة الهدف.
  - منطقة الزاوية القطرية → دفع المحور الحر المؤدي لجهة الهدف.
- `GameConfig.FindBlockingObstacle` يعيد فهرس العائق المانع؛ `PointHitsObstacle` يفوّض إليه.
- كل الحسابات int/long بوحدات السنتيمتر وTick — لا float/double إطلاقًا (قانون 2.1 من WORLD-RULES).

## 2. مخطط قرار الالتفاف

```mermaid
flowchart TD
    A[Decide: moveX,moveY مطلوب] --> B{الخطوة التالية تصطدم بعائق؟}
    B -- لا --> Z[نفّذ الحركة المطلوبة]
    B -- نعم --> C{الدور = Flanker؟}
    C -- لا --> F[SteerAroundObstacle القديم]
    C -- نعم --> D{داخل ظلّ X فقط؟}
    D -- نعم --> E{هدف قطري وغير aligned؟}
    E -- نعم --> E1[انزلاق أفقي باتجاه moveX]
    E -- لا --> E2[خروج من أقرب حافة ظل X]
    D -- لا --> G{داخل ظلّ Y فقط؟}
    G -- نعم --> H[انزلاق رأسي نحو وجه جهة الهدف]
    G -- لا --> I[منطقة زاوية: دفع المحور الحر]
    E1 & E2 & H & I --> J{الخطوة البديلة حرة؟}
    J -- نعم --> Z
    J -- لا --> F
```

## 3. سير العمل المنفذ

```mermaid
flowchart LR
    W1[قراءة AGENTS.md + WORLD-RULES.md] --> W2[اختبار TDD يفشل أولا]
    W2 --> W3[قياس خط الأساس بالتتبع]
    W3 --> W4[إصلاح Core int-only]
    W4 --> W5[مصفوفة 4 عوائق x 4 اتجاهات + زوايا + انحدار أدوار]
    W5 --> W6[dotnet test 68/68 + verify-repo + smoke]
    W6 --> W7[PR #12 - CI كامل]
    W7 --> W8[دمج squash في main + حذف الفرع = فرع واحد]
```

## 4. الأدلة (PASS/FAIL/BLOCKED/NOT RUN)
| الفحص | النتيجة | الأداة |
|---|---|---|
| dotnet test ArenaStrike.sln -c Release | **PASS** 68/68 (مرتين) | .NET 10.0.404 |
| dotnet build (ضمن test) | **PASS** 0 تحذيرات/أخطاء | TreatWarningsAsErrors |
| bash tools/verify-repo.sh | **PASS** (منها "Core remains deterministic and integer-only") | — |
| bash tools/smoke-test.sh (خادم حقيقي + بروتوكول wire) | **PASS** exit 0 | — |
| CI: Analyze/CodeQL/Bearer/Codacy/DevSkim/CommitCheck | **PASS** | Actions run 48685603157/48685611810 |
| CI: Unity EditMode/PlayMode | **BLOCKED** — أسرار UNITY_LICENSE/UNITY_EMAIL/UNITY_PASSWORD غير مضبوطة في المستودع. الفشل موجود مسبقًا على main وليس من هذا التغيير. **يتطلب إجراء بشري:** مالك المستودع يضيف الأسرار الثلاثة من Settings > Secrets (لا تشارك القيم مع أي وكيل). راجع docs/GITHUB_ACTIONS_UNITY_SETUP.md | gh pr checks 12 |
| Unity يدويًا على جهاز | **NOT RUN** — لا Unity في بيئة التنفيذ؛ نجاح .NET لا يعني تحقق Unity | — |

خط الأساس قبل الإصلاح (نفس الاختبارات): Flanker يتذبذب بين y=935↔948 عند x=1040 ولا يعبر — الفشل مُعاد إنتاجه ثم أُصلح سببه الجذري (ثلاث دورات حدّية اكتشفتها المصفوفة وصُححت).

## 5. البحث الخارجي (مراجع متخصصة)
1. **الحتمية:** توصية الصناعة للمحاكاة الحتمية عبر المنصات هي الحساب الصحيح/نقطة-ثابتة وحظر float ([Deterministic Lockstep Demystified](https://zacksinisi.com/deterministic-lockstep-networking-demystified/)، [beefed.ai — Fixed-Point Physics](https://beefed.ai/en/deterministic-fixed-point-physics)). قياسات [IronWarrior/UnityCrossPlatformDeterministicFloats](https://github.com/IronWarrior/UnityCrossPlatformDeterministicFloats) تثبت أن العمليات الحسابية الأساسية للـ float متطابقة على IL2CPP عبر المنصات لكن دوال `System.Math` المثلثية ليست كذلك → **يبقى قرار int-only هو الأأمن**، ولا حاجة لتغييره.
2. **Netcode:** الخادم المرجعي الحتمي 30Hz + تنبؤ العميل/المصالحة هو النموذج القياسي لألعاب التصويب (30–64Hz) ([Unity Netcode prediction](https://docs.unity3d.com/Packages/com.unity.netcode@6.5/manual/intro-to-prediction.html)، [Edgegap netcode fundamentals](https://edgegap.com/blog/netcode-fundamentals-ping-tick-rate-and-network-models-explained)) → تصميم ArenaStrike الحالي مطابق؛ لا تغيير.
3. **ذكاء البوت:** فشل "تقديم/تراجع للأبد" عند اجتماع تجنب العائق مع Seek هو نمط موثق، وحله التزام اتجاهي بعرض العمودي ([Steering Behaviors: Avoidance and Anti-Oscillation](https://www.slashskill.com/steering-behaviors-for-game-ai-avoidance-and-anti-oscillation-in-godot-4/)) — قواعد خروج الظل المنفذة تطابق هذا المبدأ. الخيار المستقبلي الأقوى: [Flow Field حتمي](http://www.gameaipro.com/GameAIPro/GameAIPro_Chapter23_Crowd_Pathfinding_and_Steering_Using_Flow_Field_Tiles.pdf) (Dijkstra على شبكة 4 عوائق) — يحتاج ADR وقرار بشري (ميزانية أداء مقابل 16 وكيلًا كحد أقصى).

## 6. بنود تتطلب مراجعة بشرية متخصصة (قرارات حاسمة)
1. **BLOCKED-إجراء مالك:** إضافة أسرار Unity الثلاثة لتشغيل EditMode/PlayMode في CI (راجع docs/GITHUB_ACTIONS_UNITY_SETUP.md).
2. **ADR مطلوب:** محلل Roslyn يحظر float/`System.Math` في ArenaStrike.Core وقت الترجمة (نمط FPM.Analyzers) — إضافة اعتمادية جديدة تستلزم ADR في docs/DECISIONS.md وموافقة بشرية.
3. **ADR مطلوب:** Flow Field حتمي للتنقل بدل الانزلاق التفاعلي إذا زاد عدد الوكلاء — قرار أداء/تصميم.
4. **متخصص أمن شبكات:** بند P1 المفتوح من PHASE_LOG_2026-12-09: `KnownProxies/KnownNetworks` وسياسة Origin لـ `/ws` (التنفيذ يخص ingress الإنتاج؛ يلزم مراجعة بشرية).
5. **بوابات الإصدار:** لا إطلاق تنافسي قبل اكتمال بوابات docs/IMPROVEMENT_ROADMAP.md + docs/SECURITY.md + docs/RUNBOOK.md بأدلة موثقة وموافقة بشرية صريحة.

## 7. حالة هذه المتابعة
- تغييرات كود/اختبارات: **PASS** (منفذة ومُختبرة أعلاه).
- دمج PR #12 في main وحذف فرع المهمة: **PASS** (تفويض صريح من المالك لهذه الجلسة: مستودع بفرع واحد).
- الإصدار: **Prototype / Pre-release**.

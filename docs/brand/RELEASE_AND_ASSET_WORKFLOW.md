# ArenaStrike — Brand Asset & Release Workflow

## Purpose
إدارة دورة حياة الأصول من استلامها حتى إدخالها في Unity والتوزيع. لا تعتبر هذه الوثيقة بوابة إصدار برمجية ولا تغير حالة المنتج.

## Workflow
1. INTAKE: استلام الملفات مع اسم المورد وتاريخ التسليم وحقوق الاستخدام.
2. INVENTORY: جرد الملفات، الأبعاد، النوع، الشفافية، الألوان، checksum.
3. REVIEW: مراجعة فنية وبصرية وحقوقية من مختصين.
4. APPROVAL: اعتماد مالك العلامة/المنتج كتابةً.
5. EXPORT: إخراج SVG/PNG/Android/iOS/Store assets بالمواصفات المتفق عليها.
6. INTEGRATION: إضافة الأصول إلى المسار المناسب في Unity أو المتجر.
7. VALIDATION: فحص الاستيراد والبناء والأجهزة الفعلية.
8. RELEASE: ربط الأصول بإصدار محدد وملف manifest وSHA-256.
9. ARCHIVE: الاحتفاظ بالمصادر وملفات التصدير وسجل التغييرات.

## Proposed repository layout
```
docs/brand/
  BRAND_HANDOFF_AR.md
  RELEASE_AND_ASSET_WORKFLOW.md
  ASSET_REGISTER.csv
  approvals/
  references/
UnityClient/Assets/Art/Brand/
  Logos/
  AppIcons/
  Store/
  Fonts/
```
لا تنشئ مجلدات فارغة؛ أضفها عند استلام الأصول المعتمدة. لا تضع الخطوط قبل التحقق من ترخيص إعادة التوزيع.

## Asset register fields
`asset_id,path,product,variant,format,width,height,color_space,alpha,source,license,approval_status,sha256,integrated_commit,notes`

## Quality gates
- لا توجد أصول مجهولة المصدر أو الترخيص.
- لا توجد نسخ منخفضة الدقة مستخدمة كأصول رئيسية.
- لا توجد نصوص أو تفاصيل غير مقروءة في الأحجام الصغيرة.
- لا توجد أصول مكررة أو غير مستخدمة داخل حزمة الإنتاج.
- كل ملف مربوط بمصدر وموافقة وSHA-256.
- فحوص Unity import وAndroid/iOS build منفصلة عن فحوص .NET.

## Human review required
- حقوق العلامة والشعارات والخطوط.
- الموافقة النهائية على الهوية والمواد التسويقية.
- اعتماد لقطات المتجر والادعاءات التسويقية.
- أي تغيير يؤثر في تجربة اللعب أو واجهة الاستخدام.

## Branch and release policy
`main` هو خط التكامل الدائم. استخدم فروع مهام قصيرة وPRs للمراجعة. لا تحذف الفروع الموجودة ولا تعيد كتابة التاريخ بهدف الوصول إلى فرع واحد؛ نفّذ تنظيف الفروع القديمة بعد مراجعة PRs المفتوحة وحالة الحماية والنسخ المرجعية، وبموافقة المالك. لا دمج أو نشر تلقائي.

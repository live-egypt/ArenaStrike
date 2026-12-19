# رفع ArenaStrike من Termux

## لماذا نستخدم Termux؟
واجهة GitHub المتاحة في جلسة ChatGPT تستطيع إنشاء ملفات نصية وGit objects، لكنها لا تستطيع قراءة ملف ZIP المحلي مباشرة أو نقل مجلد المشروع كاملًا من مساحة ملفات هذه الجلسة إلى GitHub. لذلك لا أدّعي أن الرفع المباشر تم. هذا المسار يرفع المصدر من جهازك إلى فرع مراجعة منفصل، دون تعديل `main` مباشرة.

## الخطوات

1. نزّل `ArenaStrike-Production-Reviewed-Phase2.zip` إلى هاتف Android.
2. افتح Termux وامنح صلاحية الوصول للملفات:
   ```sh
   termux-setup-storage
   pkg update
   pkg install git
   ```
3. فك ضغط ZIP باستخدام مدير الملفات إلى مجلد يسهل الوصول إليه، مثل:
   `Download/ArenaStrike-Phase2/ArenaStrike`
4. انتقل إلى المجلد الذي يحتوي `README.md` و`ArenaStrike.sln`:
   ```sh
   cd ~/storage/downloads/ArenaStrike-Phase2/ArenaStrike
   ```
   قد يختلف المسار حسب مكان فك الضغط.
5. شغّل:
   ```sh
   bash tools/termux-import.sh
   ```
6. سيقوم السكربت باستنساخ `live-egypt/ArenaStrike` من الفرع الافتراضي **`main`**
   (بعد إتمام استيراد المصدر ودمجه في PR #4؛ الفرع المؤقت `import/phase2-source` متقاعد وفق ADR-013).
   يمكن تجاوز الفرع الافتراضي صراحة عبر المتغير `ARENASTRIKE_BRANCH`.
   ثم ينسخ المصدر ويتجنب الكتابة فوق ملفات GitHub Actions الموجودة، ويضيف Workflows المشروع بأسماء مستقلة.
7. راجع قائمة الملفات، ثم اكتب `PUSH` عند السؤال للموافقة على commit وpush.
8. عند طلب المصادقة، استخدم GitHub CLI أو بيانات Git HTTPS/رمز وصول شخصي (PAT) بصلاحية Contents: Read and write. لا تضع الرمز داخل السكربت ولا ترسله في المحادثة.
9. بعد نجاح الرفع افتح رابط الفرع الذي يطبعه السكربت، ثم أنشئ Pull Request إلى `main`. لا تدمج قبل مراجعة تعارضات Workflows ونتائج CI.

## حدود وسلامة
- السكربت لا يغيّر `main` ولا يستخدم force push.
- يرفض أي مستودع غير `live-egypt/ArenaStrike`.
- يحافظ على Workflows الموجودة على GitHub ويضيف Workflows الحزمة بأسماء `arenastrike-*`.
- إذا كان الفرع المستهدف موجودًا بالفعل، أوقف العملية وغيّر `ARENASTRIKE_BRANCH` إلى اسم جديد.
- راجع أي أسرار أو ملفات محلية قبل الموافقة على الرفع.
- نجاح push يعني رفع الملفات فقط، ولا يعني نجاح بناء .NET أو Unity أو اختبارات الأجهزة.

## في حال طلب GitHub كلمة مرور
GitHub لا يقبل كلمة مرور الحساب لعمليات Git عبر HTTPS. استخدم PAT من GitHub بإذن Contents: Read and write، أو أعدد SSH key في Termux. لا تشارك PAT أو مفتاح SSH الخاص.

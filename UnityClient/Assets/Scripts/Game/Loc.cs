using System.Collections.Generic;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Extensible localization manager. Arabic ("ar") is the default primary language,
    /// with built-in English ("en") and O(1) dictionary registration for future languages.
    /// Automatically applies ArabicText.Fix() for RTL languages.
    /// </summary>
    public static class Loc
    {
        private const string PrefLang = "ArenaStrike.Lang";
        public const string DefaultLanguage = "ar";

        private static readonly List<string> LanguageOrder = new List<string> { "ar", "en" };
        private static readonly HashSet<string> RtlLanguages = new HashSet<string> { "ar" };

        private static readonly Dictionary<string, Dictionary<string, string>> Tables =
            new Dictionary<string, Dictionary<string, string>>
            {
                ["ar"] = new Dictionary<string, string>
                {
                    ["menu"] = "القائمة",
                    ["hide"] = "إخفاء",
                    ["ai_on"] = "ذكاء تلقائي: تشغيل",
                    ["ai_off"] = "ذكاء تلقائي: إيقاف",
                    ["panel_title"] = "قائمة الاتصال والتجربة",
                    ["url"] = "الرابط:",
                    ["name"] = "الاسم:",
                    ["connect_online"] = "اتصال أونلاين",
                    ["offline_trial"] = "تجربة أوفلاين",
                    ["lang_btn"] = "اللغة: العربية",
                    ["connecting"] = "جاري الاتصال...",
                    ["offline_status"] = "تجربة أوفلاين (3 وكلاء)",
                    ["connected_wait"] = "متصل (بانتظار الترحيب)",
                    ["offline_err"] = "تعذر الاتصال: ",
                    ["online_player"] = "لاعب أونلاين #",
                    ["watchdog_lbl"] = "المراقب:",
                    ["scoreboard"] = "النتائج (قتل / موت)",
                    ["respawning"] = "جاري إعادة الإحياء...",
                    ["fire"] = "إطلاق",
                    ["crouch"] = "قرفصاء",
                    ["crouch_on"] = "[قرفصاء]",
                    ["prone"] = "انبطاح",
                    ["prone_on"] = "[انبطاح]",
                    ["stand"] = "وقوف",
                    ["sprint"] = "ركض",
                    ["sprint_on"] = "[ركض]",
                    ["reload"] = "تلقيم",
                    ["lean_l"] = "ميل يسار",
                    ["lean_l_on"] = "[ميل يسار]",
                    ["lean_r"] = "ميل يمين",
                    ["lean_r_on"] = "[ميل يمين]",
                    ["rifle"] = "رشاش",
                    ["burst"] = "دفعة",
                    ["ammo"] = "ذخيرة",
                    ["stam"] = "طاقة",
                    ["eliminated"] = "أقصى اللاعب #",
                    ["wss_hint"] = "استخدم wss:// على أندرويد 12+ | الأوفلاين يعمل دائماً",
                    ["touch_hint"] = "اليسار للحركة | اليمين للإطلاق | ذكاء تلقائي للاختبار",
                    ["lang_restart_title"] = "تغيير اللغة يتطلب إعادة التشغيل",
                    ["restart_now"] = "إعادة التشغيل الآن",
                    ["later"] = "لاحقاً",
                    ["cancel"] = "إلغاء",
                },
                ["en"] = new Dictionary<string, string>
                {
                    ["menu"] = "Menu",
                    ["hide"] = "Hide",
                    ["ai_on"] = "AI Auto: ON",
                    ["ai_off"] = "AI Auto: OFF",
                    ["panel_title"] = "Multi-Agent Trial & Server",
                    ["url"] = "URL:",
                    ["name"] = "Name:",
                    ["connect_online"] = "Connect Online",
                    ["offline_trial"] = "Offline AI Trial",
                    ["lang_btn"] = "Language: English",
                    ["connecting"] = "Connecting...",
                    ["offline_status"] = "Offline AI Trial (3 Agents)",
                    ["connected_wait"] = "Connected (waiting)",
                    ["offline_err"] = "Offline fallback: ",
                    ["online_player"] = "Online Player #",
                    ["watchdog_lbl"] = "Watchdog:",
                    ["scoreboard"] = "Scoreboard (K / D)",
                    ["respawning"] = "RESPAWNING...",
                    ["fire"] = "FIRE",
                    ["crouch"] = "Crouch",
                    ["crouch_on"] = "[Crouch]",
                    ["prone"] = "Prone",
                    ["prone_on"] = "[Prone]",
                    ["stand"] = "Stand",
                    ["sprint"] = "Sprint",
                    ["sprint_on"] = "[Sprint]",
                    ["reload"] = "Reload",
                    ["lean_l"] = "Lean L",
                    ["lean_l_on"] = "[Lean L]",
                    ["lean_r"] = "Lean R",
                    ["lean_r_on"] = "[Lean R]",
                    ["rifle"] = "Rifle",
                    ["burst"] = "Burst",
                    ["ammo"] = "Ammo",
                    ["stam"] = "Stam",
                    ["eliminated"] = "eliminated P",
                    ["wss_hint"] = "Use wss:// on Android 12+ | Offline AI works anytime",
                    ["touch_hint"] = "Left = Move | Right = Fire | AI Auto = Stress Test",
                    ["lang_restart_title"] = "Restart required to apply language",
                    ["restart_now"] = "Restart Now",
                    ["later"] = "Later",
                    ["cancel"] = "Cancel",
                }
            };

        private static string _current = DefaultLanguage;
        private static string _pending = DefaultLanguage;
        // Caches the final (optionally shaped) string per key so OnGUI does not
        // re-run ArabicText.Fix allocations every frame. Cleared on any
        // current-language change.
        private static readonly Dictionary<string, string> ShapedCache = new Dictionary<string, string>();

        public static string CurrentLanguage => _current;
        public static string PendingLanguage => _pending;
        public static bool HasPendingLanguageChange => _pending != _current;
        public static bool IsRtl => RtlLanguages.Contains(_current);

        public static void LoadSavedLanguage()
        {
            if (PlayerPrefs.HasKey(PrefLang))
            {
                SetLanguage(PlayerPrefs.GetString(PrefLang));
            }
            else
            {
                _current = DefaultLanguage;
                _pending = DefaultLanguage;
            }
        }

        public static void SetLanguage(string code)
        {
            if (!string.IsNullOrEmpty(code) && Tables.ContainsKey(code))
            {
                _current = code;
                _pending = code;
                ShapedCache.Clear();
                PlayerPrefs.SetString(PrefLang, _current);
                PlayerPrefs.Save();
            }
        }

        public static void RequestLanguage(string code)
        {
            if (!string.IsNullOrEmpty(code) && Tables.ContainsKey(code))
            {
                // Pending choice is intentionally NOT persisted here: "later"
                // must not survive a process restart before the user applies it.
                _pending = code;
            }
        }

        public static void CyclePendingLanguage()
        {
            int idx = LanguageOrder.IndexOf(_pending);
            int next = (idx + 1) % LanguageOrder.Count;
            RequestLanguage(LanguageOrder[next]);
        }

        public static void CancelPendingLanguage()
        {
            _pending = _current;
        }

        public static void ApplyPendingLanguageForRestart()
        {
            _current = _pending;
            ShapedCache.Clear();
            PlayerPrefs.SetString(PrefLang, _current);
            PlayerPrefs.Save();
        }

        public static void RegisterLanguage(string code, Dictionary<string, string> entries, bool isRtl)
        {
            if (string.IsNullOrEmpty(code) || entries == null) return;
            Tables[code] = entries;
            if (!LanguageOrder.Contains(code)) LanguageOrder.Add(code);
            if (isRtl) RtlLanguages.Add(code);
            ShapedCache.Clear();
        }

        public static string Raw(string key)
        {
            if (Tables.TryGetValue(_current, out Dictionary<string, string> table) &&
                table.TryGetValue(key, out string val))
            {
                return val;
            }
            if (Tables[DefaultLanguage].TryGetValue(key, out string fallback))
            {
                return fallback;
            }
            return key;
        }

        public static string T(string key)
        {
            if (ShapedCache.TryGetValue(key, out string cached)) return cached;
            string val = Raw(key);
            string result = IsRtl ? ArabicText.Fix(val) : val;
            ShapedCache[key] = result;
            return result;
        }
    }
}

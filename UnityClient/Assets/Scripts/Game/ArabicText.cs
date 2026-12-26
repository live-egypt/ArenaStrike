using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Lightweight zero-dependency Arabic contextual shaper + RTL display helper
    /// for Unity OnGUI, plus OS dynamic font fallback for Android 12+ and iOS.
    /// </summary>
    public static class ArabicText
    {
        private static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            // { isolated, final, initial, medial }
            { '\u0621', new[] { '\uFE80', '\uFE80', '\uFE80', '\uFE80' } }, // ء
            { '\u0622', new[] { '\uFE81', '\uFE82', '\uFE81', '\uFE82' } }, // آ
            { '\u0623', new[] { '\uFE83', '\uFE84', '\uFE83', '\uFE84' } }, // أ
            { '\u0624', new[] { '\uFE85', '\uFE86', '\uFE85', '\uFE86' } }, // ؤ
            { '\u0625', new[] { '\uFE87', '\uFE88', '\uFE87', '\uFE88' } }, // إ
            { '\u0626', new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' } }, // ئ
            { '\u0627', new[] { '\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E' } }, // ا
            { '\u0628', new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' } }, // ب
            { '\u0629', new[] { '\uFE93', '\uFE94', '\uFE93', '\uFE94' } }, // ة
            { '\u062A', new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' } }, // ت
            { '\u062B', new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' } }, // ث
            { '\u062C', new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' } }, // ج
            { '\u062D', new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' } }, // ح
            { '\u062E', new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' } }, // خ
            { '\u062F', new[] { '\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA' } }, // د
            { '\u0630', new[] { '\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC' } }, // ذ
            { '\u0631', new[] { '\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE' } }, // ر
            { '\u0632', new[] { '\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0' } }, // ز
            { '\u0633', new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' } }, // س
            { '\u0634', new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' } }, // ش
            { '\u0635', new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' } }, // ص
            { '\u0636', new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' } }, // ض
            { '\u0637', new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' } }, // ط
            { '\u0638', new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' } }, // ظ
            { '\u0639', new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' } }, // ع
            { '\u063A', new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' } }, // غ
            { '\u0641', new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' } }, // ف
            { '\u0642', new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' } }, // ق
            { '\u0643', new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' } }, // ك
            { '\u0644', new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' } }, // ل
            { '\u0645', new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' } }, // م
            { '\u0646', new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' } }, // ن
            { '\u0647', new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' } }, // ه
            { '\u0648', new[] { '\uFEED', '\uFEEE', '\uFEED', '\uFEEE' } }, // و
            { '\u0649', new[] { '\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0' } }, // ى
            { '\u064A', new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' } }, // ي
        };

        private static readonly HashSet<char> NonConnectorsAfter = new HashSet<char>
        {
            '\u0621', '\u0622', '\u0623', '\u0624', '\u0625', '\u0627',
            '\u0629', '\u062F', '\u0630', '\u0631', '\u0632', '\u0648', '\u0649'
        };

        public static Font CreateArabicFont(int size)
        {
            return Font.CreateDynamicFontFromOSFont(
                new[] { "Noto Sans Arabic", "Droid Sans Arabic", "Geeza Pro", "Tahoma", "Arial" },
                size);
        }

        public static string Fix(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            bool hasArabic = false;
            for (int i = 0; i < input.Length; i++)
            {
                if (input[i] >= '\u0600' && input[i] <= '\u06FF')
                {
                    hasArabic = true;
                    break;
                }
            }
            if (!hasArabic) return input;

            // Shape Arabic letters and reverse Arabic runs for LTR OnGUI rendering.
            StringBuilder shaped = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (!Forms.TryGetValue(c, out char[] glyphs))
                {
                    shaped.Append(c);
                    continue;
                }

                bool prevConnects = i > 0 && Forms.ContainsKey(input[i - 1]) && !NonConnectorsAfter.Contains(input[i - 1]);
                bool nextConnects = i + 1 < input.Length && Forms.ContainsKey(input[i + 1]) && !NonConnectorsAfter.Contains(c);

                int formIdx = 0; // isolated
                if (prevConnects && nextConnects) formIdx = 3; // medial
                else if (prevConnects) formIdx = 1;            // final
                else if (nextConnects) formIdx = 2;            // initial
                shaped.Append(glyphs[formIdx]);
            }

            char[] arr = shaped.ToString().ToCharArray();
            Array.Reverse(arr);
            RestoreLtrRuns(arr);
            return new string(arr);
        }

        // OnGUI renders left-to-right with no bidi support. After shaping and
        // reversing, contiguous Latin/digit runs must be restored to logical
        // order so mixed text such as "abc دفاع 12" keeps "abc" and "12"
        // readable instead of reversed.
        private static void RestoreLtrRuns(char[] arr)
        {
            int i = 0;
            while (i < arr.Length)
            {
                if (!IsLtrChar(arr[i])) { i++; continue; }
                int j = i;
                while (j < arr.Length && IsLtrChar(arr[j])) j++;
                Array.Reverse(arr, i, j - i);
                i = j;
            }
        }

        private static bool IsLtrChar(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                   (c >= '0' && c <= '9') || c == '#' || c == '+' ||
                   c == '-' || c == '.' || c == '/';
        }
    }
}

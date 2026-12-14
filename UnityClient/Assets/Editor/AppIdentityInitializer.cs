using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ArenaStrike.Client.Editor
{
    [InitializeOnLoad]
    public static class AppIdentityInitializer
    {
        public const string DisplayName = "ArenaStrike";
        public const string IconPath = "Assets/Branding/ArenaStrikeIcon.png";
        public const string ForegroundPath = "Assets/Branding/ArenaStrikeAdaptiveForeground.png";
        public const string BackgroundPath = "Assets/Branding/ArenaStrikeAdaptiveBackground.png";
        private const int Size = 1024;
        private static readonly Vector2[] BoltPoints =
        {
            new Vector2(58f, 212f), new Vector2(-92f, -28f), new Vector2(-2f, -28f),
            new Vector2(-60f, -212f), new Vector2(138f, 47f), new Vector2(48f, 47f)
        };

        static AppIdentityInitializer() { EditorApplication.delayCall += ApplyAfterImport; }

        private static void ApplyAfterImport()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ApplyAfterImport;
                return;
            }
            try { Apply(); }
            catch (Exception e) { Debug.LogError("[ArenaStrike] Identity initialization failed: " + e); }
        }

        public static void Apply()
        {
            EnsureAssets();
            Texture2D legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            Texture2D foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(ForegroundPath);
            Texture2D background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
            if (legacy == null || foreground == null || background == null)
                throw new InvalidOperationException("ArenaStrike icon assets could not be imported.");

            PlayerSettings.productName = DisplayName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, MobileBuild.PackageId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, MobileBuild.PackageId);
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            ApplyLegacyIcons(NamedBuildTarget.Android, legacy);
            ApplyLegacyIcons(NamedBuildTarget.iOS, legacy);

            bool adaptiveIconsApplied = TryApplyAdaptiveIcons(foreground, background);
            if (adaptiveIconsApplied)
            {
                Debug.Log("[ArenaStrike] Android adaptive icon slots configured.");
            }
            else
            {
                if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
                    throw new InvalidOperationException("Android is the active build target, but Unity did not expose adaptive icon slots.");
                Debug.Log("[ArenaStrike] Adaptive icon assignment is deferred until Android is the active build target.");
            }
        }

        private static string Absolute(string path)
        {
            const string prefix = "Assets/";
            if (!path.StartsWith(prefix, StringComparison.Ordinal)) throw new ArgumentException("Expected Assets-relative path.");
            return Path.Combine(Application.dataPath, path.Substring(prefix.Length).Replace('/', Path.DirectorySeparatorChar));
        }

        private static void EnsureAssets()
        {
            if (File.Exists(Absolute(IconPath)) && File.Exists(Absolute(ForegroundPath)) && File.Exists(Absolute(BackgroundPath))) return;
            Directory.CreateDirectory(Absolute("Assets/Branding"));
            Save(IconPath, RenderIcon(false, false));
            Save(ForegroundPath, RenderIcon(true, false));
            Save(BackgroundPath, RenderIcon(false, true));
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        }

        private static void Save(string path, Texture2D texture)
        {
            try { File.WriteAllBytes(Absolute(path), texture.EncodeToPNG()); }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        private static Texture2D RenderIcon(bool transparentForeground, bool backgroundOnly)
        {
            Color dark = new Color(19f / 255f, 19f / 255f, 19f / 255f, 1f);
            Color plum = new Color(38f / 255f, 33f / 255f, 47f / 255f, 1f);
            Color amber = new Color(227f / 255f, 154f / 255f, 27f / 255f, 1f);
            Color red = new Color(226f / 255f, 85f / 255f, 85f / 255f, 1f);
            Color[] pixels = new Color[Size * Size];
            if (backgroundOnly)
            {
                for (int i = 0; i < pixels.Length; i++) pixels[i] = dark;
            }
            else
            {
                float scale = transparentForeground ? 0.82f : 1f;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x + 0.5f - 512f;
                    float dy = y + 0.5f - 512f;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);
                    Color color = transparentForeground ? Color.clear : dark;
                    if (!transparentForeground && Mathf.Abs(radius - 350f) <= 13f) color = plum;
                    if (IsCrosshair(dx, dy, scale) || IsReticleArc(dx, dy, scale)) color = amber;
                    if (InsideBolt(dx / scale, dy / scale)) color = red;
                    pixels[y * Size + x] = color;
                }
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static bool IsCrosshair(float x, float y, float scale)
        {
            float w = 21f * scale;
            return SegmentDistance(x, y, 0f, 177f * scale, 0f, 322f * scale) <= w ||
                   SegmentDistance(x, y, 0f, -177f * scale, 0f, -322f * scale) <= w ||
                   SegmentDistance(x, y, 177f * scale, 0f, 322f * scale, 0f) <= w ||
                   SegmentDistance(x, y, -177f * scale, 0f, -322f * scale, 0f) <= w;
        }

        private static bool IsReticleArc(float x, float y, float scale)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (Mathf.Abs(r - 120f * scale) > 21f * scale) return false;
            float angle = (Mathf.Atan2(y, x) * Mathf.Rad2Deg + 360f) % 360f;
            return (angle >= 190f && angle <= 260f) || (angle >= 280f && angle <= 350f) ||
                   (angle >= 10f && angle <= 80f) || (angle >= 100f && angle <= 170f);
        }

        private static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float length = dx * dx + dy * dy;
            float t = length <= 0f ? 0f : Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / length);
            float ox = px - (ax + t * dx), oy = py - (ay + t * dy);
            return Mathf.Sqrt(ox * ox + oy * oy);
        }

        private static bool InsideBolt(float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = BoltPoints.Length - 1; i < BoltPoints.Length; j = i++)
                if ((BoltPoints[i].y > y) != (BoltPoints[j].y > y) && x < (BoltPoints[j].x - BoltPoints[i].x) * (y - BoltPoints[i].y) / (BoltPoints[j].y - BoltPoints[i].y) + BoltPoints[i].x)
                    inside = !inside;
            return inside;
        }

        private static void ApplyLegacyIcons(NamedBuildTarget target, Texture2D icon)
        {
            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (sizes == null || sizes.Length == 0) return;
            Texture2D[] icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = icon;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
        }

        // Reflection keeps lightweight Editor tests compilable without the Android module.
        private static bool TryApplyAdaptiveIcons(Texture2D foreground, Texture2D background)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) return false;
            Type kinds = Type.GetType("UnityEditor.Android.AndroidPlatformIconKind, UnityEditor.Android.Extensions");
            FieldInfo adaptive = kinds == null ? null : kinds.GetField("Adaptive", BindingFlags.Public | BindingFlags.Static);
            if (adaptive == null) return false;
            object kind = adaptive.GetValue(null);
            Type kindType = adaptive.FieldType;
            MethodInfo get = typeof(PlayerSettings).GetMethod("GetPlatformIcons", new[] { typeof(NamedBuildTarget), kindType });
            if (get == null) return false;
            Array slots = get.Invoke(null, new[] { (object)NamedBuildTarget.Android, kind }) as Array;
            if (slots == null || slots.Length == 0) return false;
            MethodInfo set = typeof(PlayerSettings).GetMethod("SetPlatformIcons", new[] { typeof(NamedBuildTarget), kindType, slots.GetType() });
            if (set == null) return false;
            Texture2D[] layers = { foreground, background };
            for (int i = 0; i < slots.Length; i++)
            {
                object slot = slots.GetValue(i);
                MethodInfo setTextures = slot == null ? null : slot.GetType().GetMethod("SetTextures", new[] { typeof(Texture2D[]) });
                if (setTextures == null) return false;
                setTextures.Invoke(slot, new object[] { layers });
                slots.SetValue(slot, i);
            }
            set.Invoke(null, new[] { (object)NamedBuildTarget.Android, kind, slots });
            return true;
        }
    }
}
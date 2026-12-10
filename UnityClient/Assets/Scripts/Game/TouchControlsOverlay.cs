using ArenaStrike.Core;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// PUBG-style floating joystick, Fire button, and localized tactical buttons.
    /// </summary>
    public sealed class TouchControlsOverlay
    {
        private Texture2D _circleTex;
        private Texture2D _ringTex;

        private void EnsureTextures()
        {
            if (_circleTex == null) _circleTex = CreateCircleTexture(128, false);
            if (_ringTex == null) _ringTex = CreateCircleTexture(128, true);
        }

        public void Draw(InputCollector input, float guiScale)
        {
            EnsureTextures();

            float w = Screen.width / guiScale;
            float h = Screen.height / guiScale;

            Vector2 originScreen = input.IsJoystickActive
                ? input.JoystickOrigin
                : new Vector2(Screen.width * 0.14f, Screen.height * 0.24f);
            Vector2 knobScreen = input.IsJoystickActive ? input.JoystickCurrent : originScreen;

            float ox = originScreen.x / guiScale;
            float oy = h - (originScreen.y / guiScale);
            float kx = knobScreen.x / guiScale;
            float ky = h - (knobScreen.y / guiScale);

            float outerSize = 110f;
            float knobSize = 46f;

            Color prev = GUI.color;
            GUI.color = input.IsJoystickActive
                ? new Color(1f, 1f, 1f, 0.55f)
                : new Color(1f, 1f, 1f, 0.25f);
            GUI.DrawTexture(new Rect(ox - outerSize * 0.5f, oy - outerSize * 0.5f, outerSize, outerSize), _ringTex);

            GUI.color = input.IsJoystickActive
                ? new Color(0.25f, 0.85f, 1f, 0.85f)
                : new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(new Rect(kx - knobSize * 0.5f, ky - knobSize * 0.5f, knobSize, knobSize), _circleTex);

            float fireSize = 86f;
            float fx = w - fireSize - 24f;
            float fy = h - fireSize - 24f;
            GUI.color = input.IsFirePressed
                ? new Color(1f, 0.35f, 0.2f, 0.9f)
                : new Color(0.95f, 0.25f, 0.25f, 0.55f);
            GUI.DrawTexture(new Rect(fx, fy, fireSize, fireSize), _circleTex);
            GUI.color = Color.white;
            GUI.Label(new Rect(fx + 22f, fy + 32f, 54f, 24f), Loc.T("fire"));
            GUI.color = prev;

            float btnW = 68f;
            float btnH = 30f;
            float rightCol = w - btnW - 18f;
            float midCol = rightCol - btnW - 8f;

            if (GUI.Button(new Rect(rightCol, fy - 38f, btnW, btnH),
                Loc.T(input.Stance == GameConfig.StanceCrouch ? "crouch_on" : "crouch")))
            {
                input.ToggleCrouch();
            }
            if (GUI.Button(new Rect(midCol, fy - 38f, btnW, btnH),
                Loc.T(input.Stance == GameConfig.StanceProne ? "prone_on" : "prone")))
            {
                input.ToggleProne();
            }
            if (GUI.Button(new Rect(rightCol, fy - 74f, btnW, btnH),
                Loc.T(input.IsSprinting ? "sprint_on" : "sprint")))
            {
                input.ToggleSprint();
            }
            if (GUI.Button(new Rect(midCol, fy - 74f, btnW, btnH), Loc.T("reload")))
            {
                input.TriggerReload();
            }
            if (GUI.Button(new Rect(midCol, fy - 110f, btnW, btnH),
                Loc.T(input.Lean == -1 ? "lean_l_on" : "lean_l")))
            {
                input.ToggleLean(-1);
            }
            if (GUI.Button(new Rect(rightCol, fy - 110f, btnW, btnH),
                Loc.T(input.Lean == 1 ? "lean_r_on" : "lean_r")))
            {
                input.ToggleLean(1);
            }
            if (GUI.Button(new Rect(midCol, fy + 48f, btnW, btnH),
                Loc.T(input.Weapon == GameConfig.WeaponBurst ? "burst" : "rifle")))
            {
                input.SwitchWeapon();
            }
        }

        private static Texture2D CreateCircleTexture(int size, bool ringOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            float rSq = r * r;
            float innerSq = (r * 0.82f) * (r * 0.82f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - r + 0.5f;
                    float dy = y - r + 0.5f;
                    float d2 = dx * dx + dy * dy;
                    bool inside = d2 <= rSq && (!ringOnly || d2 >= innerSq);
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}

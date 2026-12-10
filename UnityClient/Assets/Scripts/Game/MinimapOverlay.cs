using ArenaStrike.Core;
using UnityEngine;

namespace ArenaStrike.Client
{
    /// <summary>
    /// Renders a live tactical mini-map showing the 40m x 30m arena,
    /// cover structures, local player, enemies/AI agents, and active projectiles.
    /// </summary>
    public sealed class MinimapOverlay
    {
        private Texture2D _pixelTex;

        private void EnsureTexture()
        {
            if (_pixelTex == null)
            {
                _pixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _pixelTex.SetPixel(0, 0, Color.white);
                _pixelTex.Apply();
            }
        }

        public void Draw(GameState snap, int localPlayerId, float guiScale)
        {
            if (snap == null) return;
            EnsureTexture();

            float mapW = 148f;
            float mapH = 111f; // 4:3 aspect matching 4000x3000 cm arena
            float mapX = 12f;
            float mapY = 76f;

            Color prev = GUI.color;

            // Background
            GUI.color = new Color(0.05f, 0.07f, 0.10f, 0.78f);
            GUI.DrawTexture(new Rect(mapX, mapY, mapW, mapH), _pixelTex);

            // Border
            GUI.color = new Color(0.32f, 0.45f, 0.62f, 0.9f);
            GUI.DrawTexture(new Rect(mapX, mapY, mapW, 1.5f), _pixelTex);
            GUI.DrawTexture(new Rect(mapX, mapY + mapH - 1.5f, mapW, 1.5f), _pixelTex);
            GUI.DrawTexture(new Rect(mapX, mapY, 1.5f, mapH), _pixelTex);
            GUI.DrawTexture(new Rect(mapX + mapW - 1.5f, mapY, 1.5f, mapH), _pixelTex);

            // Obstacles
            GUI.color = new Color(0.45f, 0.55f, 0.68f, 0.85f);
            int obsCount = GameConfig.Obstacles.GetLength(0);
            for (int i = 0; i < obsCount; i++)
            {
                float xMin = (float)GameConfig.Obstacles[i, 0] / GameConfig.ArenaWidthCm * mapW;
                float xMax = (float)GameConfig.Obstacles[i, 2] / GameConfig.ArenaWidthCm * mapW;
                float yMin = (float)GameConfig.Obstacles[i, 1] / GameConfig.ArenaHeightCm * mapH;
                float yMax = (float)GameConfig.Obstacles[i, 3] / GameConfig.ArenaHeightCm * mapH;
                GUI.DrawTexture(new Rect(mapX + xMin, mapY + (mapH - yMax), xMax - xMin, yMax - yMin), _pixelTex);
            }

            // Projectiles
            GUI.color = Color.yellow;
            for (int i = 0; i < snap.ProjectileCount; i++)
            {
                ProjectileState pr = snap.Projectiles[i];
                float px = mapX + ((float)pr.X / GameConfig.ArenaWidthCm) * mapW;
                float py = mapY + mapH - ((float)pr.Y / GameConfig.ArenaHeightCm) * mapH;
                GUI.DrawTexture(new Rect(px - 1.5f, py - 1.5f, 3f, 3f), _pixelTex);
            }

            // Players
            for (int i = 0; i < snap.PlayerCount; i++)
            {
                PlayerState p = snap.Players[i];
                if (!p.Alive) continue;
                float px = mapX + ((float)p.X / GameConfig.ArenaWidthCm) * mapW;
                float py = mapY + mapH - ((float)p.Y / GameConfig.ArenaHeightCm) * mapH;
                bool isLocal = p.Id == localPlayerId;
                GUI.color = isLocal ? new Color(0.2f, 0.95f, 0.5f, 1f) : new Color(0.95f, 0.3f, 0.3f, 1f);
                float dot = isLocal ? 6f : 5f;
                GUI.DrawTexture(new Rect(px - dot * 0.5f, py - dot * 0.5f, dot, dot), _pixelTex);
            }

            GUI.color = prev;
        }
    }
}

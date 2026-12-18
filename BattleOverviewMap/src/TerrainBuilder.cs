using System;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattleOverviewMap
{
    // Works out which patch of the world the map shows, then paints a picture of the ground:
    // it asks the game for the ground height on a grid, colors each point by height like a
    // classic relief map, adds hill shading, and turns it into a texture the UI can draw.
    internal static class TerrainBuilder
    {
        private const int Resolution = 256;   // The picture is 256 x 256 pixels.

        // Pick the square of the world to show: the battle border plus a small margin.
        public static void ComputeWorldArea(Mission mission)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;

            // The battle border ("boundaries") is a list of corner points.
            try
            {
                foreach (var boundary in mission.Boundaries)
                    foreach (Vec2 p in boundary.Value)
                    {
                        minX = Math.Min(minX, p.x); minY = Math.Min(minY, p.y);
                        maxX = Math.Max(maxX, p.x); maxY = Math.Max(maxY, p.y);
                    }
            }
            catch { /* Some scenes have no border; we fall back below. */ }

            // No border? Use the area around everyone on the field instead.
            if (minX > maxX)
            {
                foreach (Agent a in mission.Agents)
                {
                    Vec3 p = a.Position;
                    minX = Math.Min(minX, p.x); minY = Math.Min(minY, p.y);
                    maxX = Math.Max(maxX, p.x); maxY = Math.Max(maxY, p.y);
                }
                if (minX > maxX) { minX = -100; minY = -100; maxX = 100; maxY = 100; }
                minX -= 100; minY -= 100; maxX += 100; maxY += 100;
            }

            // Make it square (so the map isn't stretched) and add 4% of breathing room.
            float size = Math.Max(maxX - minX, maxY - minY) * 1.04f;
            size = Math.Max(size, 50f);
            float cx = (minX + maxX) / 2f, cy = (minY + maxY) / 2f;
            MapData.WorldMinX = cx - size / 2f;
            MapData.WorldMinY = cy - size / 2f;
            MapData.WorldSize = size;
        }

        public static Texture Build(Mission mission, bool darkenOutside)
        {
            Scene scene = mission.Scene;
            int n = Resolution;
            float step = MapData.WorldSize / n;

            // 1) Ask the game for the ground height at the center of every pixel.
            var heights = new float[n * n];
            float lo = float.MaxValue, hi = float.MinValue;
            for (int py = 0; py < n; py++)
            {
                for (int px = 0; px < n; px++)
                {
                    float x = MapData.WorldMinX + (px + 0.5f) * step;
                    float y = MapData.WorldMinY + MapData.WorldSize - (py + 0.5f) * step;   // Top row = north.
                    float h = scene.GetTerrainHeight(new Vec2(x, y), false);
                    heights[py * n + px] = h;
                    if (h < lo) lo = h;
                    if (h > hi) hi = h;
                }
            }
            float range = Math.Max(hi - lo, 1f);

            // 2) Turn heights into colors.
            var rgba = new byte[n * n * 4];
            for (int py = 0; py < n; py++)
            {
                for (int px = 0; px < n; px++)
                {
                    int i = py * n + px;
                    float t = (heights[i] - lo) / range;
                    HeightColor(t, out float r, out float g, out float b);

                    // Hill shading: light comes from the top-left, so slopes facing it are
                    // brighter and slopes facing away are darker.
                    float hl = heights[py * n + Math.Max(px - 1, 0)];
                    float hr = heights[py * n + Math.Min(px + 1, n - 1)];
                    float hu = heights[Math.Max(py - 1, 0) * n + px];
                    float hd = heights[Math.Min(py + 1, n - 1) * n + px];
                    float dx = (hr - hl) / (2f * step), dy = (hd - hu) / (2f * step);
                    float shade = 1f + (-dx - dy) * 0.6f;
                    shade = Math.Max(0.55f, Math.Min(1.35f, shade));

                    // Contour line every 5 meters, drawn as a slightly darker pixel.
                    float contour = 1f;
                    if ((int)Math.Floor(heights[i] / 5f) != (int)Math.Floor(hr / 5f) ||
                        (int)Math.Floor(heights[i] / 5f) != (int)Math.Floor(hd / 5f))
                        contour = 0.85f;

                    float k = shade * contour;
                    if (darkenOutside)
                    {
                        float x = MapData.WorldMinX + (px + 0.5f) * step;
                        float y = MapData.WorldMinY + MapData.WorldSize - (py + 0.5f) * step;
                        if (!mission.IsPositionInsideBoundaries(new Vec2(x, y))) k *= 0.45f;
                    }

                    rgba[i * 4 + 0] = ToByte(r * k);
                    rgba[i * 4 + 1] = ToByte(g * k);
                    rgba[i * 4 + 2] = ToByte(b * k);
                    rgba[i * 4 + 3] = 255;
                }
            }

            return CreateTexture("battle_overview_map_terrain", rgba, n, n);
        }

        // A relief-map palette: dark green lowlands, light green, tan, brown, pale rocky tops.
        private static readonly float[] Stops = { 0f, 0.3f, 0.55f, 0.8f, 1f };
        private static readonly float[,] StopColors =
        {
            { 0.24f, 0.40f, 0.22f },
            { 0.42f, 0.55f, 0.30f },
            { 0.66f, 0.62f, 0.42f },
            { 0.55f, 0.42f, 0.30f },
            { 0.86f, 0.84f, 0.80f },
        };

        private static void HeightColor(float t, out float r, out float g, out float b)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            int s = 0;
            while (s < Stops.Length - 2 && t > Stops[s + 1]) s++;
            float f = (t - Stops[s]) / (Stops[s + 1] - Stops[s]);
            r = StopColors[s, 0] + (StopColors[s + 1, 0] - StopColors[s, 0]) * f;
            g = StopColors[s, 1] + (StopColors[s + 1, 1] - StopColors[s, 1]) * f;
            b = StopColors[s, 2] + (StopColors[s + 1, 2] - StopColors[s, 2]) * f;
        }

        private static byte ToByte(float v) => (byte)Math.Max(0, Math.Min(255, (int)(v * 255f)));

        // Packs pixels as a PNG and lets the game turn it into a GPU texture.
        public static Texture CreateTexture(string name, byte[] rgba, int width, int height)
        {
            Texture texture = Texture.CreateFromMemory(PngWriter.Encode(rgba, width, height));
            if (texture != null) texture.Name = name;
            return texture;
        }
    }
}

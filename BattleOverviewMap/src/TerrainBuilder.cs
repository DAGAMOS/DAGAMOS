using System;
using System.Collections.Generic;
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
        private const int Resolution = 320;   // The picture is 320 x 320 pixels.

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

        public static Texture Build(Mission mission, bool darkenOutside, bool showObjects)
        {
            Scene scene = mission.Scene;
            int n = Resolution;
            float step = MapData.WorldSize / n;

            // 1) Ask the game for the ground height at the center of every pixel.
            var heights = new float[n * n];
            var waterDepth = new float[n * n];   // 0 = dry land.
            float lo = float.MaxValue, hi = float.MinValue;
            for (int py = 0; py < n; py++)
            {
                for (int px = 0; px < n; px++)
                {
                    float x = MapData.WorldMinX + (px + 0.5f) * step;
                    float y = MapData.WorldMinY + MapData.WorldSize - (py + 0.5f) * step;   // Top row = north.
                    float h = scene.GetTerrainHeight(new Vec2(x, y), false);
                    heights[py * n + px] = h;

                    // Is there water here (sea, lake, river) above the ground? How deep?
                    float level = SafeWaterLevel(scene, x, y);
                    float depth = level - h;
                    if (depth > 0.05f && depth < 1000f) waterDepth[py * n + px] = depth;
                    else
                    {
                        // Only dry land counts for the height colors, so the sea floor
                        // doesn't squash all the land into one color.
                        if (h < lo) lo = h;
                        if (h > hi) hi = h;
                    }
                }
            }
            if (lo > hi) { lo = 0f; hi = 1f; }
            float range = Math.Max(hi - lo, 1f);

            // 1b) Buildings, walls, rocks, fences...: drop an invisible "ray" straight down onto each
            // pixel. If it lands on something solid above the ground, that's an object, and we
            // remember how tall it is.
            var objectHeight = new float[n * n];
            if (showObjects)
            {
                for (int py = 0; py < n; py++)
                {
                    for (int px = 0; px < n; px++)
                    {
                        int i = py * n + px;
                        if (waterDepth[i] > 0f) continue;   // Ships move, so we don't bake them in.
                        float x = MapData.WorldMinX + (px + 0.5f) * step;
                        float y = MapData.WorldMinY + MapData.WorldSize - (py + 0.5f) * step;
                        float top = scene.GetGroundHeightAtPosition(new Vec3(x, y, heights[i] + 40f));
                        float above = top - heights[i];
                        if (above > 0.7f && above < 40f) objectHeight[i] = above;
                    }
                }
            }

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

                    if (waterDepth[i] > 0f)
                    {
                        // Water: light blue in the shallows, deep blue further out.
                        float d = Math.Min(waterDepth[i] / 12f, 1f);
                        r = 0.32f + (0.07f - 0.32f) * d;
                        g = 0.55f + (0.20f - 0.55f) * d;
                        b = 0.66f + (0.38f - 0.66f) * d;
                        shade = 1f;
                        // A pale line where water meets land.
                        bool shore = waterDepth[py * n + Math.Max(px - 1, 0)] <= 0f || waterDepth[py * n + Math.Min(px + 1, n - 1)] <= 0f
                                  || waterDepth[Math.Max(py - 1, 0) * n + px] <= 0f || waterDepth[Math.Min(py + 1, n - 1) * n + px] <= 0f;
                        contour = shore ? 1.25f : 1f;
                    }

                    float oh = objectHeight[i];
                    if (oh > 0f)
                    {
                        // Objects are stone-grey; taller ones (roofs, towers) a bit lighter.
                        // A dark rim where the object meets open ground makes shapes easy to read.
                        float lift = Math.Min(oh / 12f, 1f);
                        r = 0.42f + 0.25f * lift; g = 0.39f + 0.23f * lift; b = 0.35f + 0.20f * lift;
                        bool edge = objectHeight[py * n + Math.Max(px - 1, 0)] <= 0f || objectHeight[py * n + Math.Min(px + 1, n - 1)] <= 0f
                                 || objectHeight[Math.Max(py - 1, 0) * n + px] <= 0f || objectHeight[Math.Min(py + 1, n - 1) * n + px] <= 0f;
                        shade = edge ? 0.55f : 1f;
                        contour = 1f;
                    }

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

            if (showObjects) PaintTrees(scene, rgba, n, step);

            return CreateTexture("battle_overview_map_terrain", rgba, n, n);
        }

        // Trees: we look through the scene's objects for ones named like trees and paint a dark
        // green round treetop the size of the tree on the picture.
        private static void PaintTrees(Scene scene, byte[] rgba, int n, float step)
        {
            var entities = new List<GameEntity>();
            scene.GetEntities(ref entities);
            foreach (GameEntity e in entities)
            {
                string name = e.Name;
                if (string.IsNullOrEmpty(name) || name.IndexOf("tree", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (!e.IsVisibleIncludeParents()) continue;

                Vec3 min = e.GlobalBoxMin, max = e.GlobalBoxMax;
                Vec3 center = e.GlobalPosition;
                float radius = Math.Max(max.x - min.x, max.y - min.y) / 2f;
                if (float.IsNaN(radius) || radius <= 0f || radius > 15f) radius = 3f;
                radius = Math.Max(radius, 1.5f);

                if (!MapData.ToMap(center.x, center.y, out float u, out float v)) continue;
                float cx = u * n, cy = v * n, rp = radius / step;
                int x0 = (int)(cx - rp), x1 = (int)(cx + rp) + 1, y0 = (int)(cy - rp), y1 = (int)(cy + rp) + 1;
                for (int py = Math.Max(y0, 0); py <= Math.Min(y1, n - 1); py++)
                    for (int px = Math.Max(x0, 0); px <= Math.Min(x1, n - 1); px++)
                    {
                        float dx = px + 0.5f - cx, dy = py + 0.5f - cy;
                        float d = (float)Math.Sqrt(dx * dx + dy * dy) / Math.Max(rp, 0.5f);
                        if (d > 1f) continue;
                        // Darker toward the rim so neighbouring trees stay separate.
                        float k = d > 0.75f ? 0.7f : 1f;
                        int i = (py * n + px) * 4;
                        Blend(rgba, i, 0.12f * k, 0.30f * k, 0.12f * k, 0.85f);
                    }
            }
        }

        private static void Blend(byte[] rgba, int i, float r, float g, float b, float a)
        {
            rgba[i] = ToByte(rgba[i] / 255f * (1f - a) + r * a);
            rgba[i + 1] = ToByte(rgba[i + 1] / 255f * (1f - a) + g * a);
            rgba[i + 2] = ToByte(rgba[i + 2] / 255f * (1f - a) + b * a);
        }

        // Asks the game for the water surface height at a point. Scenes without water may give
        // odd values or refuse, so anything strange counts as "no water".
        private static float SafeWaterLevel(Scene scene, float x, float y)
        {
            try
            {
                float level = scene.GetWaterLevelAtPosition(new Vec2(x, y), false, true);
                return float.IsNaN(level) || float.IsInfinity(level) ? float.MinValue : level;
            }
            catch
            {
                return float.MinValue;
            }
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

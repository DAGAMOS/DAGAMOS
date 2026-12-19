using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BattleOverviewMap
{
    // Works out which patch of the world the map shows, then paints a picture of it:
    // ground colored by height with hill shading, water in blue, and buildings, walls, rocks
    // and trees on top. The picture is kept as raw pixels (MapData.TerrainPixels); the view
    // turns it into a texture in whatever map shape you picked.
    internal static class TerrainBuilder
    {
        public const int Resolution = 320;   // The picture is 320 x 320 pixels.

        // What a spot on the map is covered by.
        private enum Cover : byte { Ground, Water, Building, Wall, Rock, Other }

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

        // Returns the picture as red, green, blue, alpha bytes (Resolution x Resolution).
        public static byte[] Build(Mission mission, bool darkenOutside, bool showObjects)
        {
            Scene scene = mission.Scene;
            int n = Resolution;
            float step = MapData.WorldSize / n;

            // Sea battles (War Sails) use a different water system. In those we ask about water
            // the same way the expansion itself does, and skip the ground-material lookup.
            bool naval = IsNaval(mission);
            Log("building map picture (naval: " + naval + ", scene: " + mission.SceneName + ")");

            // 1) Ground height and water depth at the center of every pixel.
            var heights = new float[n * n];
            var waterDepth = new float[n * n];   // 0 = dry land.
            float lo = float.MaxValue, hi = float.MinValue;
            for (int py = 0; py < n; py++)
            {
                for (int px = 0; px < n; px++)
                {
                    WorldAt(px, py, step, out float x, out float y);
                    int i = py * n + px;
                    float h = scene.GetTerrainHeight(new Vec2(x, y), false);
                    heights[i] = h;

                    float depth = SafeWaterLevel(scene, x, y, naval) - h;
                    if (depth > 0.05f && depth < 1000f) waterDepth[i] = depth;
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

            // 2) Objects: shoot an invisible ray straight down onto each pixel. If it hits an
            // object (not the ground), note how tall it is and what kind of thing it is,
            // judging by the object's name in the scene (houses, walls, rocks...).
            Log("heights and water done");
            var cover = new Cover[n * n];
            var objectHeight = new float[n * n];
            for (int i = 0; i < n * n; i++) if (waterDepth[i] > 0f) cover[i] = Cover.Water;
            if (showObjects)
            {
                var kinds = new Dictionary<UIntPtr, Cover>();
                var hits = new int[6];
                for (int py = 0; py < n; py++)
                {
                    for (int px = 0; px < n; px++)
                    {
                        int i = py * n + px;
                        if (waterDepth[i] > 0f) continue;   // Ships move, so we don't bake them in.
                        WorldAt(px, py, step, out float x, out float y);
                        // Step 1: is something standing here? (This finds the most objects.)
                        float top = scene.GetGroundHeightAtPosition(new Vec3(x, y, heights[i] + 40f));
                        float above = top - heights[i];
                        if (above < 0.7f || above > 40f) continue;
                        objectHeight[i] = above;

                        // Step 2: which object is it? A thin ray tells us, so we can read its name.
                        WeakGameEntity entity = default(WeakGameEntity);
                        bool gotEntity = false;
                        try
                        {
                            gotEntity = scene.RayCastForClosestEntityOrTerrain(new Vec3(x, y, heights[i] + 40f), new Vec3(x, y, heights[i] - 1f),
                                out float _, out Vec3 _, out entity, 0.05f, BodyFlags.None) && entity.IsValid;
                        }
                        catch { gotEntity = false; }
                        cover[i] = gotEntity ? Classify(entity, above, kinds) : (above > 3.5f ? Cover.Building : Cover.Other);
                        hits[(int)cover[i]]++;
                    }
                }
                Log("object pixels: buildings " + hits[(int)Cover.Building] + ", walls " + hits[(int)Cover.Wall]
                    + ", rocks " + hits[(int)Cover.Rock] + ", other " + hits[(int)Cover.Other] + " (" + kinds.Count + " objects)");
            }

            // 2b) The ground's colors follow the scene's climate (desert sand, snow, steppe grass,
            // green fields), worked out from the names of the scene and the things placed in it.
            Log("objects done");
            Climate climate = ClimateOf(mission);
            // Winter battles get snow on top of the normal ground.
            float snow = 0f;
            try { snow = Math.Max(0f, Math.Min(1f, scene.GetSnowDensity())); } catch { }

            // 3) Colors.
            var rgba = new byte[n * n * 4];
            for (int py = 0; py < n; py++)
            {
                for (int px = 0; px < n; px++)
                {
                    int i = py * n + px;
                    float h = heights[i];
                    float r, g, b, k = 1f;
                    int il = py * n + Math.Max(px - 1, 0), ir = py * n + Math.Min(px + 1, n - 1);
                    int iu = Math.Max(py - 1, 0) * n + px, id = Math.Min(py + 1, n - 1) * n + px;

                    switch (cover[i])
                    {
                        case Cover.Water:
                        {
                            // Light blue in the shallows, deep blue further out, pale at the shore.
                            float d = Math.Min(waterDepth[i] / 12f, 1f);
                            r = 0.32f + (0.07f - 0.32f) * d;
                            g = 0.55f + (0.20f - 0.55f) * d;
                            b = 0.66f + (0.38f - 0.66f) * d;
                            if (cover[il] != Cover.Water || cover[ir] != Cover.Water || cover[iu] != Cover.Water || cover[id] != Cover.Water)
                                k = 1.25f;
                            break;
                        }
                        case Cover.Ground:
                        {
                            float t = (h - lo) / range;
                            HeightColor(t, climate, out r, out g, out b);
                            if (snow > 0.05f)
                            {
                                float sn = snow * 0.85f;
                                r += (0.92f - r) * sn; g += (0.93f - g) * sn; b += (0.96f - b) * sn;
                            }

                            // Hill shading, light from the top-left (north-west): ground that rises
                            // toward the east or the south faces the light and is brighter.
                            float dx = (heights[ir] - heights[il]) / (2f * step);   // + = rises to the east.
                            float dy = (heights[id] - heights[iu]) / (2f * step);   // + = rises to the south.
                            k = Math.Max(0.55f, Math.Min(1.35f, 1f + (dx + dy) * 0.6f));

                            // Contour line every 5 meters.
                            if (Math.Floor(h / 5f) != Math.Floor(heights[ir] / 5f) || Math.Floor(h / 5f) != Math.Floor(heights[id] / 5f))
                                k *= 0.85f;
                            break;
                        }
                        default:
                        {
                            CoverColor(cover[i], objectHeight[i], out r, out g, out b);
                            // A dark rim around each object makes its outline easy to read.
                            if (cover[il] != cover[i] || cover[ir] != cover[i] || cover[iu] != cover[i] || cover[id] != cover[i])
                                k = 0.55f;
                            break;
                        }
                    }

                    if (darkenOutside)
                    {
                        WorldAt(px, py, step, out float x, out float y);
                        if (!mission.IsPositionInsideBoundaries(new Vec2(x, y))) k *= 0.45f;
                    }

                    rgba[i * 4 + 0] = ToByte(r * k);
                    rgba[i * 4 + 1] = ToByte(g * k);
                    rgba[i * 4 + 2] = ToByte(b * k);
                    rgba[i * 4 + 3] = 255;
                }
            }

            Log("colors done");
            if (showObjects) PaintTrees(scene, rgba, n, step);
            Log("map picture finished");
            return rgba;
        }

        private static bool IsNaval(Mission mission)
        {
            try
            {
                string name = (mission.SceneName ?? "").ToLowerInvariant();
                if (name.Contains("naval") || name.Contains("sea") || name.Contains("ocean") || name.Contains("ship")) return true;
                foreach (MissionObject o in mission.ActiveMissionObjects)
                    if (o.GetType().Name == "MissionShip") return true;
            }
            catch { }
            return false;
        }

        // Writes a line to the game's own log (rgl_log_*.txt in ProgramData). If the game ever
        // crashes while building the map, the last line tells us which step it was.
        public static void Log(string message) => Debug.Print("[BattleOverviewMap] " + message);

        private static void WorldAt(int px, int py, float step, out float x, out float y)
        {
            x = MapData.WorldMinX + (px + 0.5f) * step;
            y = MapData.WorldMinY + MapData.WorldSize - (py + 0.5f) * step;   // Top row = north.
        }

        // ---------- What kind of object is it? ----------

        private static readonly string[] WallWords = { "wall", "tower", "gate", "castle", "fort", "battlement", "rampart", "palisade", "keep", "barrier", "siege" };
        private static readonly string[] RockWords = { "rock", "cliff", "boulder", "stone", "mountain", "cave", "crag" };
        private static readonly string[] BuildingWords = { "house", "building", "roof", "hut", "barn", "shack", "tent", "village", "town", "home", "stall", "shop", "temple", "church", "mosque", "inn", "tavern", "mill", "workshop", "stable", "shed" };

        private static Cover Classify(WeakGameEntity entity, float height, Dictionary<UIntPtr, Cover> cache)
        {
            UIntPtr key = entity.Pointer;
            if (cache.TryGetValue(key, out Cover known)) return known;

            // Look at the object's own name and its parents' names (a wall piece may sit
            // inside a "castle" group), and pick the first kind we recognise.
            Cover kind = Cover.Other;
            WeakGameEntity e = entity;
            for (int depth = 0; depth < 6 && e.IsValid && kind == Cover.Other; depth++)
            {
                string name = (e.Name ?? "").ToLowerInvariant();
                if (Contains(name, WallWords) && !name.Contains("house")) kind = Cover.Wall;
                else if (Contains(name, BuildingWords)) kind = Cover.Building;
                else if (Contains(name, RockWords)) kind = Cover.Rock;
                e = e.Parent;
            }
            // Unknown but big: most likely a building.
            if (kind == Cover.Other && height > 3.5f) kind = Cover.Building;

            cache[key] = kind;
            return kind;
        }

        private static bool Contains(string name, string[] words)
        {
            foreach (string w in words) if (name.Contains(w)) return true;
            return false;
        }

        private static void CoverColor(Cover kind, float height, out float r, out float g, out float b)
        {
            float lift = Math.Min(height / 12f, 1f);   // Taller = a little lighter.
            switch (kind)
            {
                case Cover.Building:   // Warm clay/roof-tile color.
                    r = 0.62f + 0.15f * lift; g = 0.40f + 0.10f * lift; b = 0.30f + 0.06f * lift; break;
                case Cover.Wall:       // Pale cut stone.
                    r = 0.74f + 0.10f * lift; g = 0.72f + 0.10f * lift; b = 0.66f + 0.10f * lift; break;
                case Cover.Rock:       // Dark grey-brown.
                    r = 0.36f + 0.10f * lift; g = 0.33f + 0.09f * lift; b = 0.30f + 0.08f * lift; break;
                default:               // Fences, carts, crates... neutral grey.
                    r = 0.50f; g = 0.48f; b = 0.45f; break;
            }
        }

        // ---------- Trees ----------

        // We look through the scene's objects for ones named like trees and paint a dark
        // green round treetop the size of the tree.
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
                        float k = d > 0.75f ? 0.7f : 1f;   // Darker rim keeps neighbouring trees apart.
                        Blend(rgba, (py * n + px) * 4, 0.12f * k, 0.30f * k, 0.12f * k, 0.85f);
                    }
            }
        }

        private static void Blend(byte[] rgba, int i, float r, float g, float b, float a)
        {
            rgba[i] = ToByte(rgba[i] / 255f * (1f - a) + r * a);
            rgba[i + 1] = ToByte(rgba[i + 1] / 255f * (1f - a) + g * a);
            rgba[i + 2] = ToByte(rgba[i + 2] / 255f * (1f - a) + b * a);
        }

        // ---------- Helpers ----------

        // Asks the game for the water surface height at a point. Scenes without water may give
        // odd values or refuse, so anything strange counts as "no water".
        private static float SafeWaterLevel(Scene scene, float x, float y, bool naval)
        {
            try
            {
                // Land maps: also check lakes/rivers placed as objects. Sea maps: plain query.
                float level = scene.GetWaterLevelAtPosition(new Vec2(x, y), false, !naval);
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

        private enum Climate { Temperate, Desert, Snow, Steppe }

        // Guess the climate. Each scene object whose name hints at a region votes ("desert_rock",
        // "aserai_house", "snow_pine", "steppe_grass"...), and the scene's own name counts a lot.
        private static Climate ClimateOf(Mission mission)
        {
            // Best clue: the scene file lists its ground layers ("grass", "dry_dirt", "sand"...).
            Climate? fromFile = ClimateFromSceneFile(mission.SceneName);
            if (fromFile.HasValue) return fromFile.Value;

            int desert = 0, snow = 0, steppe = 0, other = 0;
            try
            {
                string scene = (mission.SceneName ?? "").ToLowerInvariant();
                Vote(scene, 200, ref desert, ref snow, ref steppe, ref other);
                var entities = new List<GameEntity>();
                mission.Scene.GetEntities(ref entities);
                foreach (GameEntity e in entities)
                    Vote((e.Name ?? "").ToLowerInvariant(), 1, ref desert, ref snow, ref steppe, ref other);
            }
            catch { }
            Log("climate votes: desert " + desert + ", snow " + snow + ", steppe " + steppe + ", other regions " + other);
            int best = Math.Max(desert, Math.Max(snow, steppe));
            if (best < 2 || best < other) return Climate.Temperate;
            if (best == desert) return Climate.Desert;
            if (best == snow) return Climate.Snow;
            return Climate.Steppe;
        }

        // Reads Modules/<module>/SceneObj/<scene>/scene.xscene (a plain text file that ships with
        // the game) and looks at the names of its ground layers.
        private static Climate? ClimateFromSceneFile(string sceneName)
        {
            try
            {
                if (string.IsNullOrEmpty(sceneName)) return null;
                string modules = System.IO.Path.Combine(BasePath.Name, "Modules");
                string file = null;
                foreach (string module in System.IO.Directory.GetDirectories(modules))
                {
                    string candidate = System.IO.Path.Combine(module, "SceneObj", sceneName, "scene.xscene");
                    if (System.IO.File.Exists(candidate)) { file = candidate; break; }
                }
                if (file == null) { Log("scene file not found for " + sceneName); return null; }

                string text = System.IO.File.ReadAllText(file);
                bool grass = false, sand = false, snow = false, steppe = false;
                var layer = new System.Text.RegularExpressions.Regex(
                    "<layer name=\"([^\"]*)\">\\s*<summer ([^>]*)>");
                foreach (System.Text.RegularExpressions.Match m in layer.Matches(text))
                {
                    string attrs = m.Groups[2].Value;
                    if (attrs.Contains("is_flora_layer=\"true\"")) continue;
                    var mat = System.Text.RegularExpressions.Regex.Match(attrs, "physics_material=\"([^\"]*)\"");
                    string words = (m.Groups[1].Value + " " + (mat.Success ? mat.Groups[1].Value : "")).ToLowerInvariant();
                    if (words.Contains("grass") || words.Contains("moss") || words.Contains("forest")) grass = true;
                    if (words.Contains("sand") || words.Contains("desert") || words.Contains("dune")) sand = true;
                    if (words.Contains("steppe")) steppe = true;
                    if (words.Contains("snow") && !words.Contains("print")) snow = true;   // "snow_print" = seasonal footprints.
                }
                string flora = text.ToLowerInvariant();
                bool desertPlants = flora.Contains("plant_desert") || flora.Contains("desert_");
                Log("scene layers: grass " + grass + ", sand " + sand + ", snow " + snow + ", steppe " + steppe + ", desert plants " + desertPlants);

                if (snow && !grass) return Climate.Snow;
                if (steppe) return Climate.Steppe;
                if (!grass && (sand || desertPlants)) return Climate.Desert;
                if (grass) return Climate.Temperate;
                return null;
            }
            catch (Exception e)
            {
                Log("could not read scene file: " + e.Message);
                return null;
            }
        }

        private static void Vote(string name, int weight, ref int desert, ref int snow, ref int steppe, ref int other)
        {
            if (name.Length == 0) return;
            if (name.Contains("desert") || name.Contains("aserai") || name.Contains("dune") || name.Contains("sand") || name.Contains("palm")) desert += weight;
            else if (name.Contains("snow") || name.Contains("winter") || name.Contains("frozen") || name.Contains("tundra")) snow += weight;
            else if (name.Contains("steppe") || name.Contains("khuzait") || name.Contains("yurt")) steppe += weight;
            else if (name.Contains("battania") || name.Contains("vlandia") || name.Contains("empire") || name.Contains("sturgia") || name.Contains("forest")) other += weight;
        }

        private static void HeightColor(float t, Climate climate, out float r, out float g, out float b)
        {
            HeightColor(t, out r, out g, out b);
            float lift = 0.9f + 0.2f * t;
            switch (climate)
            {
                case Climate.Desert: r = 0.83f * lift; g = 0.72f * lift; b = 0.50f * lift; break;
                case Climate.Snow:   r = 0.90f * lift; g = 0.91f * lift; b = 0.94f * lift; break;
                case Climate.Steppe: r = (r + 0.62f) / 2f; g = (g + 0.60f) / 2f; b = (b + 0.38f) / 2f; break;
            }
        }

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

        // ---------- Map shape ----------

        // How solid the map is at (u, v) for the chosen shape: 0 = Square, 1 = Circle,
        // 2 = Faded circle, 3 = Faded square. 1 = fully drawn, 0 = cut away.
        public static float ShapeAlpha(int shape, float u, float v)
        {
            float dx = u - 0.5f, dy = v - 0.5f;
            switch (shape)
            {
                case 1: return Clamp01((0.5f - (float)Math.Sqrt(dx * dx + dy * dy)) * 160f);          // Crisp circle edge.
                case 2: return Smooth(Clamp01((0.5f - (float)Math.Sqrt(dx * dx + dy * dy)) / 0.22f)); // Soft wide fade.
                case 3: return Smooth(Clamp01((0.5f - Math.Max(Math.Abs(dx), Math.Abs(dy))) / 0.15f));
                default: return 1f;
            }
        }

        private static float Clamp01(float v) => Math.Max(0f, Math.Min(1f, v));
        private static float Smooth(float t) => t * t * (3f - 2f * t);

        // Makes the texture the map actually shows: the terrain picture (or a plain dark
        // background) with see-through edges cut in the chosen shape.
        public static Texture MakeDisplayTexture(byte[] terrain, int shape)
        {
            int n = Resolution;
            var rgba = new byte[n * n * 4];
            for (int py = 0; py < n; py++)
                for (int px = 0; px < n; px++)
                {
                    int i = (py * n + px) * 4;
                    if (terrain != null)
                    {
                        rgba[i] = terrain[i]; rgba[i + 1] = terrain[i + 1]; rgba[i + 2] = terrain[i + 2];
                    }
                    else
                    {
                        rgba[i] = 41; rgba[i + 1] = 43; rgba[i + 2] = 38;
                    }
                    rgba[i + 3] = ToByte(ShapeAlpha(shape, (px + 0.5f) / n, (py + 0.5f) / n));
                }
            return CreateTexture("battle_overview_map_view", rgba, n, n);
        }
    }
}

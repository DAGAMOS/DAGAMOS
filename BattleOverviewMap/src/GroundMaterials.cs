using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;

namespace BattleOverviewMap
{
    // Finds out what the ground is made of (sand, snow, grass, dirt, stone...) so the map can
    // use the real ground colors.
    //
    // The game's terrain is split into square "nodes". For each node it can give us, per grid
    // point, which terrain "layer" is painted there, and each layer has a physics material
    // (the same thing that decides footstep sounds) with a name like "sand" or "snow".
    internal class GroundMaterials
    {
        private readonly Scene _scene;
        private readonly bool _ok;
        private readonly int _nodesX, _nodesY, _layerCount;
        private readonly float _nodeSize;
        private readonly Dictionary<int, short[]> _nodeData = new Dictionary<int, short[]>();
        private readonly Dictionary<int, int> _nodeVertexCount = new Dictionary<int, int>();
        private readonly Dictionary<int, Kind> _layerKinds = new Dictionary<int, Kind>();
        private bool _xFastest = true;   // How the grid points are ordered in the game's list.

        public enum Kind : byte { Unknown, Grass, Sand, Snow, Dirt, Stone }

        public GroundMaterials(Scene scene)
        {
            _scene = scene;
            try
            {
                if (!scene.ContainsTerrain) return;
                scene.GetTerrainData(out Vec2i nodes, out _nodeSize, out _layerCount, out int _);
                _nodesX = nodes.X; _nodesY = nodes.Y;
                _ok = _nodesX > 0 && _nodesY > 0 && _nodeSize > 0f;
                if (_ok) DetectOrder();
            }
            catch { _ok = false; }
        }

        public bool Available => _ok;

        public Kind At(float x, float y)
        {
            if (!_ok) return Kind.Unknown;
            try
            {
                int nx = (int)Math.Floor(x / _nodeSize), ny = (int)Math.Floor(y / _nodeSize);
                if (nx < 0 || ny < 0 || nx >= _nodesX || ny >= _nodesY) return Kind.Unknown;
                short[] data = NodeData(nx, ny, out int count);
                if (data == null || count < 2) return Kind.Unknown;
                float quad = _nodeSize / (count - 1);
                int vx = Math.Min(count - 1, Math.Max(0, (int)Math.Round((x - nx * _nodeSize) / quad)));
                int vy = Math.Min(count - 1, Math.Max(0, (int)Math.Round((y - ny * _nodeSize) / quad)));
                int index = _xFastest ? vy * count + vx : vx * count + vy;
                if (index < 0 || index >= data.Length) return Kind.Unknown;
                return KindOfLayer(data[index]);
            }
            catch { return Kind.Unknown; }
        }

        private short[] NodeData(int nx, int ny, out int count)
        {
            int key = ny * _nodesX + nx;
            if (!_nodeData.TryGetValue(key, out short[] data))
            {
                _scene.GetTerrainNodeData(nx, ny, out count, out float _, out float _, out float _);
                data = _scene.GetTerrainPhysicsMaterialIndexData(nx, ny);
                _nodeData[key] = data;
                _nodeVertexCount[key] = count;
            }
            count = _nodeVertexCount[key];
            return data;
        }

        // The game's list could go row by row or column by column. We check with the height list
        // (same layout): whichever order matches the real ground heights better is the right one.
        private void DetectOrder()
        {
            int nx = _nodesX / 2, ny = _nodesY / 2;
            _scene.GetTerrainNodeData(nx, ny, out int count, out float _, out float _, out float _);
            float[] heights = _scene.GetTerrainHeightData(nx, ny);
            if (heights == null || count < 2 || heights.Length < count * count) return;
            float quad = _nodeSize / (count - 1);
            double errRows = 0, errCols = 0;
            for (int s = 1; s < count; s += Math.Max(1, count / 8))
                for (int t = 1; t < count; t += Math.Max(1, count / 8))
                {
                    float real = _scene.GetTerrainHeight(new Vec2(nx * _nodeSize + s * quad, ny * _nodeSize + t * quad), false);
                    errRows += Math.Abs(heights[t * count + s] - real);
                    errCols += Math.Abs(heights[s * count + t] - real);
                }
            _xFastest = errRows <= errCols;
        }

        private Kind KindOfLayer(int value)
        {
            if (_layerKinds.TryGetValue(value, out Kind known)) return known;
            string name = null;
            try
            {
                // The number is a terrain layer; if it's out of range, treat it as a material index.
                if (value >= 0 && value < _layerCount) name = _scene.GetTerrainPhysicsMaterialAtLayer(value).Name;
                else if (value >= 0 && value < PhysicsMaterial.GetMaterialCount()) name = PhysicsMaterial.GetNameAtIndex(value);
            }
            catch { }
            Kind kind = FromName(name);
            _layerKinds[value] = kind;
            return kind;
        }

        public static Kind FromName(string name)
        {
            if (string.IsNullOrEmpty(name)) return Kind.Unknown;
            name = name.ToLowerInvariant();
            if (name.Contains("snow") || name.Contains("ice")) return Kind.Snow;
            if (name.Contains("sand") || name.Contains("desert") || name.Contains("dune")) return Kind.Sand;
            if (name.Contains("grass") || name.Contains("moss") || name.Contains("forest") || name.Contains("leaf")) return Kind.Grass;
            if (name.Contains("stone") || name.Contains("rock") || name.Contains("gravel") || name.Contains("cliff") || name.Contains("cobble")) return Kind.Stone;
            if (name.Contains("dirt") || name.Contains("mud") || name.Contains("soil") || name.Contains("earth") || name.Contains("road")) return Kind.Dirt;
            return Kind.Unknown;
        }

        // A typical color for each kind of ground.
        public static bool ColorOf(Kind kind, out float r, out float g, out float b)
        {
            switch (kind)
            {
                case Kind.Grass: r = 0.38f; g = 0.52f; b = 0.27f; return true;
                case Kind.Sand:  r = 0.83f; g = 0.72f; b = 0.50f; return true;
                case Kind.Snow:  r = 0.92f; g = 0.93f; b = 0.96f; return true;
                case Kind.Dirt:  r = 0.55f; g = 0.45f; b = 0.32f; return true;
                case Kind.Stone: r = 0.56f; g = 0.54f; b = 0.50f; return true;
                default: r = g = b = 0f; return false;
            }
        }
    }
}

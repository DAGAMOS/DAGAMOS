using System.Collections.Generic;
using TaleWorlds.Library;

namespace BattleOverviewMap
{
    // One soldier (or the player) as the map should draw it.
    internal struct MapDot
    {
        public float U, V;          // Position on the map: 0..1 from left, 0..1 from top.
        public Color Color;
        public float SizeScale;     // 1 = normal soldier, bigger for riders and heroes.
    }

    // The shared "whiteboard" between the battle (BattleMapView fills it every frame)
    // and the drawing code (BattleMapWidget reads it every frame).
    internal static class MapData
    {
        public static bool Visible;

        // The square patch of the world the map shows, in game meters.
        public static float WorldMinX, WorldMinY, WorldSize = 1f;

        public static readonly List<MapDot> Dots = new List<MapDot>(2048);

        // You: where you are and which way you're looking.
        public static bool HasPlayer;
        public static float PlayerU, PlayerV, PlayerAngleDegrees;

        // The camera's position (useful when you're dead or in the order view).
        public static bool HasCamera;
        public static float CameraU, CameraV;

        public static TaleWorlds.Engine.Texture TerrainTexture;

        public static bool ToMap(float x, float y, out float u, out float v)
        {
            u = (x - WorldMinX) / WorldSize;
            v = 1f - (y - WorldMinY) / WorldSize;   // World north (+Y) is the top of the map.
            return u >= 0f && u <= 1f && v >= 0f && v <= 1f;
        }

        public static void Clear()
        {
            Visible = false;
            Dots.Clear();
            HasPlayer = false;
            HasCamera = false;
            if (TerrainTexture != null)
            {
                TerrainTexture.ReleaseAfterNumberOfFrames(3);
                TerrainTexture = null;
            }
        }
    }
}

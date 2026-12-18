using System.Collections.Generic;
using TaleWorlds.Library;

namespace BattleOverviewMap
{
    // Which little picture a soldier gets on the map.
    internal enum UnitShape
    {
        Infantry,   // round dot
        Ranged,     // triangle (archers, crossbowmen, javelin throwers on foot)
        Cavalry,    // diamond (anyone on a horse or camel)
    }

    // One soldier as the map should draw it.
    internal struct MapDot
    {
        public float U, V;          // Position on the map: 0..1 from left, 0..1 from top.
        public Color Color;
        public float SizeScale;     // 1 = normal soldier, bigger for heroes.
        public UnitShape Shape;
    }

    // A soldier who just fell: their symbol grows a little and fades out at that spot.
    internal struct Casualty
    {
        public float U, V;
        public Color Color;
        public UnitShape Shape;
        public float Age;           // Seconds since they fell.
    }

    internal enum ObjectKind { SiegeWeapon, Ship }

    // A siege weapon (catapult, ballista, ram, siege tower...) or a ship.
    internal struct MapObject
    {
        public ObjectKind Kind;
        public float U, V;
        public Color Color;
        public float AngleDegrees;      // Which way it faces (ships).
        public float LengthM, WidthM;   // Real size in meters (ships).
        public bool Faded;              // Sinking ships / broken machines are drawn faded.
    }

    // The shared "whiteboard" between the battle (BattleMapView fills it every frame)
    // and the drawing code (BattleMapWidget reads it every frame).
    internal static class MapData
    {
        public static bool Visible;

        // The square patch of the world the map shows, in game meters.
        public static float WorldMinX, WorldMinY, WorldSize = 1f;

        public static readonly List<MapDot> Dots = new List<MapDot>(2048);
        public static readonly List<MapObject> Objects = new List<MapObject>(64);
        public static readonly List<Casualty> Casualties = new List<Casualty>(256);
        public const float CasualtyFadeSeconds = 1.2f;

        // You: where you are and which way you're looking.
        public static bool HasPlayer;
        public static float PlayerU, PlayerV, PlayerAngleDegrees;

        // The camera's position (useful when you're dead or in the order view).
        public static bool HasCamera;
        public static float CameraU, CameraV;

        // The terrain picture as raw pixels (built once per battle), and the texture made from
        // it in the current map shape (remade when you change the shape or terrain setting).
        public static byte[] TerrainPixels;
        public static TaleWorlds.Engine.Texture DisplayTexture;
        public static int DisplayKey = -1;
        // The same map without the round/faded edge, for the zoomed-in "follow me" view
        // (that view cuts its own edge, since it only shows part of the map).
        public static TaleWorlds.Engine.Texture FlatTexture;

        // True while the big map (the second key) is open.
        public static bool BigMap;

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
            Objects.Clear();
            Casualties.Clear();
            HasPlayer = false;
            HasCamera = false;
            BigMap = false;
            TerrainPixels = null;
            DisplayKey = -1;
            if (DisplayTexture != null)
            {
                DisplayTexture.ReleaseAfterNumberOfFrames(3);
                DisplayTexture = null;
            }
            if (FlatTexture != null)
            {
                FlatTexture.ReleaseAfterNumberOfFrames(3);
                FlatTexture = null;
            }
        }
    }
}

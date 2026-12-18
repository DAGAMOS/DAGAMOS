using System;
using TaleWorlds.Engine;

namespace BattleOverviewMap
{
    // Small white pictures we tint with any color when drawing: a square (for the frame),
    // a round dot (infantry), a triangle (ranged), a diamond (cavalry), a boat hull (ships),
    // a square frame (siege weapons) and an arrow (you, pointing where you look).
    // They're drawn by code once and kept for the whole game session.
    internal static class Shapes
    {
        public static Texture Square, Dot, Arrow, Ring, Diamond, Triangle, Hull, Siege;

        public static void EnsureCreated()
        {
            if (Square == null) Square = Make("bom_square", 4, (x, y) => 1f);
            if (Dot == null) Dot = Make("bom_dot", 32, (x, y) => Disc(x, y, 0.92f));
            if (Ring == null) Ring = Make("bom_ring", 64, (x, y) =>
                Math.Min(Disc(x, y, 0.96f), 1f - Disc(x, y, 0.80f)));
            if (Arrow == null) Arrow = Make("bom_arrow", 64, ArrowShape);
            if (Diamond == null) Diamond = Make("bom_diamond", 32, (x, y) => Soft(0.95f - (Math.Abs(x) + Math.Abs(y)), 32));
            if (Triangle == null) Triangle = Make("bom_triangle", 32, TriangleShape);
            if (Hull == null) Hull = Make("bom_hull", 64, HullShape);
            if (Siege == null) Siege = Make("bom_siege", 32, (x, y) =>
            {
                float m = Math.Max(Math.Abs(x), Math.Abs(y));
                float frame = Math.Min(Soft(0.92f - m, 32), Soft(m - 0.55f, 32));
                return Math.Max(frame, Disc(x, y, 0.3f));   // A square frame with a dot inside.
            });
        }

        // x, y go from -1 to 1 across the picture. Returns how solid the pixel is (0..1).
        private static float Disc(float x, float y, float radius)
        {
            float d = (float)Math.Sqrt(x * x + y * y);
            float edge = 2f / 32f;   // A little soft edge so dots look round, not jagged.
            return Math.Max(0f, Math.Min(1f, (radius - d) / edge + 0.5f));
        }

        // Turns "how far inside the edge" into a soft 0..1 edge, so shapes aren't jagged.
        private static float Soft(float inside, int size) => Math.Max(0f, Math.Min(1f, inside * size / 2f + 0.5f));

        // A solid triangle pointing up, for ranged soldiers.
        private static float TriangleShape(float x, float y)
        {
            float t = (y + 0.9f) / 1.7f;                 // 0 at the tip, 1 at the base.
            if (t < 0f || t > 1f) return 0f;
            return Soft(0.95f * t - Math.Abs(x), 32);
        }

        // A boat seen from above: pointed bow at the top, rounded stern at the bottom.
        // It's drawn stretched to the ship's real length and width.
        private static float HullShape(float x, float y)
        {
            float half;
            if (y < -0.2f) half = 0.95f * (float)Math.Sqrt(Math.Max(0f, (y + 1f) / 0.8f));   // Bow.
            else if (y > 0.75f) half = 0.95f * (float)Math.Sqrt(Math.Max(0f, 1f - ((y - 0.75f) / 0.25f) * ((y - 0.75f) / 0.25f)));  // Stern.
            else half = 0.95f;
            return Soft(half - Math.Abs(x), 64);
        }

        // A triangle pointing up (towards the top of the picture).
        private static float ArrowShape(float x, float y)
        {
            // Tip at (0,-0.95), back corners at (+-0.7, 0.8), notch at (0, 0.45).
            if (y < -0.95f || y > 0.8f) return 0f;
            float t = (y + 0.95f) / 1.75f;              // 0 at the tip, 1 at the back.
            float halfWidth = 0.7f * t;
            if (Math.Abs(x) > halfWidth) return 0f;
            float notchY = 0.45f + (0.8f - 0.45f) * (Math.Abs(x) / 0.7f);
            return y > notchY ? 0f : 1f;
        }

        // A white square whose see-through edge matches the chosen map shape (circle,
        // faded circle...). The zoomed-in map uses it to cut its picture into that shape.
        private static readonly Texture[] _masks = new Texture[8];
        public static Texture MaskFor(int shape)
        {
            if (shape <= 0 || shape >= _masks.Length) return null;
            if (_masks[shape] == null)
            {
                const int n = 128;
                var rgba = new byte[n * n * 4];
                for (int py = 0; py < n; py++)
                    for (int px = 0; px < n; px++)
                    {
                        int i = (py * n + px) * 4;
                        rgba[i] = rgba[i + 1] = rgba[i + 2] = 255;
                        float a = TerrainBuilder.ShapeAlpha(shape, (px + 0.5f) / n, (py + 0.5f) / n);
                        rgba[i + 3] = (byte)(Math.Max(0f, Math.Min(1f, a)) * 255f);
                    }
                _masks[shape] = TerrainBuilder.CreateTexture("bom_mask" + shape, rgba, n, n);
            }
            return _masks[shape];
        }

        private static Texture Make(string name, int size, Func<float, float, float> alpha)
        {
            var rgba = new byte[size * size * 4];
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    float x = (px + 0.5f) / size * 2f - 1f, y = (py + 0.5f) / size * 2f - 1f;
                    int i = (py * size + px) * 4;
                    rgba[i] = rgba[i + 1] = rgba[i + 2] = 255;
                    rgba[i + 3] = (byte)(Math.Max(0f, Math.Min(1f, alpha(x, y))) * 255f);
                }
            return TerrainBuilder.CreateTexture(name, rgba, size, size);
        }
    }
}

using System;
using TaleWorlds.Engine;

namespace BattleOverviewMap
{
    // Small white pictures we tint with any color when drawing: a square (for the frame),
    // a soft round dot (soldiers) and an arrow (you, pointing where you look).
    // They're drawn by code once and kept for the whole game session.
    internal static class Shapes
    {
        public static Texture Square, Dot, Arrow, Ring;

        public static void EnsureCreated()
        {
            if (Square == null) Square = Make("bom_square", 4, (x, y) => 1f);
            if (Dot == null) Dot = Make("bom_dot", 32, (x, y) => Disc(x, y, 0.92f));
            if (Ring == null) Ring = Make("bom_ring", 64, (x, y) =>
                Math.Min(Disc(x, y, 0.96f), 1f - Disc(x, y, 0.80f)));
            if (Arrow == null) Arrow = Make("bom_arrow", 64, ArrowShape);
        }

        // x, y go from -1 to 1 across the picture. Returns how solid the pixel is (0..1).
        private static float Disc(float x, float y, float radius)
        {
            float d = (float)Math.Sqrt(x * x + y * y);
            float edge = 2f / 32f;   // A little soft edge so dots look round, not jagged.
            return Math.Max(0f, Math.Min(1f, (radius - d) / edge + 0.5f));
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

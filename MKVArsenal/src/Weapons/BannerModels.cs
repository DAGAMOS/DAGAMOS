using System;

namespace MKVArsenal.Weapons
{
    // The MK-IV standard: a steel holder with a cloth that shows your clan's logo. Like the game's own banners it stands along Z with its foot at 0,
    // is as wide as X, and its front faces Y. The hand goes around the knurled grip, at GripZ.
    public static class BannerModels
    {
        public const float GripZ = 0.945f;

        private const float ClampZ = 2.30f, BarZ = 3.95f, BarHalf = 0.83f, Pole = 0.026f;
        private static readonly float[] Rings = { -0.587f, -0.267f, 0.267f, 0.587f }; // where the cloth hangs

        private const uint Steel = 0xFF84866C, Grip = 0xFF9A9C80;
        public const uint Shade = 0xFF45443B;
        private const uint Olive = 0xFF5D6340, Yellow = 0xFFC39A35, Cord = 0xFF4C4D44;

        public const int LogoPart = 6; // where Logo() is in the list below. MeshPatches puts the clan's logo on it.

        public static Shape[] Standard()
        {
            var parts = new[] { Holder(), Dull(), Finial(), Cloth(), Straps(), Badge(), Logo() };
            // Everything below is drawn with the front toward -Y, where X runs to the right as in the picture. Turn it around here.
            foreach (Shape part in parts)
            {
                for (int i = 0; i < part.Corners.Count; i++)
                {
                    Shape.Corner c = part.Corners[i];
                    (c.X, c.Y, c.NX, c.NY) = (-c.X, -c.Y, -c.NX, -c.NY);
                    part.Corners[i] = c;
                }
            }
            return parts;
        }

        private static Shape Holder()
        {
            var s = new Shape { Color = Steel };
            // The socket pin, its collar, and the shaft in two lengths that slide into each other.
            s.Lathe(16, 0, 0, 0, 0.015f, 0.055f, 0.021f, 0.06f, 0.0235f, 0.204f, 0.0235f, 0.204f, 0.034f, 0.210f, 0.037f, 0.334f, 0.037f, 0.340f, 0.034f,
                0.340f, Pole, ClampZ, Pole, ClampZ, Pole - 0.003f, BarZ - 0.10f, Pole - 0.003f);
            // The collar clamp: two bands with a gap, and a lug with a bolt at the side.
            foreach (float z in new[] { ClampZ - 0.062f, ClampZ + 0.006f })
            {
                s.Lathe(16, z, Pole - 0.004f, z, 0.034f, z + 0.004f, 0.037f, z + 0.052f, 0.037f, z + 0.056f, 0.034f, z + 0.056f, Pole - 0.004f);
                s.At(-0.050f, 0, z, 0, 0, 1, 0, 1, 0);
                s.Loft(0f, 0.026f, 0.022f, 0.008f, 0.056f, 0.026f, 0.022f, 0.008f);
                s.Home();
            }
            // The crossbar with a hex nut and a cap on each end.
            s.At(-BarHalf, 0, BarZ, 1, 0, 0, 0, 0, 1);
            s.Tube(0, 2 * BarHalf, 0.024f, 16);
            foreach (float x in new[] { 0.035f, 2 * BarHalf - 0.100f })
            {
                s.Lathe(6, x, 0.024f, x, 0.040f, x + 0.006f, 0.044f, x + 0.059f, 0.044f, x + 0.065f, 0.040f, x + 0.065f, 0.024f);
            }
            s.Home();
            // The cross-shaped joint and its bolts.
            s.At(0, 0, BarZ, 0, 0, 1, 0, 1, 0);
            s.Loft(-0.155f, 0.030f, 0.030f, 0.010f, -0.148f, 0.036f, 0.036f, 0.012f, 0.093f, 0.036f, 0.036f, 0.012f, 0.100f, 0.030f, 0.030f, 0.010f);
            s.At(0, 0, BarZ, 1, 0, 0, 0, 0, 1);
            s.Loft(-0.120f, 0.029f, 0.029f, 0.010f, -0.113f, 0.035f, 0.035f, 0.012f, 0.113f, 0.035f, 0.035f, 0.012f, 0.120f, 0.029f, 0.029f, 0.010f);
            foreach (int side in new[] { 1, -1 })
            {
                foreach (var (x, z) in new[] { (-0.085f, 0f), (0.085f, 0f), (0f, -0.108f) })
                {
                    s.At(x, side * 0.034f, BarZ + z, 0, side, 0, 0, 0, 1);
                    s.Lathe(8, 0, 0.011f, 0.007f, 0.011f, 0.011f, 0.006f, 0.011f, 0);
                }
            }
            // A collar for each ring, with an ear the ring hangs in.
            foreach (float x in Rings)
            {
                s.At(x - 0.042f, 0, BarZ, 1, 0, 0, 0, 0, 1);
                s.Lathe(16, 0, 0.022f, 0, 0.030f, 0.005f, 0.033f, 0.079f, 0.033f, 0.084f, 0.030f, 0.084f, 0.022f);
                s.Home();
                s.At(x, 0, BarZ, 0, 0, 1, 0, 1, 0);
                s.Loft(-0.062f, 0.020f, 0.010f, 0.006f, -0.050f, 0.030f, 0.012f, 0.004f, -0.025f, 0.034f, 0.014f, 0.004f);
                // The long ring itself. In its own directions Y runs along the crossbar.
                s.At(x, 0, BarZ - 0.096f, 0, 0, 1, 1, 0, 0);
                const float w = 0.024f, h = 0.030f, t = 0.0065f;
                s.Sweep(8, 0, h + w, t, t, w * .72f, h + w * .7f, t, t, w, h, t, t, w, -h, t, t, w * .72f, -h - w * .7f, t, t, 0, -h - w, t, t,
                    -w * .72f, -h - w * .7f, t, t, -w, -h, t, t, -w, h, t, t, -w * .72f, h + w * .7f, t, t, 0, h + w, t, t);
                s.Home();
            }
            return s;
        }

        // The knurled grip and the clamp's bolt.
        private static Shape Dull()
        {
            var s = new Shape { Color = Grip, Rough = true };
            const int ribs = 26;
            const float from = GripZ - 0.150f, step = 0.300f / ribs;
            var profile = new float[(2 * ribs + 3) * 2];
            profile[0] = from; profile[1] = Pole - 0.002f;
            for (int i = 0; i <= 2 * ribs; i++)
            {
                profile[2 + 2 * i] = from + i * step / 2;
                profile[3 + 2 * i] = i % 2 == 0 ? 0.0285f : 0.0315f;
            }
            profile[profile.Length - 2] = GripZ + 0.150f; profile[profile.Length - 1] = Pole - 0.002f;
            s.Lathe(14, profile);
            s.At(-0.058f, -0.036f, ClampZ, 0, 1, 0, 0, 0, 1);
            s.Lathe(6, 0, 0, 0, 0.013f, 0.010f, 0.013f, 0.010f, 0.007f, 0.062f, 0.007f, 0.062f, 0.013f, 0.072f, 0.013f, 0.072f, 0);
            return s.Home();
        }

        // The gear with "04" and three feathers on each side. Measured from the picture, in pixels around the gear's middle.
        private static Shape Finial()
        {
            var s = new Shape { Color = Steel };
            const float px = 0.00145f, z0 = BarZ + 0.245f;
            s.At(0, 0, BarZ + 0.095f, 0, 0, 1, 0, 1, 0);
            s.Loft(0, 0.026f, 0.016f, 0.004f, 0.050f, 0.022f, 0.014f, 0.004f);
            s.At(0, 0, z0, 0, 1, 0, 0, 0, 1);
            const float half = 0.012f;
            s.Lathe(32, -half, 50 * px, -half, 70 * px, half, 70 * px, half, 50 * px, -half, 50 * px);
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI * i / 4;
                float x = (float)Math.Sin(a), z = (float)Math.Cos(a);
                s.At(x * 66 * px, 0, z0 + z * 66 * px, x, 0, z, 0, 1, 0);
                s.Loft(0, 19 * px, half, 0.001f, 26 * px, 13 * px, half * .9f, 0.001f);
            }
            void Line(float x0, float y0, float x1, float y1, float wide)
            {
                float dx = x1 - x0, dy = y0 - y1;
                s.At(x0 * px, 0, z0 - y0 * px, dx, 0, dy, 0, 1, 0);
                s.Box(-wide * px / 2, -0.006f, 0, wide * px / 2, 0.006f, (float)Math.Sqrt(dx * dx + dy * dy) * px);
            }
            // Read from the front (-Y), where X runs to the right.
            Line(-41, 18, -41, -18, 11); Line(-15, 18, -15, -18, 11);                                                  // 0
            Line(-41, -16, -33, -28, 11); Line(-15, -16, -23, -28, 11); Line(-34, -27, -22, -27, 11);
            Line(-41, 16, -33, 28, 11); Line(-15, 16, -23, 28, 11); Line(-34, 27, -22, 27, 11);
            Line(28, 46, 28, -30, 11); Line(28, -28, 4, 10, 10); Line(1, 11, 52, 11, 10);                              // 4
            foreach (int side in new[] { 1, -1 })
            {
                foreach (var (bx, by, tx, ty, w) in new[] { (58f, -22f, 128f, -66f, 11f), (62f, 2f, 117f, -28f, 10f), (58f, 24f, 104f, 4f, 9f) })
                {
                    float dx = side * (tx - bx), dy = by - ty, length = (float)Math.Sqrt(dx * dx + dy * dy) * px;
                    s.At(side * bx * px, 0, z0 - by * px, dx, 0, dy, 0, 1, 0);
                    s.Loft(0, w * px, 0.008f, 0.002f, length * .6f, w * .9f * px, 0.007f, 0.002f, length, 1.5f * px, 0.004f, 0.001f);
                }
            }
            return s.Home();
        }

        // ----- The cloth -----

        private const float HalfWidth = 0.640f, Top = BarZ - 0.215f, Px = HalfWidth / 175f; // the picture's cloth is 350 pixels wide

        // Columns, in pixels from the middle. The dark stripe is 82 to each side, and the little tears are at 112.
        private static readonly float[] Half = { 0, 20, 41, 62, 82, 94, 104, 112, 120, 134, 148, 162, 175 };

        // Rows, in pixels down from the top at the cloth's sides. The yellow stripes are 3 + 3 + 3 of these.
        private static readonly float[] Down = { 0, 18, 38, 62, 88, 115, 140, 165, 179, 193, 208, 222, 236, 250, 264, 278, 293, 307, 321, 335, 349, 363, 378, 400, 425, 450 };

        private static float ColumnX(int c) => c < Half.Length - 1 ? -Half[Half.Length - 1 - c] : Half[c - Half.Length + 1];

        // Like the picture, every row hangs lower toward the middle. It starts straight at the top.
        private static float RowY(float x, int r)
        {
            float side = Math.Abs(x), lower = Math.Min(1f, Down[r] / 165f), y = Down[r] + lower * 0.50f * (175 - side);
            if (r < Down.Length - 3)
            {
                return y;
            }
            // The ragged bottom: a point in the middle, and a torn slit on each side.
            float edge = 500 + 0.30f * (175 - side) + (Math.Abs(side - 112) < 1 ? (x < 0 ? -52 : -60) : 0) + 5 * (float)Math.Sin(x * 0.9f);
            float from = Down[Down.Length - 4] + 0.50f * (175 - side);
            return from + (edge - from) * (r - Down.Length + 4) / 3f;
        }

        private static float[] OnCloth(float x, float y)
        {
            // Folds fan out from the four straps and get deeper further down, like a real cloth.
            float down = y / 560f;
            float fold = 0.022f * (0.35f + down) * (float)Math.Sin(x * 0.052f + 0.6f) + 0.010f * down * (float)Math.Sin(x * 0.115f + y * 0.006f);
            float sag = 0;
            for (int i = 0; i + 1 < Rings.Length; i++)
            {
                float a = Rings[i] / Px, b = Rings[i + 1] / Px;
                if (x > a && x < b)
                {
                    sag = 10f * (float)Math.Sin(Math.PI * (x - a) / (b - a)) * Math.Max(0, 1 - y / 150f);
                }
            }
            return new[] { x * Px * (1 - 0.03f * down), -0.040f - 0.03f * down + fold, Top - (y + sag) * Px * 0.95f };
        }

        private static Shape Cloth()
        {
            var s = new Shape { Color = 0xFFFFFFFF, Cloth = true };
            int columns = Half.Length * 2 - 1;
            return s.Sheet(columns, Down.Length, 0.004f, (c, r) => OnCloth(ColumnX(c), RowY(ColumnX(c), r)), (c, r) =>
            {
                float middle = (ColumnX(c) + ColumnX(c + 1)) / 2;
                if (Math.Abs(middle) < 82)
                {
                    return Shade;
                }
                int stripe = r - 7;
                return stripe >= 0 && stripe < 15 && stripe % 6 < 3 ? Yellow : Olive;
            });
        }

        // ----- The badge: a six-sided steel frame with the clan's logo inside, on both sides of the cloth -----

        private const float BadgeY = 228, BadgeSize = 112; // where its middle is and how far its tips reach, in the picture's pixels

        // A point on the cloth, lifted toward you (side 1) or toward the pole behind it (side -1).
        private static float[] Above(float x, float y, int side, float lift)
        {
            float[] p = OnCloth(x, y);
            return new[] { p[0], p[1] - side * lift, p[2] };
        }

        private static Shape Logo()
        {
            var s = new Shape { Color = 0xFFFFFFFF, Cloth = true };
            const float size = BadgeSize - 4;
            const int columns = 15, rows = 17;
            // Across and down the six-sided shape, which stands on a tip.
            float Y(int r) => size * (2f * r / (rows - 1) - 1);
            float X(int c, int r) => (2f * c / (columns - 1) - 1) * 0.866f * Math.Max(0.5f, size * Math.Min(1f, 2 - 2 * Math.Abs(Y(r)) / size));
            foreach (int side in new[] { 1, -1 })
            {
                int from = s.Corners.Count;
                // From behind, columns run the other way, so the cloth's front and the logo are never mirrored.
                s.Sheet(columns, rows, 0.002f, (c, r) => Above(side * X(c, r), BadgeY + Y(r), side, 0.008f), (c, r) => 0xFFFFFFFF, back: false);
                for (int i = from; i < s.Corners.Count; i++)
                {
                    // The game paints the whole banner on a square picture, and the part you see in the banner editor is the
                    // middle third of it. Fit that third in the frame.
                    Shape.Corner k = s.Corners[i];
                    const float third = 1f / 3f / (1.25f * size * Px);
                    k.U = 0.5f + side * k.X * third;
                    k.V = 0.5f + (k.Z - OnCloth(0, BadgeY)[2]) * third;
                    s.Corners[i] = k;
                }
            }
            return s;
        }

        private static Shape Badge()
        {
            var s = new Shape { Color = Steel };
            const int steps = 6; // points along each of the six sides, so the frame follows the folds
            float[] size = { BadgeSize - 9, BadgeSize - 7, BadgeSize + 5, BadgeSize + 7 }, lift = { 0.006f, 0.016f, 0.016f, 0.002f };
            (float, float) Corner(int i, float reach) => (reach * (float)Math.Sin(Math.PI * i / 3), -reach * (float)Math.Cos(Math.PI * i / 3));
            foreach (int side in new[] { 1, -1 })
            {
                s.Home();
                s.Sheet(6 * steps + 1, size.Length, 0.001f, (c, r) =>
                {
                    int i = Math.Min(c / steps, 5), ring = size.Length - 1 - r;
                    float along = (c - i * steps) / (float)steps;
                    var (ax, ay) = Corner(i, size[ring]);
                    var (bx, by) = Corner(i + 1, size[ring]);
                    return Above(side * (ax + (bx - ax) * along), BadgeY + ay + (by - ay) * along, side, lift[ring]);
                }, (c, r) => 0xFFFFFFFF, back: false);
                for (int i = 0; i < 6; i++)
                {
                    var (x, y) = Corner(i, BadgeSize - 2);
                    float[] p = Above(x, BadgeY + y, side, 0.012f);
                    s.At(p[0], p[1], p[2], 0, -side, 0, 0, 0, 1);
                    s.Lathe(6, 0, 0.032f, 0.010f, 0.032f, 0.014f, 0.027f, 0.014f, 0.014f, 0.020f, 0.012f, 0.020f, 0);
                }
            }
            return s.Home();
        }

        // The straps that go through the rings, and a cord with a loop at each side.
        private static Shape Straps()
        {
            var s = new Shape { Color = 0xFFFFFFFF, Cloth = true };
            const float ring = BarZ - 0.150f; // the lowest point of a ring
            foreach (float x in Rings)
            {
                float[] top = OnCloth(x / Px, 14);
                float[][] path =
                {
                    new[] { top[1] - 0.006f, top[2] }, new[] { top[1] - 0.007f, Top + 0.010f }, new[] { -0.018f, ring + 0.006f }, new[] { -0.008f, ring + 0.020f },
                    new[] { 0.004f, ring + 0.020f }, new[] { 0.010f, ring + 0.006f }, new[] { top[1] + 0.007f, Top + 0.010f }, new[] { top[1] + 0.006f, top[2] },
                };
                // Rows here go up and over, so columns run the other way to keep the front outside.
                s.Sheet(3, path.Length, 0.004f, (c, r) => new[] { x + (1 - c) * 0.021f * (r > 1 && r < 6 ? 0.8f : 1f), path[r][0], path[r][1] }, (c, r) => Olive);
            }
            s.Home();
            foreach (int side in new[] { 1, -1 })
            {
                float x = side * 0.700f, low = BarZ - 1.00f;
                int from = s.Corners.Count;
                s.At(x, 0, 0, 0, 0, 1, 0, 1, 0);
                s.Sweep(6, 0.030f, BarZ - 0.01f, 0.006f, 0.006f, 0f, BarZ + 0.029f, 0.006f, 0.006f, -0.032f, BarZ - 0.01f, 0.006f, 0.006f, -0.026f, BarZ - 0.10f, 0.006f, 0.006f,
                    -0.030f, BarZ - 0.50f, 0.006f, 0.006f, -0.026f, low, 0.006f, 0.006f);
                s.At(x, -0.026f, low - 0.040f, 0, 0, 1, 1, 0, 0);
                s.Sweep(6, 0, 0.042f, 0.006f, 0.006f, 0.022f, 0.012f, 0.006f, 0.006f, 0.020f, -0.022f, 0.006f, 0.006f, 0, -0.038f, 0.006f, 0.006f,
                    -0.020f, -0.022f, 0.006f, 0.006f, -0.022f, 0.012f, 0.006f, 0.006f, 0, 0.042f, 0.006f, 0.006f);
                s.Home();
                for (int i = from; i < s.Corners.Count; i++)
                {
                    Shape.Corner c = s.Corners[i];
                    c.Tint = Cord;
                    s.Corners[i] = c;
                }
            }
            return s;
        }
    }
}

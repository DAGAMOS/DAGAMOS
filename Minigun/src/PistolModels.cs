namespace Minigun
{
    // What the pistol and its magazine pouch look like. Laid out like the minigun: the barrel points along Z, Y is up,
    // and your right hand is at (0,0,0).
    public static class PistolModels
    {
        public const float BarrelY = 0.1150f, MuzzleZ = 0.200f;

        private const uint Steel = 0xFF55585D, Dark = 0xFF3A3B3E, Black = 0xFF141416, Olive = 0xFFA4AC78, Groove = 0xFF666C4A, Bright = 0xFF9A9EA4,
            Lamp = 0xFFD8ECFF, Tritium = 0xFF7CFF8A;

        public static Shape[] Pistol() => new[] { Slide(), Frame(), Texture(), Controls(), Blacks(), Lights() };

        private static Shape Slide()
        {
            var s = new Shape { Color = Steel };
            s.At(0, 0.1125f, 0, 0, 0, 1, 0, 1, 0);
            s.Loft(-0.038f, 0.0125f, 0.0140f, 0.004f, -0.035f, 0.0140f, 0.0155f, 0.0045f, 0.165f, 0.0140f, 0.0155f, 0.0045f, 0.172f, 0.0118f, 0.0132f, 0.0045f);
            s.Home();
            foreach (int side in new[] { 1, -1 })
            {
                // Cocking serrations: slanted ribs in front and at the back.
                for (int i = 0; i < 6; i++)
                {
                    Rib(s, side, 0.110f + i * 0.0068f);
                    Rib(s, side, -0.028f + i * 0.0058f);
                }
            }
            // Front and rear sights, tall enough to see over a silencer.
            s.At(0, 0.1275f, 0, 0, 0, 1, 0, 1, 0);
            s.Slab(2, 0f, 0.146f, 0.0022f, 0f, 0.163f, 0.0022f, 0.010f, 0.148f, 0.0020f, 0.010f, 0.156f, 0.0020f);
            s.Slab(2, 0f, -0.034f, 0.0095f, 0f, -0.010f, 0.0095f, 0.005f, -0.034f, 0.0095f, 0.005f, -0.016f, 0.0095f);
            foreach (int side in new[] { 1, -1 })
            {
                s.Box(side > 0 ? 0.0028f : -0.0095f, 0.005f, -0.034f, side > 0 ? 0.0095f : -0.0028f, 0.0115f, -0.022f);
            }
            s.Home();
            // The barrel with its knurled end, hollow at the front.
            s.At(0, BarrelY, 0, 0, 0, 1, 0, 1, 0);
            s.Lathe(16, 0.165f, 0.0072f, 0.178f, 0.0072f, 0.178f, 0.0092f, 0.1805f, 0.0098f, 0.1815f, 0.0092f, 0.184f, 0.0098f, 0.185f, 0.0092f,
                0.1875f, 0.0098f, 0.1885f, 0.0092f, 0.191f, 0.0098f, 0.192f, 0.0092f, 0.1945f, 0.0098f, 0.198f, 0.0092f, MuzzleZ, 0.0080f,
                MuzzleZ, 0.0052f, 0.180f, 0.0050f, 0.180f, 0f);
            return s.Home();
        }

        private static void Rib(Shape s, int side, float z)
        {
            float x = side * 0.0142f;
            s.Bar(x, 0.1025f, z, x, 0.1215f, z + 0.005f, 0.0012f, 0.0030f);
        }

        private static Shape Frame()
        {
            var s = new Shape { Color = Olive, Rough = true };
            // Under the slide, with the rail in front.
            s.Slab(2, 0.0975f, -0.040f, 0.0120f, 0.0780f, -0.034f, 0.0120f, 0.0975f, 0.020f, 0.0130f, 0.0720f, 0.020f, 0.0130f,
                0.0975f, 0.095f, 0.0130f, 0.0800f, 0.095f, 0.0130f, 0.0975f, 0.162f, 0.0120f, 0.0830f, 0.156f, 0.0120f);
            // The tail over the web of your thumb.
            s.Slab(2, 0.0975f, -0.056f, 0.0060f, 0.0910f, -0.060f, 0.0060f, 0.0975f, -0.038f, 0.0120f, 0.0780f, -0.034f, 0.0120f);
            // The grip: leaning back, thinner at the front and back than in the middle.
            s.Slab(4, 0.0820f, -0.036f, 0.0070f, 0.0820f, -0.028f, 0.0140f, 0.0780f, 0.014f, 0.0140f, 0.0780f, 0.021f, 0.0075f,
                0.0600f, -0.040f, 0.0070f, 0.0580f, -0.032f, 0.0150f, 0.0540f, 0.010f, 0.0145f, 0.0540f, 0.017f, 0.0075f,
                0.0200f, -0.049f, 0.0070f, 0.0190f, -0.040f, 0.0155f, 0.0160f, 0.003f, 0.0150f, 0.0160f, 0.010f, 0.0075f,
                -0.0150f, -0.053f, 0.0070f, -0.0160f, -0.045f, 0.0155f, -0.0200f, -0.004f, 0.0150f, -0.0200f, 0.003f, 0.0075f,
                -0.0300f, -0.0565f, 0.0070f, -0.0310f, -0.049f, 0.0155f, -0.0350f, -0.006f, 0.0150f, -0.0350f, 0.001f, 0.0075f);
            // The big trigger guard for gloves.
            s.Sweep(10, 0.0800f, 0.089f, 0.0058f, 0.0035f, 0.0620f, 0.088f, 0.0058f, 0.0035f, 0.0480f, 0.081f, 0.0058f, 0.0035f,
                0.0435f, 0.060f, 0.0058f, 0.0035f, 0.0440f, 0.035f, 0.0058f, 0.0035f, 0.0500f, 0.012f, 0.0058f, 0.0040f);
            return s;
        }

        // The rough panels on the grip: rows of little ribs.
        private static Shape Texture()
        {
            var s = new Shape { Color = Groove, Rough = true };
            for (int i = 0; i < 9; i++)
            {
                float y = 0.046f - i * 0.0083f, back = -0.031f - i * 0.0017f, front = back + 0.036f;
                s.Slab(2, y, back, 0.0159f, y, front, 0.0156f, y - 0.0045f, back - 0.0009f, 0.0159f, y - 0.0045f, front - 0.0009f, 0.0156f);
            }
            return s;
        }

        private static Shape Controls()
        {
            var s = new Shape { Color = Dark, Rough = true };
            // The trigger.
            s.Sweep(10, 0.0790f, 0.046f, 0.0038f, 0.0045f, 0.0680f, 0.047f, 0.0038f, 0.0040f, 0.0580f, 0.050f, 0.0036f, 0.0034f, 0.0500f, 0.057f, 0.0034f, 0.0026f);
            foreach (int side in new[] { 1, -1 })
            {
                // Slide release, takedown lever and magazine button.
                s.At(side * 0.0125f, 0.0905f, 0.022f, side, 0, 0, 0, 1, 0).Loft(0f, 0.016f, 0.0032f, 0.001f, 0.0030f, 0.0150f, 0.0026f, 0.001f);
                s.At(side * 0.0125f, 0.0900f, 0.068f, side, 0, 0, 0, 1, 0).Loft(0f, 0.008f, 0.0040f, 0.001f, 0.0026f, 0.0070f, 0.0032f, 0.001f);
                s.At(side * 0.0135f, 0.0660f, 0.014f, side, 0, 0, 0, 1, 0).Lathe(10, 0f, 0.0055f, 0.0035f, 0.0048f, 0.0035f, 0f);
            }
            s.Home();
            // The longer magazine sticking out of the grip, and its foot.
            s.Slab(2, -0.0300f, -0.051f, 0.0118f, -0.0335f, -0.004f, 0.0118f, -0.0610f, -0.058f, 0.0118f, -0.0645f, -0.011f, 0.0118f);
            s.Slab(2, -0.0600f, -0.061f, 0.0135f, -0.0640f, -0.007f, 0.0135f, -0.0690f, -0.063f, 0.0135f, -0.0730f, -0.009f, 0.0135f);
            return s;
        }

        // The weapon light under the barrel, the loading window, and the loop at the back.
        private static Shape Blacks()
        {
            var s = new Shape { Color = Black };
            s.At(0, 0.0655f, 0, 0, 0, 1, 0, 1, 0);
            s.Loft(0.094f, 0.0100f, 0.0120f, 0.003f, 0.098f, 0.0135f, 0.0150f, 0.004f, 0.132f, 0.0135f, 0.0150f, 0.004f, 0.137f, 0.0120f, 0.0130f, 0.005f);
            s.Lathe(18, 0.134f, 0.0125f, 0.140f, 0.0145f, 0.160f, 0.0145f, 0.162f, 0.0135f, 0.162f, 0.0115f, 0.156f, 0.0105f, 0.156f, 0f);
            s.Box(-0.0090f, 0.0130f, 0.098f, 0.0090f, 0.0190f, 0.150f);
            s.Home();
            s.At(0.0125f, 0.0655f, 0.115f, 1, 0, 0, 0, 1, 0).Lathe(12, 0f, 0.0075f, 0.0030f, 0.0070f, 0.0030f, 0f);
            s.Home();
            // The loading window on the right side and top of the slide.
            s.Box(-0.0143f, 0.1125f, 0.046f, -0.0080f, 0.1262f, 0.082f);
            return s;
        }

        private static Shape Lights()
        {
            var s = new Shape { Glows = true };
            s.At(0, 0.0655f, 0.1562f, 0, 0, 1, 0, 1, 0).Lathe(14, 0f, 0.0100f, 0.0010f, 0.0085f, 0.0010f, 0f);
            int lamp = s.Corners.Count;
            // Three green dots you line up: one on the front sight, two on the rear sight.
            s.At(0, 0.1340f, 0.1470f, 0, 0, -1, 0, 1, 0).Lathe(8, 0f, 0.0012f, 0.0009f, 0.0012f, 0.0009f, 0f);
            foreach (int side in new[] { 1, -1 })
            {
                s.At(side * 0.0062f, 0.1350f, -0.0338f, 0, 0, -1, 0, 1, 0).Lathe(8, 0f, 0.0012f, 0.0008f, 0.0012f, 0.0008f, 0f);
            }
            for (int i = 0; i < s.Corners.Count; i++)
            {
                Shape.Corner c = s.Corners[i];
                c.Tint = i < lamp ? Lamp : Tritium;
                s.Corners[i] = c;
            }
            return s.Home();
        }

        // ----- A belt pouch with three magazines: centered, Z up. -----

        public static Shape[] Pouch()
        {
            var pouch = new Shape { Color = Olive, Rough = true };
            var mags = new Shape { Color = Dark, Rough = true };
            var snaps = new Shape { Color = Bright };
            pouch.Loft(-0.062f, 0.050f, 0.014f, 0.005f, -0.058f, 0.056f, 0.018f, 0.006f, 0.030f, 0.056f, 0.018f, 0.006f);
            for (int i = -1; i <= 1; i++)
            {
                mags.At(i * 0.036f, 0, 0, 0, 0, 1, 0, 1, 0);
                mags.Loft(0.028f, 0.0145f, 0.0115f, 0.003f, 0.060f, 0.0145f, 0.0115f, 0.003f);
                mags.Loft(0.058f, 0.0165f, 0.0130f, 0.003f, 0.068f, 0.0165f, 0.0130f, 0.003f);
                pouch.At(i * 0.036f, 0.0175f, 0, 0, 0, 1, 0, 1, 0);
                pouch.Box(-0.0115f, 0f, -0.050f, 0.0115f, 0.0045f, 0.022f);
                snaps.At(i * 0.036f, 0.0215f, 0.008f, 0, 1, 0, 0, 0, 1).Lathe(10, 0f, 0.0055f, 0.0018f, 0.0045f, 0.0018f, 0f);
            }
            return new[] { pouch.Home(), mags.Home(), snaps.Home() };
        }
    }
}

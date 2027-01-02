namespace Minigun
{
    // What the breaching hammer and the ballistic shield look like.
    public static class BreachingModels
    {
        private const uint Steel = 0xFF9A9EA4, Dark = 0xFF5A5C60, Olive = 0xFFBAC28A, Leather = 0xFF9A7458,
            Glass = 0xFF9CC4DC, Paint = 0xFFF2F4E4, Light = 0xFFD8ECFF;

        // ----- Hammer. The shaft runs up along Z with your hand at (0,0,0). The strike face points to -X, the spike to +X. -----

        public static Shape[] Hammer() => new[] { HammerHead(), HammerShaft(), HammerGrip() };

        private const float HeadZ = 0.665f; // height of the middle of the head

        private static Shape HammerHead()
        {
            var s = new Shape { Color = Steel };
            // From the strike face, past the waist in the middle, to the breaching spike.
            s.At(0, 0, HeadZ, 1, 0, 0, 0, 1, 0);
            s.Loft(-0.130f, 0.056f, 0.056f, 0.018f, -0.124f, 0.064f, 0.064f, 0.020f, -0.072f, 0.064f, 0.064f, 0.020f,
                -0.050f, 0.052f, 0.052f, 0.018f, 0.046f, 0.052f, 0.052f, 0.018f, 0.066f, 0.060f, 0.056f, 0.020f,
                0.098f, 0.060f, 0.050f, 0.018f, 0.205f, 0.006f, 0.010f, 0.002f);
            // The textured strike face: rows of little spikes.
            s.At(-0.130f, 0, HeadZ, -1, 0, 0, 0, 1, 0);
            for (int i = 0; i < 6; i++)
            {
                for (int j = 0; j < 6; j++)
                {
                    bool corner = (i == 0 || i == 5) && (j == 0 || j == 5);
                    if (!corner)
                    {
                        s.Stud((i - 2.5f) * 0.0170f, (j - 2.5f) * 0.0170f, 0.0078f, 0.0070f);
                    }
                }
            }
            // The metal loop for a lanyard at the bottom end.
            s.Home();
            s.Sweep(8, 0.014f, -0.296f, 0.004f, 0.004f, 0.016f, -0.325f, 0.004f, 0.004f, 0.008f, -0.340f, 0.004f, 0.004f,
                -0.008f, -0.340f, 0.004f, 0.004f, -0.016f, -0.325f, 0.004f, 0.004f, -0.014f, -0.296f, 0.004f, 0.004f);
            return s;
        }

        private static Shape HammerShaft()
        {
            var s = new Shape { Color = Olive, Rough = true };
            s.Loft(0.090f, 0.0190f, 0.0160f, 0.008f, 0.570f, 0.0190f, 0.0160f, 0.008f);
            // Long raised panels on both flat sides.
            for (int side = -1; side <= 1; side += 2)
            {
                s.At(0, side * 0.0155f, 0.440f, 0, side, 0, 0, 0, 1);
                s.Loft(0f, 0.009f, 0.090f, 0.007f, 0.0025f, 0.007f, 0.088f, 0.006f);
            }
            s.Home();
            // End cap, wider at the bottom. The shaft also pokes out on top of the head.
            s.Loft(-0.304f, 0.022f, 0.019f, 0.008f, -0.298f, 0.029f, 0.025f, 0.010f, -0.268f, 0.027f, 0.023f, 0.009f, -0.250f, 0.022f, 0.019f, 0.008f);
            s.Loft(HeadZ + 0.050f, 0.018f, 0.020f, 0.006f, HeadZ + 0.060f, 0.016f, 0.018f, 0.006f);
            return s;
        }

        private static Shape HammerGrip()
        {
            var s = new Shape { Color = Dark, Rough = true };
            // Rubber grip with raised ribs.
            s.Loft(-0.255f, 0.0210f, 0.0185f, 0.009f, 0.090f, 0.0210f, 0.0185f, 0.009f, 0.100f, 0.0235f, 0.0210f, 0.009f, 0.112f, 0.0215f, 0.0185f, 0.009f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 13; i++)
                {
                    s.At(side * 0.0205f, 0, -0.225f + i * 0.0235f, side, 0, 0, 0, 1, 0);
                    s.Loft(0f, 0.0075f, 0.0085f, 0.002f, 0.0030f, 0.0055f, 0.0070f, 0.002f);
                }
            }
            s.Home();
            // The collar under the head.
            s.Loft(0.548f, 0.021f, 0.019f, 0.007f, 0.553f, 0.026f, 0.024f, 0.008f, 0.590f, 0.026f, 0.024f, 0.008f,
                0.590f, 0.031f, 0.029f, 0.010f, 0.622f, 0.031f, 0.029f, 0.010f);
            return s;
        }

        // ----- Shield. Laid out like the game's pavise: the front faces +Z, the top is -Y, and your arm is at (0,0,0). -----
        // It is the same size as the pavise, because it borrows that shield's invisible blocking shape.

        private const float CenterX = 0.088f, CenterY = 0.183f, CenterZ = 0.135f, Bow = 0.40f;

        public static Shape[] Shield() => new[] { ShieldPlate(), ShieldFrame(), ShieldMetal(), ShieldGlass(), ShieldPadding(), ShieldPaint(), ShieldLights() };

        // Places the next part on the front (side 1) or back (side -1). "right" and "up" are as you see that side, from the middle.
        private static Shape On(Shape s, int side, float right, float up, float outward, bool tilt = false)
        {
            float lean = tilt ? 2 * Bow * right : 0f; // follow the curve of the plate
            return s.At(CenterX - side * right, CenterY - up, CenterZ + side * outward - Bow * right * right, -side * lean * side, 0, side, 0, -1, 0);
        }

        private static Shape ShieldPlate()
        {
            var s = new Shape { Color = Olive, Rough = true };
            On(s, 1, 0, 0, 0).Plate(0.278f, 0.600f, 0.075f, 0.036f, Bow);
            return s.Home();
        }

        private static Shape ShieldFrame()
        {
            var s = new Shape { Color = Dark, Rough = true };
            On(s, 1, 0, 0, 0).Plate(0.308f, 0.630f, 0.090f, 0.028f, Bow); // the edge all around
            On(s, 1, 0, 0.345f, 0.006f).Loft(0f, 0.205f, 0.118f, 0.020f, 0.026f, 0.205f, 0.118f, 0.020f, 0.034f, 0.195f, 0.108f, 0.018f,
                0.034f, 0.168f, 0.082f, 0.012f, 0.022f, 0.164f, 0.078f, 0.012f); // visor frame, with a step down to the glass
            On(s, 1, 0, 0.158f, 0.010f).Loft(0f, 0.120f, 0.042f, 0.012f, 0.022f, 0.120f, 0.042f, 0.012f, 0.028f, 0.112f, 0.034f, 0.010f,
                0.028f, 0.096f, 0.020f, 0.005f, 0.020f, 0.094f, 0.018f, 0.005f); // lamp housing
            On(s, -1, 0, 0.345f, 0.010f).Loft(0f, 0.195f, 0.108f, 0.018f, 0.034f, 0.195f, 0.108f, 0.018f, 0.038f, 0.190f, 0.103f, 0.017f,
                0.038f, 0.168f, 0.082f, 0.012f, 0.026f, 0.164f, 0.078f, 0.012f);
            foreach (int edge in new[] { -1, 1 }) // guards clamped over the left and right edges
            {
                On(s, 1, edge * 0.292f, 0.000f, -0.026f, true).Loft(0f, 0.042f, 0.160f, 0.022f, 0.006f, 0.050f, 0.175f, 0.026f,
                    0.046f, 0.050f, 0.175f, 0.026f, 0.054f, 0.042f, 0.165f, 0.024f);
            }
            return s.Home();
        }

        private static Shape ShieldMetal()
        {
            var s = new Shape { Color = Steel };
            foreach (int side in new[] { 1, -1 })
            {
                foreach (int edge in new[] { -1, 1 })
                {
                    foreach (float up in new[] { -0.480f, -0.270f, 0.270f, 0.480f })
                    {
                        Bolt(On(s, side, edge * 0.252f, up, 0.018f, true), 0.010f);
                    }
                    Bolt(On(s, side, edge * 0.170f, -0.572f, 0.018f, true), 0.010f);
                    Bolt(On(s, side, edge * 0.170f, 0.572f, 0.018f, true), 0.010f);
                }
            }
            foreach (int edge in new[] { -1, 1 })
            {
                foreach (float up in new[] { -0.120f, 0f, 0.120f })
                {
                    Bolt(On(s, 1, edge * 0.292f, up, 0.028f, true), 0.011f);
                }
                foreach (float up in new[] { 0.245f, 0.445f })
                {
                    Bolt(On(s, 1, edge * 0.184f, up, 0.039f + Bow * 0.184f * 0.184f), 0.006f);
                    Bolt(On(s, 1, edge * 0.065f, up, 0.039f + Bow * 0.065f * 0.065f), 0.006f);
                }
                // A grab handle on each side of your arm: a bent bar standing off the back, on two small feet.
                On(s, -1, edge * 0.115f, 0.153f, 0f);
                s.Sweep(12, -0.105f, 0.015f, 0.010f, 0.010f, -0.100f, 0.120f, 0.010f, 0.010f, -0.075f, 0.168f, 0.010f, 0.010f,
                    0f, 0.176f, 0.010f, 0.010f, 0.075f, 0.168f, 0.010f, 0.010f, 0.100f, 0.120f, 0.010f, 0.010f, 0.105f, 0.015f, 0.010f, 0.010f);
                foreach (float up in new[] { 0.048f, 0.258f })
                {
                    On(s, -1, edge * 0.115f, up, 0.010f).Loft(0f, 0.026f, 0.022f, 0.006f, 0.022f, 0.026f, 0.022f, 0.006f, 0.026f, 0.022f, 0.018f, 0.005f);
                }
                // Buckles of the lower strap.
                On(s, -1, edge * 0.130f, -0.330f, 0.010f).Loft(0f, 0.012f, 0.034f, 0.004f, 0.022f, 0.012f, 0.034f, 0.004f);
            }
            return s.Home();
        }

        private static void Bolt(Shape s, float radius) => s.Lathe(8, 0f, radius, 0.004f, radius * 0.9f, 0.007f, radius * 0.5f, 0.007f, 0f);

        private static Shape ShieldGlass()
        {
            var s = new Shape { Color = Glass };
            On(s, 1, 0, 0.345f, 0.018f).Loft(0f, 0.166f, 0.080f, 0.012f, 0.0115f, 0.166f, 0.080f, 0.012f);
            On(s, -1, 0, 0.345f, 0.025f).Loft(0f, 0.166f, 0.080f, 0.012f, 0.0125f, 0.166f, 0.080f, 0.012f);
            return s.Home();
        }

        private static Shape ShieldPadding()
        {
            var s = new Shape { Color = Leather, Rough = true };
            On(s, -1, 0, 0.153f, 0.008f).Loft(0f, 0.190f, 0.066f, 0.020f, 0.030f, 0.190f, 0.066f, 0.020f, 0.044f, 0.174f, 0.050f, 0.016f); // armrest
            On(s, -1, 0, -0.330f, 0.014f).Loft(0f, 0.135f, 0.026f, 0.006f, 0.014f, 0.135f, 0.026f, 0.006f, 0.020f, 0.128f, 0.020f, 0.005f); // lower strap
            // Two straps between them, closer together at the top.
            foreach (int edge in new[] { -1, 1 })
            {
                float x0 = CenterX + edge * 0.100f, x1 = CenterX + edge * 0.045f, z = CenterZ - 0.024f;
                const float y0 = CenterY + 0.315f, y1 = CenterY - 0.095f;
                float dx = x1 - x0, dy = y1 - y0, half = (float)System.Math.Sqrt(dx * dx + dy * dy) / 2;
                s.At((x0 + x1) / 2, (y0 + y1) / 2, z + 0.008f, 0, 0, -1, dx, dy, 0);
                s.Loft(0f, 0.016f, half, 0.002f, 0.012f, 0.016f, half, 0.002f);
            }
            return s.Home();
        }

        private static Shape ShieldPaint()
        {
            var s = new Shape { Color = Paint, Rough = true };
            On(s, 1, 0, 0.060f, 0.0215f).Text("BALLISTIC", 0f, 0.040f);
            On(s, 1, 0, 0.000f, 0.0215f).Text("BREACHING", 0f, 0.040f);
            return s.Home();
        }

        // The row of lamps really glows, using the same light material as the tracers.
        private static Shape ShieldLights()
        {
            var s = new Shape { Glows = true };
            for (int i = 0; i < 7; i++)
            {
                On(s, 1, (i - 3) * 0.0255f, 0.158f, 0.0305f).Loft(0f, 0.010f, 0.013f, 0.003f, 0.002f, 0.010f, 0.013f, 0.003f);
            }
            for (int i = 0; i < s.Corners.Count; i++)
            {
                Shape.Corner c = s.Corners[i];
                c.Tint = Light;
                s.Corners[i] = c;
            }
            return s.Home();
        }
    }
}

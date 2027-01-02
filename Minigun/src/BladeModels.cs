using System;
using System.Collections.Generic;

namespace Minigun
{
    // What the tomahawk, the breaching sword and the combat knife look like, and the sheaths of the last two.
    // They point up along Z with your hand at (0,0,0). The sharp side faces -X.
    public static class BladeModels
    {
        private const uint Steel = 0xFF9A9EA4, Dark = 0xFF5A5C60, Olive = 0xFFBAC28A, Groove = 0xFF6E7450, Webbing = 0xFF8C9266;

        public static Shape[] Sword() => new[] { SwordBody(), SwordEdge(), SwordGrip(), SwordGrooves(), SwordBolts() };
        public static Shape[] SwordSheathed() => new[] { SwordTang(Flat(Dark)), SwordGrip(), SwordGrooves(), SwordBolts(), SwordSheath(), SwordStraps(), SwordEyelets() };
        public static Shape[] SwordSheathOnly() => new[] { SwordSheath(), SwordStraps(), SwordEyelets() };
        public static Shape[] Knife() => new[] { KnifeBody(), KnifeEdge(), KnifeGrip(), KnifeGrooves(), KnifeBolts() };
        public static Shape[] KnifeSheathed() => new[] { KnifeTang(Flat(Dark)), KnifeGrip(), KnifeGrooves(), KnifeBolts(), KnifeSheath(), KnifeStraps(), KnifeEyelets() };
        public static Shape[] KnifeSheathOnly() => new[] { KnifeSheath(), KnifeStraps(), KnifeEyelets() };
        public static Shape[] Tomahawk() => new[] { HawkBody(), HawkEdge(), HawkGrip(), HawkGrooves(), HawkBolts() };

        // A new part laid flat: its Y is the back of the blade, its Z runs to the tip, its X is the thickness.
        private static Shape Flat(uint color, bool rough = true) => new Shape { Color = color, Rough = rough }.At(0, 0, 0, 0, 0, 1, 1, 0, 0);

        // The outlines are measured on your picture, in its pixels. This turns (pixel right, pixel down, half thickness) into meters.
        private delegate float[] Map(float px, float py);

        private static void Slab(Shape s, Map map, int columns, params float[] points)
        {
            var p = new float[points.Length];
            for (int i = 0; i < points.Length; i += 3)
            {
                float[] m = map(points[i], points[i + 1]);
                p[i] = m[0];
                p[i + 1] = m[1];
                p[i + 2] = points[i + 2];
            }
            s.Slab(columns, p);
        }

        // A handle scale: full thickness in the middle, slanted toward both long sides. Groups of three: right, top, bottom.
        private static void Scale(Shape s, Map map, float half, float slant, params float[] outline)
        {
            var p = new List<float>();
            for (int i = 0; i < outline.Length; i += 3)
            {
                bool end = i == 0 || i == outline.Length - 3;
                float x = outline[i], top = outline[i + 1], low = outline[i + 2], h = end ? half * 0.72f : half;
                p.AddRange(new[] { x, top, half * 0.55f, x, top + slant, h, x, low - slant, h, x, low, half * 0.55f });
            }
            Slab(s, map, 4, p.ToArray());
        }

        // A screw head on both sides.
        private static void Screw(Shape s, Map map, float px, float py, float half, float radius)
        {
            float[] m = map(px, py);
            foreach (int side in new[] { 1, -1 })
            {
                s.At(m[0], -side * half, m[1], 0, -side, 0, 1, 0, 0);
                s.Lathe(10, 0f, radius, 0.0012f, radius, 0.0018f, radius * 0.8f, 0.0018f, radius * 0.42f, 0.0008f, radius * 0.36f, 0.0008f, 0f);
            }
            s.At(0, 0, 0, 0, 0, 1, 1, 0, 0);
        }

        // ----- The breaching sword -----

        private static float[] SwordMap(float px, float py) =>
            px > 632 ? new[] { (572 - py) * 0.00074f, (757 - px) * 0.00088f }            // handle
                     : new[] { (572 - py) * 0.00090f, 0.110f + (632 - px) * 0.00113f }; // blade

        private const float SwordThick = 0.0032f;

        // The body of the blade: thick back, three slots, saw teeth, and the cleaving tip.
        private static Shape SwordBody()
        {
            const float t = SwordThick;
            Shape s = SwordTang(Flat(Dark));
            // Between the guard and the saw teeth: a rail above the slots, the rest below, and bridges between the slots.
            var rail = new List<float>();
            for (int i = 0; i < 6; i++) // small grip notches for your thumb
            {
                float x = 608 - i * 8;
                rail.AddRange(new[] { x, 540f, t, x, 549f, t, x - 4, 540f, t, x - 4, 549f, t, x - 4.5f, 542.5f, t, x - 4.5f, 549f, t, x - 7.5f, 542.5f, t, x - 7.5f, 549f, t });
            }
            rail.AddRange(new[] { 556f, 540f, t, 556f, 549f, t, 400f, 540f, t, 400f, 549f, t });
            Slab(s, SwordMap, 2, rail.ToArray());
            Slab(s, SwordMap, 2, 608, 561, t, 608, 583, t, 590, 561, t, 590, 584, t, 500, 561, t, 500, 588, t, 400, 561, t, 400, 594, t);
            foreach (float[] bridge in new[] { new[] { 608f, 595f }, new[] { 548f, 536f }, new[] { 482f, 470f }, new[] { 412f, 400f } })
            {
                Slab(s, SwordMap, 2, bridge[0], 548.9f, t, bridge[0], 561.1f, t, bridge[1], 548.9f, t, bridge[1], 561.1f, t);
            }
            // The saw teeth on the back.
            var saw = new List<float>();
            for (int i = 0; i < 9; i++)
            {
                float x = 400 - i * 16;
                float low = 594 + i * 0.45f;
                saw.AddRange(new[] { x, 539f, t * 0.8f, x, 556f, t, x, low, t, x - 4, 548.5f, t * 0.8f, x - 4, 556f, t, x - 4, low, t,
                    x - 9, 548.5f, t * 0.8f, x - 9, 556f, t, x - 9, low, t });
            }
            saw.AddRange(new[] { 256f, 538f, t, 256f, 556f, t, 256f, 598f, t, 190f, 538f, t, 190f, 556f, t, 190f, 592f, t });
            Slab(s, SwordMap, 3, saw.ToArray());
            // The tip, ground thin on the back too.
            Slab(s, SwordMap, 3, 190, 538, t, 190, 556, t, 190, 592, t, 150, 545.5f, 0.0012f, 152, 556, t, 152, 582, t,
                110, 553, 0.0008f, 112, 558, 0.0022f, 112, 571, 0.0020f, 80, 559, 0.0003f, 80, 560, 0.0005f, 80, 561.5f, 0.0004f);
            return s;
        }

        // The bright, sharpened strip.
        private static Shape SwordEdge()
        {
            const float t = SwordThick;
            Shape s = Flat(Steel, false);
            Slab(s, SwordMap, 2, 590, 584, t, 586, 600, 0.0002f, 500, 588, t, 500, 603, 0, 400, 594, t, 400, 614, 0, 340, 596, t, 340, 620, 0,
                272, 597.6f, t, 272, 624, 0, 230, 596, t, 230, 622, 0, 190, 592, t, 190, 617, 0, 152, 582, t, 148, 607, 0,
                112, 571, 0.0020f, 104, 588, 0, 80, 561.5f, 0.0004f, 75, 562, 0);
            return s;
        }

        // The one piece of steel that runs through the handle, with the guard and the glass breaker.
        private static Shape SwordTang(Shape s)
        {
            Slab(s, SwordMap, 2, 622, 518, 0.0050f, 637, 518, 0.0050f, 621, 528, 0.0060f, 641, 530, 0.0060f, 607, 539, 0.0068f, 648, 542, 0.0068f,
                603, 586, 0.0068f, 650, 590, 0.0068f, 614, 600, 0.0068f, 650, 602, 0.0068f, 630, 614, 0.0060f, 652, 614, 0.0060f,
                637, 630, 0.0050f, 650, 630, 0.0050f);
            Slab(s, SwordMap, 2, 640, 543, 0.0034f, 640, 578, 0.0034f, 700, 538, 0.0034f, 700, 604, 0.0034f, 760, 535, 0.0034f, 760, 598, 0.0034f,
                820, 538, 0.0034f, 820, 602, 0.0034f, 884, 552, 0.0050f, 884, 618, 0.0050f, 892, 562, 0.0050f, 892, 612, 0.0050f);
            float[] m = SwordMap(892, 581);
            s.At(m[0], 0, m[1], 0, 0, -1, 1, 0, 0);
            s.Lathe(6, 0f, 0.0075f, 0.004f, 0.0075f, 0.0125f, 0.0005f, 0.0125f, 0f);
            return s.At(0, 0, 0, 0, 0, 1, 1, 0, 0);
        }

        private static Shape SwordGrip()
        {
            Shape s = Flat(Olive);
            Scale(s, SwordMap, 0.0135f, 7f, 632, 550, 574, 645, 543, 588, 690, 541, 601, 712, 540, 601, 742, 538, 595, 780, 539, 594,
                815, 542, 599, 845, 546, 611, 868, 550, 613, 880, 557, 602);
            return s;
        }

        private static Shape SwordGrooves()
        {
            Shape s = Flat(Groove);
            foreach (float x in new[] { 703f, 723f, 795f, 812f })
            {
                Slab(s, SwordMap, 2, x + 14, 551, 0.0138f, x + 21, 551, 0.0138f, x - 8, 586, 0.0138f, x - 1, 586, 0.0138f);
            }
            return s;
        }

        private static Shape SwordBolts()
        {
            Shape s = Flat(Steel, false);
            Screw(s, SwordMap, 672, 565, 0.0133f, 0.0068f);
            Screw(s, SwordMap, 760, 566, 0.0133f, 0.0068f);
            Screw(s, SwordMap, 842, 573, 0.0133f, 0.0068f);
            return s;
        }

        private static Shape SwordSheath()
        {
            Shape s = Flat(Olive);
            Slab(s, SwordMap, 4, 600, 529, 0.005f, 600, 540, 0.0100f, 600, 612, 0.0100f, 600, 622, 0.005f,
                400, 527, 0.005f, 400, 538, 0.0100f, 400, 622, 0.0100f, 400, 632, 0.005f, 230, 526, 0.005f, 230, 538, 0.0095f, 230, 624, 0.0095f, 230, 636, 0.005f,
                120, 534, 0.005f, 124, 546, 0.0085f, 124, 604, 0.0085f, 120, 618, 0.005f, 60, 552, 0.004f, 50, 560, 0.0055f, 50, 572, 0.0055f, 60, 580, 0.004f);
            // The raised middle.
            Slab(s, SwordMap, 2, 330, 552, 0.0118f, 330, 608, 0.0118f, 190, 552, 0.0115f, 190, 606, 0.0115f, 118, 560, 0.0095f, 118, 588, 0.0095f);
            return s;
        }

        private static Shape SwordStraps()
        {
            Shape s = Flat(Webbing);
            foreach (float x in new[] { 575f, 520f, 465f, 410f, 355f })
            {
                Slab(s, SwordMap, 2, x, 523, 0.0125f, x, 636, 0.0125f, x - 34, 523, 0.0125f, x - 34, 636, 0.0125f);
            }
            // The strap that holds the handle.
            Slab(s, SwordMap, 2, 662, 531, 0.0155f, 662, 606, 0.0155f, 684, 531, 0.0155f, 684, 606, 0.0155f);
            return s;
        }

        private static Shape SwordEyelets()
        {
            Shape s = Flat(Dark, false);
            foreach (float[] at in new[] { new[] { 300f, 534f }, new[] { 300f, 626f }, new[] { 180f, 538f }, new[] { 180f, 616f }, new[] { 90f, 566f } })
            {
                Screw(s, SwordMap, at[0], at[1], 0.0068f, 0.0075f);
            }
            Screw(s, SwordMap, 673, 590, 0.0153f, 0.0070f);
            return s;
        }

        // ----- The combat knife -----

        private static float[] KnifeMap(float px, float py) =>
            px > 968 ? new[] { (580 - py) * 0.00078f, (1046 - px) * 0.00085f }
                     : new[] { (580 - py) * 0.00084f, 0.0663f + (968 - px) * 0.00106f };

        private const float KnifeThick = 0.0026f;

        private static Shape KnifeBody()
        {
            const float t = KnifeThick;
            Shape s = KnifeTang(Flat(Dark));
            var p = new List<float> { 964, 556, t, 964, 575, t, 964, 596, t };
            for (int i = 0; i < 5; i++) // notches for your thumb
            {
                float x = 950 - i * 8;
                p.AddRange(new[] { x, 556f, t, x, 575f, t, x, 594f, t, x - 1, 558.5f, t, x - 1, 575f, t, x - 1, 594f, t,
                    x - 4, 558.5f, t, x - 4, 575f, t, x - 4, 594f, t, x - 5, 556f, t, x - 5, 575f, t, x - 5, 594f, t });
            }
            p.AddRange(new[] { 900f, 556f, t, 900f, 575f, t, 900f, 594f, t, 838f, 556f, t, 838f, 573f, t, 838f, 592f, t,
                795f, 562f, 0.0010f, 797f, 571f, t, 797f, 586f, t, 765f, 568f, 0.0006f, 767f, 571f, 0.0018f, 767f, 579f, 0.0016f,
                746f, 572.5f, 0.0003f, 746f, 573f, 0.0004f, 746f, 574f, 0.0003f });
            Slab(s, KnifeMap, 3, p.ToArray());
            return s;
        }

        private static Shape KnifeEdge()
        {
            const float t = KnifeThick;
            Shape s = Flat(Steel, false);
            var p = new List<float> { 946, 594, t, 944, 606, 0.0002f };
            for (int i = 0; i < 6; i++) // partial serrations
            {
                float x = 938 - i * 11;
                p.AddRange(new[] { x, 594f, t, x, 608.5f, 0f, x - 2, 594f, t, x - 2, 604.5f, 0f, x - 7, 594f, t, x - 7, 604.5f, 0f });
            }
            p.AddRange(new[] { 868f, 593.2f, t, 868f, 609f, 0f, 838f, 592f, t, 838f, 608f, 0f, 797f, 586f, t, 793f, 600f, 0f,
                767f, 579f, 0.0016f, 762f, 587f, 0f, 746f, 574f, 0.0003f, 741f, 573.5f, 0f });
            Slab(s, KnifeMap, 2, p.ToArray());
            return s;
        }

        private static Shape KnifeTang(Shape s)
        {
            Slab(s, KnifeMap, 2, 956, 541, 0.0042f, 967, 541, 0.0042f, 954, 552, 0.0054f, 971, 552, 0.0054f, 951, 560, 0.0058f, 974, 562, 0.0058f,
                951, 598, 0.0058f, 974, 598, 0.0058f, 954, 610, 0.0054f, 971, 610, 0.0054f, 956, 625, 0.0042f, 967, 625, 0.0042f);
            Slab(s, KnifeMap, 2, 970, 560, 0.0028f, 970, 594, 0.0028f, 1046, 551, 0.0028f, 1046, 604, 0.0028f, 1118, 563, 0.0042f, 1118, 614, 0.0042f,
                1128, 568, 0.0042f, 1128, 606, 0.0042f, 1141, 582, 0.0030f, 1141, 594, 0.0030f);
            return s;
        }

        private static Shape KnifeGrip()
        {
            Shape s = Flat(Olive);
            Scale(s, KnifeMap, 0.0118f, 6f, 966, 562, 594, 976, 556, 601, 1000, 555, 605, 1022, 554, 600, 1046, 554, 601, 1070, 556, 599, 1094, 559, 607,
                1112, 563, 610, 1121, 570, 603);
            return s;
        }

        private static Shape KnifeGrooves() // the raised grid of the textured grip
        {
            Shape s = Flat(Groove);
            for (int i = 0; i < 9; i++)
            {
                float x = 984 + i * 14;
                if (i == 0 || i == 4 || i == 8)
                {
                    continue; // room for the screws
                }
                float drop = Math.Max(0, i - 4) * 1.6f;
                Slab(s, KnifeMap, 2, x + 5, 563 + drop, 0.0121f, x + 8, 563 + drop, 0.0121f, x - 6, 592 + drop, 0.0121f, x - 3, 592 + drop, 0.0121f);
            }
            return s;
        }

        private static Shape KnifeBolts()
        {
            Shape s = Flat(Steel, false);
            Screw(s, KnifeMap, 989, 579, 0.0116f, 0.0056f);
            Screw(s, KnifeMap, 1046, 578, 0.0116f, 0.0056f);
            Screw(s, KnifeMap, 1101, 583, 0.0116f, 0.0056f);
            return s;
        }

        private static Shape KnifeSheath()
        {
            Shape s = Flat(Olive);
            Slab(s, KnifeMap, 4, 950, 546, 0.004f, 950, 553, 0.0085f, 950, 614, 0.0085f, 950, 621, 0.004f,
                850, 544, 0.004f, 850, 553, 0.0080f, 850, 613, 0.0080f, 850, 622, 0.004f, 785, 551, 0.004f, 788, 559, 0.0070f, 788, 604, 0.0070f, 785, 613, 0.004f,
                731, 562, 0.003f, 724, 569, 0.0045f, 724, 580, 0.0045f, 731, 588, 0.003f);
            Slab(s, KnifeMap, 2, 935, 560, 0.0098f, 935, 606, 0.0098f, 860, 562, 0.0092f, 860, 602, 0.0092f, 800, 567, 0.0078f, 800, 590, 0.0078f);
            return s;
        }

        private static Shape KnifeStraps()
        {
            Shape s = Flat(Webbing);
            Slab(s, KnifeMap, 2, 940, 541, 0.0105f, 940, 626, 0.0105f, 915, 541, 0.0105f, 915, 626, 0.0105f);
            Slab(s, KnifeMap, 2, 1002, 548, 0.0135f, 1002, 611, 0.0135f, 1020, 548, 0.0135f, 1020, 611, 0.0135f);
            return s;
        }

        private static Shape KnifeEyelets()
        {
            Shape s = Flat(Dark, false);
            foreach (float[] at in new[] { new[] { 880f, 550f }, new[] { 880f, 616f }, new[] { 815f, 553f }, new[] { 815f, 610f }, new[] { 752f, 573f } })
            {
                Screw(s, KnifeMap, at[0], at[1], 0.0058f, 0.0050f);
            }
            Screw(s, KnifeMap, 1011, 598, 0.0133f, 0.0055f);
            return s;
        }

        // ----- The tomahawk. Measured straight in meters: first along the shaft (Z), then toward the spike (Y). -----

        private static float[] HawkMap(float z, float y) => new[] { y, z };

        private static Shape HawkBody()
        {
            const float t = 0.0032f;
            Shape s = Flat(Dark);
            // The shaft, with a long slot and two short ones near the head.
            Slab(s, HawkMap, 2, -0.112f, -0.012f, t, -0.112f, 0.012f, t, 0.055f, -0.0125f, t, 0.055f, 0.0125f, t);
            foreach (int side in new[] { -1, 1 })
            {
                Slab(s, HawkMap, 2, 0.055f, side * 0.0065f, t, 0.055f, side * 0.0125f, t, 0.190f, side * 0.0065f, t, 0.190f, side * 0.0135f, t);
            }
            foreach (float[] bridge in new[] { new[] { 0.055f, 0.068f }, new[] { 0.120f, 0.130f }, new[] { 0.158f, 0.168f }, new[] { 0.186f, 0.191f } })
            {
                Slab(s, HawkMap, 2, bridge[0], -0.0066f, t, bridge[0], 0.0066f, t, bridge[1], -0.0066f, t, bridge[1], 0.0066f, t);
            }
            // The eye of the head.
            Slab(s, HawkMap, 2, 0.190f, -0.0135f, 0.0046f, 0.190f, 0.0135f, 0.0046f, 0.205f, -0.0200f, 0.0050f, 0.205f, 0.0170f, 0.0050f,
                0.258f, -0.0200f, 0.0050f, 0.262f, 0.0170f, 0.0050f, 0.268f, -0.0120f, 0.0042f, 0.268f, 0.0100f, 0.0042f);
            // The blade up to where it is sharpened: a narrow neck that flares, with the lower corner hanging down like a beard.
            Slab(s, HawkMap, 2, 0.206f, -0.0195f, 0.0044f, 0.258f, -0.0195f, 0.0044f, 0.204f, -0.034f, 0.0040f, 0.263f, -0.034f, 0.0040f,
                0.193f, -0.050f, 0.0036f, 0.275f, -0.050f, 0.0036f, 0.178f, -0.062f, 0.0030f, 0.287f, -0.060f, 0.0030f);
            // The spike on the back, bent a little toward the front.
            Slab(s, HawkMap, 3, 0.214f, 0.0165f, 0.0020f, 0.236f, 0.0165f, 0.0048f, 0.260f, 0.0165f, 0.0020f,
                0.226f, 0.036f, 0.0014f, 0.243f, 0.036f, 0.0042f, 0.264f, 0.036f, 0.0014f,
                0.242f, 0.056f, 0.0009f, 0.254f, 0.056f, 0.0030f, 0.270f, 0.056f, 0.0009f,
                0.268f, 0.078f, 0.0002f, 0.270f, 0.078f, 0.0006f, 0.272f, 0.078f, 0.0002f);
            // The pommel with its pointed end.
            Slab(s, HawkMap, 2, -0.108f, -0.0150f, 0.0052f, -0.108f, 0.0140f, 0.0052f, -0.120f, -0.0165f, 0.0052f, -0.120f, 0.0125f, 0.0052f,
                -0.129f, -0.0110f, 0.0040f, -0.129f, 0.0050f, 0.0040f);
            return s;
        }

        private static Shape HawkEdge()
        {
            Shape s = Flat(Steel, false);
            Slab(s, HawkMap, 2, 0.178f, -0.0620f, 0.0030f, 0.167f, -0.0690f, 0f, 0.200f, -0.0619f, 0.0030f, 0.194f, -0.0800f, 0f,
                0.226f, -0.0616f, 0.0030f, 0.224f, -0.0850f, 0f, 0.254f, -0.0611f, 0.0030f, 0.256f, -0.0830f, 0f, 0.287f, -0.0600f, 0.0030f, 0.297f, -0.0690f, 0f);
            return s;
        }

        private static Shape HawkGrip()
        {
            Shape s = Flat(Olive);
            Scale(s, (z, y) => new[] { -y, z }, 0.0125f, 0.0045f, -0.108f, -0.0145f, 0.0165f, -0.098f, -0.0165f, 0.0190f, -0.075f, -0.0155f, 0.0165f, -0.040f, -0.0155f, 0.0150f,
                0.000f, -0.0165f, 0.0165f, 0.030f, -0.0160f, 0.0170f, 0.052f, -0.0150f, 0.0160f, 0.062f, -0.0125f, 0.0125f);
            return s;
        }

        private static Shape HawkGrooves()
        {
            Shape s = Flat(Groove);
            for (int i = 0; i < 6; i++)
            {
                float z = -0.068f + i * 0.0165f;
                Slab(s, HawkMap, 2, z, -0.0095f, 0.0128f, z + 0.005f, -0.0095f, 0.0128f, z + 0.011f, 0.0100f, 0.0128f, z + 0.016f, 0.0100f, 0.0128f);
            }
            return s;
        }

        private static Shape HawkBolts()
        {
            Shape s = Flat(Steel, false);
            Screw(s, HawkMap, -0.088f, 0f, 0.0123f, 0.0058f);
            Screw(s, HawkMap, 0.046f, 0f, 0.0123f, 0.0058f);
            return s;
        }
    }
}

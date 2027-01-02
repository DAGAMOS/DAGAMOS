using System;
using System.Collections.Generic;

namespace MKVArsenal.Weapons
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
                     : px > 600 ? new[] { (572 - py) * 0.00098f, 0.110f + (632 - px) * 0.00113f } // guard
                     : new[] { (572 - py) * 0.00098f, 0.146f + (600 - px) * 0.00164f }; // blade, longer than in the picture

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

        // ----- The tomahawk, traced from the lower side view in your picture, enlarged 7 times. -----

        private static float[] HawkMap(float px, float py) => new[] { (345 - py) * 0.00036f, (890 - px) * 0.00036f };

        private const float HawkThick = 0.0036f;

        private static Shape HawkBody()
        {
            const float t = HawkThick;
            Shape s = Flat(Dark);
            // The horn on top, behind its sharpened front.
            Slab(s, HawkMap, 2, 172, 66, 0.0006f, 177, 66, 0.0006f, 156, 100, 0.0020f, 180, 100, 0.0020f, 134, 150, 0.0032f, 184, 150, 0.0032f,
                117, 195, t, 190, 195, t, 110, 215, t, 194, 215, t, 106, 228, t, 187, 228, t, 98, 246, t, 194, 246, t, 88, 262, t, 206, 262, t);
            // The window in the head: a straight bar in front of it, a curved web behind it.
            Slab(s, HawkMap, 2, 88, 262, t, 138, 262, t, 87, 275, t, 128, 275, t, 84, 360, t, 127, 360, t, 81, 440, t, 128, 440, t, 79, 455, t, 140, 455, t);
            Slab(s, HawkMap, 2, 138, 262, t, 206, 262, t, 160, 272, t, 216, 273, t, 172, 285, t, 232, 287, t, 185, 302, t, 232, 302, t, 203, 325, t, 232, 325, t,
                206, 345, t, 232, 345, t, 203, 368, t, 232, 368, t, 190, 385, t, 232, 385, t);
            Slab(s, HawkMap, 2, 190, 385, t, 292, 385, t, 180, 400, t, 250, 400, t, 168, 425, t, 226, 425, t, 160, 445, t, 215, 448, t, 140, 455, t, 214, 455, t);
            // Below the window, around the big round cut-out and out to the heel of the blade.
            Slab(s, HawkMap, 2, 79, 455, t, 214, 455, t, 78, 480, t, 218, 480, t, 77, 505, t, 237, 505, t, 76, 520, t, 264, 520, t);
            Slab(s, HawkMap, 6, 76, 520, t, 120, 520, t, 180, 520, t, 235, 520, t, 275, 520, t, 297, 520, t,
                74, 590, t, 125, 588, t, 180, 582, t, 235, 570, t, 285, 552, t, 313, 538, t);
            // The shaft: an upper and a lower rail that touch, except where the two slots are.
            var top = new List<float>();
            var low = new List<float>();
            void Rail(float x, float upper, float lower, float gap)
            {
                top.AddRange(new[] { x, upper, t, x, 335f - gap, t });
                low.AddRange(new[] { x, 335f + gap, t, x, lower, t });
            }
            Rail(232, 287, 385, 0);
            Rail(264, 287, 385, 0);
            Rail(268, 287, 385, 9);
            Rail(277, 287, 385, 15);
            for (int i = 0; i < 4; i++) // thumb notches
            {
                float x = 302 + i * 26, drop = i == 2 ? 20 : i == 3 ? 9 : i == 1 ? 1 : 0;
                Rail(x, 287, 385 + drop, 15);
                Rail(x + 3, 294, 385 + drop, 15);
                Rail(x + 11, 294, 385 + drop + (i == 1 ? 9 : i == 2 ? -4 : 0), 15);
                Rail(x + 14, 287, 385 + drop + (i == 1 ? 13 : i == 2 ? -5 : 0), i == 3 ? 12 : 15);
            }
            Rail(402, 287, 389, 0);
            Rail(440, 285, 384, 0);
            Rail(444, 285, 384, 9);
            Rail(453, 285, 384, 15);
            Rail(568, 281, 385, 15);
            Rail(577, 281, 386, 9);
            Rail(581, 281, 386, 0);
            Rail(620, 279, 393, 0);
            Rail(637, 277, 409, 0);
            Rail(655, 276, 415, 0);
            Rail(675, 276, 404, 0);
            Slab(s, HawkMap, 2, top.ToArray());
            Slab(s, HawkMap, 2, low.ToArray());
            // The steel inside the handle, ending in the lanyard loop and the pointed pommel.
            Slab(s, HawkMap, 2, 675, 274, t, 675, 404, t, 730, 273, t, 730, 383, t, 785, 269, t, 785, 399, t, 850, 265, t, 850, 400, t, 1000, 278, t, 1000, 393, t,
                1060, 289, t, 1060, 408, t, 1100, 296, t, 1100, 444, t, 1112, 298, t, 1112, 451, t, 1146, 303, t, 1146, 451, t, 1166, 316, t, 1166, 428, t,
                1186, 328, t, 1186, 404, t, 1192, 340, t, 1192, 385, t);
            float[] m = HawkMap(1188, 364);
            s.At(m[0], 0, m[1], 0, 0, -1, 1, 0, 0);
            s.Lathe(6, 0f, 0.0070f, 0.004f, 0.0070f, 0.0105f, 0.0008f, 0.0105f, 0f);
            return s.At(0, 0, 0, 0, 0, 1, 1, 0, 0);
        }

        private static Shape HawkEdge()
        {
            const float t = HawkThick;
            Shape s = Flat(Steel, false);
            // The chopping edge: from the long front point, in a shallow curve, back to the heel.
            Slab(s, HawkMap, 2, 74, 590, t, 66, 632, 0, 125, 588, t, 115, 642, 0, 180, 582, t, 180, 645, 0, 235, 570, t, 245, 638, 0,
                285, 552, t, 305, 619, 0, 313, 538, t, 358, 588, 0);
            // The sharpened front of the horn.
            Slab(s, HawkMap, 2, 174, 55, 0, 177, 66, 0.0006f, 168, 62, 0, 172, 66, 0.0006f, 140, 100, 0, 156, 100, 0.0020f, 113, 150, 0, 134, 150, 0.0032f,
                96, 200, 0, 117, 195, t, 92, 220, 0, 110, 215, t, 88, 246, 0.0010f, 98, 246, t, 88, 262, t, 88.2f, 262, t);
            return s;
        }

        private static Shape HawkGrip()
        {
            Shape s = Flat(Olive);
            Scale(s, HawkMap, 0.0125f, 13f, 612, 316, 346, 640, 279, 390, 655, 277, 410, 690, 276, 394, 730, 275, 379, 785, 271, 395, 850, 267, 396,
                930, 270, 391, 1000, 280, 389, 1050, 290, 402, 1090, 296, 418, 1110, 300, 420, 1150, 308, 388, 1160, 320, 368);
            return s;
        }

        private static Shape HawkGrooves()
        {
            Shape s = Flat(Groove);
            for (int i = 0; i < 5; i++)
            {
                float x = 843 + i * 46;
                Slab(s, HawkMap, 2, x - 6, 297 + i, 0.0128f, x + 6, 297 + i, 0.0128f, x - 52, 362, 0.0128f, x - 40, 362, 0.0128f);
            }
            return s;
        }

        private static Shape HawkBolts()
        {
            Shape s = Flat(Steel, false);
            Screw(s, HawkMap, 714, 329, 0.0123f, 0.0068f);
            Screw(s, HawkMap, 1073, 347, 0.0123f, 0.0068f);
            Screw(s, HawkMap, 1133, 428, 0.0034f, 0.0048f);
            return s;
        }
    }
}

using System;

namespace MKVArsenal.Weapons
{
    // What the gun, the ammo drum and the bullets look like, built from round parts, boxes and bars.
    public static class Models
    {
        public const float BarrelAxisY = 0.05f; // the barrels spin around this height
        public const float MuzzleZ = 1.02f;     // how far the barrel tips are from your right hand

        private const uint Steel = 0xFF6F747B, Light = 0xFF8C9198, Dark = 0xFF3A3B3E, Black = 0xFF08080A, Brass = 0xFFD9A441;

        // The spinning parts come last: everything from this place in the list on.
        public const int FirstSpinning = 2;

        public static Shape[] Gun() => new[] { Body(), Grips(), Barrels(), Bores() };

        private static Shape Body()
        {
            const float y = BarrelAxisY;
            var s = new Shape { Color = Steel };

            // The round housing, back to front, with stepped rings like a turned steel part.
            s.At(0, y, 0, 0, 0, 1, 0, 1, 0);
            s.Lathe(36,
                0.085f, 0, 0.085f, 0.058f, 0.100f, 0.066f, 0.118f, 0.066f, 0.118f, 0.076f, 0.140f, 0.080f,
                0.330f, 0.080f, 0.335f, 0.088f, 0.455f, 0.088f, 0.465f, 0.082f, 0.465f, 0.076f,
                0.490f, 0.076f, 0.500f, 0.070f, 0.500f, 0);
            s.Home();

            // Rivets and the carry handle, the same on both sides.
            for (int side = -1; side <= 1; side += 2)
            {
                Rivet(s, side, y, 0.080f, 35, 0.155f);
                Rivet(s, side, y, 0.080f, 35, 0.318f);
                Rivet(s, side, y, 0.080f, -8, 0.155f);
                Rivet(s, side, y, 0.080f, -8, 0.318f);

                // A round hinge on each side and an arm that leans forward.
                s.At(side * 0.082f, y + 0.035f, 0.395f, side, 0, 0, 0, 1, 0);
                s.Lathe(16, 0f, 0, 0f, 0.022f, 0.014f, 0.022f, 0.018f, 0.018f, 0.018f, 0.011f, 0.024f, 0.009f, 0.024f, 0);
                s.Bar(side * 0.093f, y + 0.035f, 0.395f, side * 0.068f, y + 0.158f, 0.440f, 0.010f, 0.022f);
                s.At(side * 0.062f, y + 0.158f, 0.440f, side, 0, 0, 0, 1, 0);
                s.Tube(0f, 0.014f, 0.017f, 14);
            }

            // Rear frame: one curved arm above your hand and one below it, holding the grip between them.
            s.Home();
            s.Sweep(12, y + 0.048f, 0.125f, 0.013f, 0.009f, y + 0.070f, 0.080f, 0.013f, 0.008f, y + 0.080f, 0.030f, 0.013f, 0.008f,
                y + 0.078f, -0.018f, 0.013f, 0.008f, y + 0.070f, -0.032f, 0.010f, 0.005f);
            s.Sweep(12, y - 0.050f, 0.125f, 0.011f, 0.007f, -0.045f, 0.072f, 0.011f, 0.006f, -0.080f, 0.020f, 0.012f, 0.006f,
                -0.088f, -0.030f, 0.014f, 0.006f, -0.088f, -0.060f, 0.012f, 0.005f);
            // Trigger housing under the top arm, and a thin guard that loops around the trigger.
            s.Sweep(12, 0.124f, 0.026f, 0.009f, 0.016f, 0.104f, 0.029f, 0.008f, 0.013f, 0.092f, 0.031f, 0.006f, 0.008f);
            s.Sweep(10, 0.116f, 0.070f, 0.006f, 0.0028f, 0.080f, 0.074f, 0.006f, 0.0028f, 0.050f, 0.066f, 0.006f, 0.0028f,
                0.034f, 0.042f, 0.006f, 0.0028f, 0.032f, 0.005f, 0.006f, 0.0028f);
            // Screws that hold the grip plates.
            for (int side = -1; side <= 1; side += 2)
            {
                s.At(side * 0.0140f, 0.078f, 0.001f, side, 0, 0, 0, 1, 0);
                s.Lathe(10, 0f, 0.0050f, 0.003f, 0.0045f, 0.004f, 0f);
                s.At(side * 0.0155f, -0.052f, -0.028f, side, 0, 0, 0, 1, 0);
                s.Lathe(10, 0f, 0.0050f, 0.003f, 0.0045f, 0.004f, 0f);
            }

            // The ammo drum hangs low on the left, tucked against the housing.
            s.At(DrumX, DrumY, DrumZ, 0, 0, 1, 0, 1, 0);
            Drum(s, 0.105f, 0.066f);
            return s;
        }

        private const float DrumX = 0.080f, DrumY = BarrelAxisY - 0.098f, DrumZ = 0.230f;

        // A ribbed drum lying along Z, centered on the current spot.
        private static void Drum(Shape s, float half, float r)
        {
            float rim = r + 0.006f;
            s.Lathe(24,
                -half, 0, -half, r * 0.30f, -half - 0.006f, r * 0.32f, -half - 0.006f, r * 0.55f, -half, r * 0.58f, -half, r * 0.80f,
                -half - 0.004f, r * 0.84f, -half - 0.004f, rim - 0.004f, -half, rim, -half + 0.022f, rim, -half + 0.022f, r,
                -half * 0.40f, r, -half * 0.40f, rim - 0.002f, -half * 0.24f, rim - 0.002f, -half * 0.24f, r,
                half * 0.24f, r, half * 0.24f, rim - 0.002f, half * 0.40f, rim - 0.002f, half * 0.40f, r,
                half - 0.022f, r, half - 0.022f, rim, half, rim, half + 0.004f, rim - 0.004f, half + 0.004f, r * 0.84f,
                half, r * 0.80f, half, r * 0.58f, half + 0.006f, r * 0.55f, half + 0.006f, r * 0.32f, half, r * 0.30f, half, 0);
        }

        private static void Rivet(Shape s, int side, float axisY, float r, float degreesUp, float z)
        {
            double a = degreesUp * Math.PI / 180;
            float c = side * (float)Math.Cos(a), h = (float)Math.Sin(a);
            s.At(c * (r - 0.001f), axisY + h * (r - 0.001f), z, c, h, 0, 0, 0, 1);
            s.Lathe(8, 0f, 0.0065f, 0.003f, 0.0055f, 0.0045f, 0f);
            s.Home();
        }

        // The dark parts: pistol grip, trigger, button and the roller on the carry handle.
        private static Shape Grips()
        {
            const float y = BarrelAxisY;
            var s = new Shape { Color = Dark, Rough = true };
            // The grip: narrow at the web of your thumb, fuller in the palm, flared and swept back at the bottom.
            s.Sweep(18, 0.126f, 0.004f, 0.013f, 0.015f, 0.100f, 0.003f, 0.014f, 0.017f, 0.070f, -0.002f, 0.015f, 0.017f,
                0.035f, -0.006f, 0.017f, 0.020f, 0.000f, -0.010f, 0.017f, 0.019f, -0.035f, -0.018f, 0.016f, 0.018f,
                -0.065f, -0.030f, 0.017f, 0.021f, -0.086f, -0.038f, 0.018f, 0.023f);
            // The trigger curls forward at the tip, where your finger pulls.
            s.Sweep(10, 0.098f, 0.032f, 0.0045f, 0.0050f, 0.080f, 0.031f, 0.0045f, 0.0045f, 0.064f, 0.034f, 0.0045f, 0.0040f,
                0.052f, 0.043f, 0.0040f, 0.0030f);

            s.At(0, y + 0.084f, 0.000f, 0, 1, 0, 0, 0, 1);                    // round button on top
            s.Lathe(14, 0f, 0.009f, 0.006f, 0.009f, 0.009f, 0.006f, 0.009f, 0f);
            s.At(-0.062f, y + 0.158f, 0.440f, 1, 0, 0, 0, 1, 0);              // roller you carry it by
            s.Lathe(18, 0f, 0, 0f, 0.015f, 0.124f, 0.015f, 0.124f, 0);
            return s.Home();
        }

        // Six barrels, three clamp rings and the front plate. Modeled around (0,0) so it spins in place,
        // then lifted to BarrelAxisY by the game code.
        private static Shape Barrels()
        {
            var s = new Shape { Color = Light, Spins = true };
            for (int i = 0; i < 6; i++)
            {
                Barrel(i, out float x, out float y);
                s.At(x, y, 0, 0, 0, 1, 0, 1, 0);
                s.Lathe(12, 0.495f, 0.0135f, 0.965f, 0.0135f);
                // The tip: out past the front plate, then back into the hole.
                s.Lathe(12, 0.995f, 0.0155f, MuzzleZ - 0.002f, 0.0155f, MuzzleZ, 0.0135f, MuzzleZ, 0.0085f, 0.995f, 0.0085f);
            }
            s.Home();
            s.Lathe(28, 0.958f, 0, 0.958f, 0.060f, 0.962f, 0.065f, 0.998f, 0.065f, 1.004f, 0.060f, 1.004f, 0); // front plate
            s.Lathe(28, 0.862f, 0, 0.862f, 0.061f, 0.884f, 0.061f, 0.884f, 0);                                 // thin ring
            s.Lathe(28, 0.718f, 0, 0.718f, 0.060f, 0.722f, 0.064f, 0.756f, 0.064f, 0.760f, 0.060f, 0.760f, 0); // wide ring
            s.Tube(0.495f, 0.960f, 0.016f, 10);                                                                // center rod
            return s;
        }

        // The black insides of the barrels and the hole in the middle of the front plate.
        private static Shape Bores()
        {
            var s = new Shape { Color = Black, Spins = true };
            for (int i = 0; i < 6; i++)
            {
                Barrel(i, out float x, out float y);
                s.At(x, y, 0, 0, 0, 1, 0, 1, 0);
                s.Lathe(12, 1.0120f, 0.0086f, 1.0120f, 0);
            }
            s.Home();
            s.Lathe(14, 1.0045f, 0.014f, 1.0055f, 0.013f, 1.0055f, 0);
            return s;
        }

        private static void Barrel(int i, out float x, out float y)
        {
            double a = Math.PI / 3 * i + Math.PI / 6;
            x = 0.041f * (float)Math.Cos(a);
            y = 0.041f * (float)Math.Sin(a);
        }

        // The spare drum you wear: same drum, with a handle.
        public static Shape[] AmmoBox()
        {
            var drum = new Shape { Color = Steel };
            drum.At(0, 0, 0, 0, 1, 0, 0, 0, 1);
            Drum(drum, 0.100f, 0.075f);
            drum.Home();
            // A bent handle on top.
            drum.Sweep(10, -0.052f, 0.070f, 0.009f, 0.005f, -0.048f, 0.098f, 0.009f, 0.005f, -0.030f, 0.112f, 0.009f, 0.005f,
                0.030f, 0.112f, 0.009f, 0.005f, 0.048f, 0.098f, 0.009f, 0.005f, 0.052f, 0.070f, 0.009f, 0.005f);
            return new[] { drum };
        }

        // One round, for when the game shows ammo in your hand.
        public static Shape[] Round() => new[]
        {
            new Shape { Color = Brass }.Lathe(8, -0.03f, 0, -0.03f, 0.0065f, 0.012f, 0.0065f, 0.018f, 0.0045f, 0.034f, 0),
        };

        // A bullet in flight: a thin streak of hot light, with a soft orange glow around a near-white core.
        public static Shape[] Tracer() => new[]
        {
            new Shape { Glows = true }.Streak(1.3f, 0.030f, 0xFF7A3208, 8).Streak(1.1f, 0.011f, 0xFFFFD890, 6),
        };
    }
}

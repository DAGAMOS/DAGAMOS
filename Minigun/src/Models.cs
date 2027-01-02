using System;

namespace Minigun
{
    // What the gun, the ammo box and the bullets look like, built from tubes and boxes.
    public static class Models
    {
        public const float BarrelAxisY = 0.035f; // the barrels spin around this height
        public const float MuzzleZ = 1.02f;      // how far the barrel tips are from your right hand

        private const uint Steel = 0xFF8A8D92, Dark = 0xFF45474B, Brass = 0xFFD9A441, Glow = 0xFFFFD070;

        // The spinning part comes last, so BarrelsIndex is its place in the list.
        public const int BarrelsIndex = 2;

        public static Shape[] Gun() => new[] { Body(), Belt(), Barrels() };

        private static Shape Body()
        {
            var s = new Shape { Color = Dark };
            float y = BarrelAxisY;
            s.Tube(0, y, 0.02f, 0.30f, 0.058f, 0.058f, 16);          // motor housing
            s.Tube(0, y, 0.30f, 0.36f, 0.064f, 0.050f, 16);          // collar the barrels come out of
            s.Tube(0, y, -0.06f, 0.02f, 0.036f, 0.050f, 14);         // rear cap
            s.Box(-0.018f, y - 0.035f, -0.30f, 0.018f, y + 0.01f, -0.05f); // stock
            s.Box(-0.022f, y - 0.085f, -0.33f, 0.022f, y + 0.03f, -0.30f); // shoulder plate
            s.Box(-0.014f, -0.11f, -0.02f, 0.014f, 0f, 0.025f);      // pistol grip
            s.Box(-0.016f, -0.09f, 0.27f, 0.016f, -0.01f, 0.31f);    // front grip
            s.Box(-0.010f, y + 0.055f, 0.06f, 0.010f, y + 0.085f, 0.085f); // carry handle, back post
            s.Box(-0.010f, y + 0.055f, 0.235f, 0.010f, y + 0.085f, 0.26f); // carry handle, front post
            s.Box(-0.012f, y + 0.085f, 0.05f, 0.012f, y + 0.105f, 0.27f);  // carry handle, bar
            s.Box(0.050f, y - 0.045f, 0.09f, 0.085f, y + 0.035f, 0.21f);   // ammo feeder on the right
            return s;
        }

        // A short ammo belt hanging from the feeder.
        private static Shape Belt()
        {
            var s = new Shape { Color = Brass };
            for (int i = 0; i < 7; i++)
            {
                float y = BarrelAxisY - 0.055f - i * 0.018f;
                float x = 0.072f + 0.012f * (float)Math.Sin(i * 0.5);
                s.Tube(x, y, 0.105f, 0.165f, 0.0065f, 0.0065f, 6);
                s.Tube(x, y, 0.165f, 0.190f, 0.0055f, 0.0015f, 6);
            }
            return s;
        }

        // Six barrels in a ring. Modeled around (0,0) so it can spin in place, then lifted to BarrelAxisY.
        private static Shape Barrels()
        {
            var s = new Shape { Color = Steel };
            for (int i = 0; i < 6; i++)
            {
                double a = Math.PI / 3 * i;
                float x = 0.030f * (float)Math.Cos(a), y = 0.030f * (float)Math.Sin(a);
                s.Tube(x, y, 0.34f, MuzzleZ, 0.0105f, 0.0105f, 8);
            }
            s.Tube(0, 0, 0.34f, 0.97f, 0.012f, 0.012f, 8);    // center rod
            s.Tube(0, 0, 0.58f, 0.605f, 0.046f, 0.046f, 16);  // clamp rings
            s.Tube(0, 0, 0.93f, 0.965f, 0.046f, 0.046f, 16);
            return s;
        }

        public static Shape[] AmmoBox()
        {
            var box = new Shape { Color = Dark };
            box.Box(-0.06f, -0.10f, -0.12f, 0.06f, 0.10f, 0.10f);
            box.Box(-0.065f, -0.105f, 0.10f, 0.065f, 0.105f, 0.12f); // lid
            var rounds = new Shape { Color = Brass };
            for (int i = 0; i < 5; i++)
            {
                rounds.Tube(-0.04f + i * 0.02f, 0f, 0.12f, 0.155f, 0.0065f, 0.0065f, 6);
                rounds.Tube(-0.04f + i * 0.02f, 0f, 0.155f, 0.175f, 0.0055f, 0.0015f, 6);
            }
            return new[] { box, rounds };
        }

        // A bright streak. Same at both ends, so it doesn't matter which end the game puts first.
        public static Shape[] Bullet() => new[]
        {
            new Shape { Color = Glow }.Box(-0.006f, -0.006f, -0.15f, 0.006f, 0.006f, 0.15f),
        };
    }
}

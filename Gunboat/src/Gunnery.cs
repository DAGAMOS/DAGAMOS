using System;

namespace Gunboat
{
    // The math of aiming, as plain numbers. Knows nothing about the game, so tests/ can check it.
    public static class Gunnery
    {
        public const float Gravity = 9.806f;
        public const float MaxUp = 0.65f, MaxDown = -0.16f;   // how far the barrels tip, in radians
        public const float BlockedFrom = 2.45f;               // turned further than this, the cabin is in the way
        private const float TurnSpeed = 1.5f, TipSpeed = 0.8f; // radians per second

        // How steeply to shoot (radians, up is positive) to hit something "distance" away and "height" higher.
        // friction: how much the air slows a shell, as the game counts it. Returns false if it is out of range.
        public static bool Elevation(float distance, float height, float speed, float friction, out float angle)
        {
            float low = -1.2f, high = 0.75f;
            angle = (float)Math.Atan2(height, distance);
            if (HeightAt(distance, high, speed, friction) < height)
            {
                return false;
            }
            for (int i = 0; i < 18; i++)
            {
                angle = (low + high) / 2f;
                if (HeightAt(distance, angle, speed, friction) < height)
                {
                    low = angle;
                }
                else
                {
                    high = angle;
                }
            }
            return true;
        }

        // Follows a shell in small steps until it is "distance" away.
        private static float HeightAt(float distance, float angle, float speed, float friction)
        {
            const float Step = 0.02f;
            float x = 0f, z = 0f, vx = speed * (float)Math.Cos(angle), vz = speed * (float)Math.Sin(angle);
            for (int i = 0; i < 900; i++)
            {
                float drag = friction * (float)Math.Sqrt(vx * vx + vz * vz);
                float nx = vx - drag * vx * Step, nz = vz - (drag * vz + Gravity) * Step;
                float dx = (vx + nx) / 2f * Step, dz = (vz + nz) / 2f * Step;
                if (x + dx >= distance)
                {
                    return z + dz * (distance - x) / dx;
                }
                x += dx;
                z += dz;
                vx = nx;
                vz = nz;
                if (vx < 1f)
                {
                    break;
                }
            }
            return float.MinValue;
        }

        // Turns the turret a bit further toward where it should point. It never turns across the cabin, but goes around the front.
        public static void Follow(ref float turn, ref float tip, float wantedTurn, float wantedTip, float dt)
        {
            wantedTurn = Driving.Clamp(wantedTurn, BlockedFrom);
            turn += Driving.Clamp(wantedTurn - turn, TurnSpeed * dt);
            wantedTip = Math.Max(MaxDown, Math.Min(MaxUp, wantedTip));
            tip += Driving.Clamp(wantedTip - tip, TipSpeed * dt);
        }

        public static bool OnTarget(float turn, float tip, float wantedTurn, float wantedTip) =>
            Math.Abs(turn - wantedTurn) < 0.05f && Math.Abs(tip - wantedTip) < 0.05f;
    }
}

using System;

namespace Gunboat
{
    // How the engine pushes and turns the boat, as plain numbers. Knows nothing about the game, so tests/ can check it.
    public static class Driving
    {
        public const float ReverseShare = 0.4f;        // backward top speed, as a share of the forward one
        private const float Acceleration = 5.5f, Braking = 7f, Coasting = 0.6f;
        private const float TurnRate = 0.50f, TurnPush = 1.1f;

        // How hard to push forward (negative: backward), in meters per second, per second.
        // throttle: 1 = forward, 0 = nothing pressed, -1 = back. speed: how fast it goes forward now.
        public static float Push(int throttle, float speed, float topSpeed, bool stop)
        {
            if (stop)
            {
                return Clamp(-speed * 2f, Braking);
            }
            if (throttle == 0)
            {
                return Clamp(-speed, Coasting); // let it glide
            }
            float goal = throttle > 0 ? topSpeed : -topSpeed * ReverseShare;
            bool braking = speed * throttle < 0f; // still going the other way
            return Clamp((goal - speed) * 1.5f, braking ? Braking : Acceleration);
        }

        // How hard to turn to the left (negative: right), in radians per second, per second.
        // rudder: -1 = left key, 1 = right key. turning: how fast it turns left now.
        public static float Turn(float rudder, float speed, float turning)
        {
            // Without speed there is hardly any water flowing past the rudders. Backward, they work the other way around.
            float grip = Math.Min(1f, 0.25f + Math.Abs(speed) / 7f) * (speed < -0.5f ? -1f : 1f);
            float goal = -Clamp(rudder, 1f) * TurnRate * grip;
            return Clamp((goal - turning) * 3f, TurnPush);
        }

        // How much of the engine's push arrives. The propellers lose their grip little by little when waves lift the boat.
        public static float Grip(float submerged) => Math.Max(0f, Math.Min(1f, (submerged - 0.1f) / 0.4f));

        // The push may only change this quickly (meters per second, per second, per second), so the boat doesn't jerk.
        public static float Ease(float now, float wanted, float dt) => now + Clamp(wanted - now, 14f * dt);

        // The faster the boat, the more often waves hit it. These hold it steadier then: how hard to work against
        // bobbing up and down and against rocking, and how hard to turn it level again. calm: the slider, 1 = normal.
        public static void Steady(float speed, float calm, out float bobbing, out float rocking, out float level)
        {
            float fast = Math.Min(1f, Math.Abs(speed) / 12f);
            bobbing = (0.8f + 4.2f * fast) * calm;
            rocking = (1f + 5f * fast) * calm;
            level = 5f * fast * calm;
        }

        public static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));
    }
}

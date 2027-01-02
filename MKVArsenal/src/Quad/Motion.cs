using System;

namespace MKVArsenal.Quad
{
    // The moving parts as plain numbers: how far the wheels have rolled, how far they are steered, how the body leans.
    // Like ModelFile, this knows nothing about the game, so tests/ can check it.
    public class Motion
    {
        public float Roll;      // how far the wheels have turned, in radians
        public float Steer;     // radians, positive = left
        public float LeanSide;  // the body leans out of corners, positive = right side down
        public float LeanBack;  // nose up when speeding up, down when braking
        public float Speed;     // smoothed forward speed in meters per second

        private const float MaxSteer = 0.5f;
        private float _heading;
        private bool _started;

        // forward: how far it moved this frame, in meters. heading: which way it points, in radians. size: how big it is drawn.
        public void Update(float dt, float forward, float heading, float size)
        {
            if (dt <= 0f)
            {
                return;
            }
            if (!_started || Math.Abs(forward) > 5f) // just appeared, or was moved by the game
            {
                _started = true;
                _heading = heading;
                Speed = 0f;
                return;
            }
            float turn = heading - _heading;
            turn -= (float)(2 * Math.PI * Math.Round(turn / (2 * Math.PI))); // the short way around
            _heading = heading;

            float before = Speed;
            Speed = Follow(Speed, forward / dt, dt, 10f);
            Roll = (float)((Roll + forward / (ModelFile.WheelRadius * size)) % (2 * Math.PI));

            // How far real wheels would be turned to drive this curve. Exaggerated a little so that you can see it.
            float turnRate = turn / dt;
            float curve = turnRate * 2f * ModelFile.AxleY * size / Math.Max(Math.Abs(Speed), 2f);
            float wanted = (float)Math.Atan(curve * 1.5f) * (Speed < -0.3f ? -1f : 1f);
            Steer = Follow(Steer, Clamp(wanted, MaxSteer), dt, 9f);

            LeanSide = Follow(LeanSide, Clamp(turnRate * Speed * 0.006f, 0.09f), dt, 6f);
            LeanBack = Follow(LeanBack, Clamp((Speed - before) / dt * 0.008f, 0.07f), dt, 5f);
        }

        // Moves a value toward its goal, equally fast at any frame rate.
        public static float Follow(float value, float goal, float dt, float pace) => goal + (value - goal) * (float)Math.Exp(-pace * dt);

        public static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));

        // Which of the eight engine sounds fits a speed.
        public static int EngineStep(float speed, float topSpeed) =>
            Math.Max(0, Math.Min(7, (int)Math.Round(7f * Math.Sqrt(Math.Abs(speed) / Math.Max(topSpeed, 1f)))));
    }
}

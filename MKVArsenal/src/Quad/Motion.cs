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
        private float _heading, _slowSpeed, _turnRate;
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
                Speed = _slowSpeed = _turnRate = 0f;
                return;
            }
            float turn = heading - _heading;
            turn -= (float)(2 * Math.PI * Math.Round(turn / (2 * Math.PI))); // the short way around
            _heading = heading;

            // Frames never take exactly equally long, so the raw numbers shake. Everything you see uses calmed ones.
            Speed = Follow(Speed, forward / dt, dt, 8f);
            _slowSpeed = Follow(_slowSpeed, Speed, dt, 2.5f);
            _turnRate = Follow(_turnRate, turn / dt, dt, 7f);
            Roll = (float)((Roll + forward / (ModelFile.WheelRadius * size)) % (2 * Math.PI));

            // How far real wheels would be turned to drive this curve. Exaggerated a little so that you can see it.
            float curve = _turnRate * 2f * ModelFile.AxleY * size / Math.Max(Math.Abs(Speed), 2f);
            float wanted = (float)Math.Atan(curve * 1.5f) * (Speed < -0.3f ? -1f : 1f);
            Steer = Follow(Steer, Clamp(wanted, MaxSteer), dt, 7f);

            LeanSide = Follow(LeanSide, Clamp(_turnRate * Speed * 0.005f, 0.07f), dt, 4f);
            LeanBack = Follow(LeanBack, Clamp((Speed - _slowSpeed) * 0.012f, 0.05f), dt, 4f);
        }

        // Moves a value toward its goal, equally fast at any frame rate.
        public static float Follow(float value, float goal, float dt, float pace) => goal + (value - goal) * (float)Math.Exp(-pace * dt);

        public static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));

        // Braking: the speed that is still allowed, one frame later. strength is in meters per second, per second.
        public static float BrakeTo(float speed, float allowed, float strength, float dt) =>
            Math.Max(0.3f, Math.Min(speed, allowed) - strength * dt);

        // How hard to push back when the quad is faster than allowed. Never more than its own speed, so that it can't be thrown backward.
        public static float BrakePush(float speed, float allowed) => Math.Max(0f, Math.Min((speed - allowed) * 20f, speed));

        // Which of the eight engine sounds fits a speed.
        public static int EngineStep(float speed, float topSpeed) =>
            Math.Max(0, Math.Min(7, (int)Math.Round(7f * Math.Sqrt(Math.Abs(speed) / Math.Max(topSpeed, 1f)))));
    }
}

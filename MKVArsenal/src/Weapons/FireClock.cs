using System;

namespace MKVArsenal.Weapons
{
    // Decides how many bullets are due each frame. Has no game code in it, so tests/ can check it.
    public class FireClock
    {
        private const int MaxPerFrame = 6; // after a lag spike, don't dump a wall of bullets

        private float _owed;

        public float Heat { get; private set; } // seconds the trigger has been held

        public void Reset()
        {
            Heat = 0f;
            _owed = 0f;
        }

        // Call every frame while the trigger is held. dt is how long the frame took, in seconds.
        public int Tick(float dt, float spinUp, float perSecond)
        {
            Heat += dt;
            if (Heat < spinUp)
            {
                return 0;
            }
            _owed += Math.Min(dt, Heat - spinUp) * perSecond; // only count time after the spin-up
            int due = Math.Min((int)_owed, MaxPerFrame);
            _owed = Math.Min(_owed - due, 1f);
            return due;
        }
    }
}

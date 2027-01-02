using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;

namespace Gunboat
{
    // The diesel: short recordings at five speeds, each started a little before the last one fades out.
    public class EngineSound
    {
        public const int Steps = 5;
        // Each clip lasts 1.75 s and fades in and out over 0.25 s (see tools/make_sounds.py).
        private const float NextAfter = 1.5f, ClipLength = 1.85f;

        private readonly Scene _scene;
        private readonly List<(SoundEvent Event, float Until)> _playing = new List<(SoundEvent, float)>();
        private float _next;

        public EngineSound(Scene scene) => _scene = scene;

        public void Update(float now, bool on, Vec3 place, float speed, float topSpeed)
        {
            for (int i = _playing.Count - 1; i >= 0; i--)
            {
                SoundEvent sound = _playing[i].Event;
                if (now <= _playing[i].Until && sound.IsValid)
                {
                    sound.SetPosition(place);
                    continue;
                }
                if (sound.IsValid)
                {
                    sound.Stop();
                }
                _playing.RemoveAt(i);
            }
            if (!on || now < _next)
            {
                return;
            }
            _next = now + NextAfter;
            int step = Math.Min(Steps - 1, (int)Math.Round((Steps - 1) * Math.Min(1f, speed / Math.Max(topSpeed, 1f))));
            int id = SoundEvent.GetEventIdFromString("gunboat/engine_" + step);
            SoundEvent next = id >= 0 ? SoundEvent.CreateEvent(id, _scene) : null;
            if (next != null && next.IsValid)
            {
                next.PlayInPosition(place);
                _playing.Add((next, now + ClipLength));
            }
        }

        public void Stop()
        {
            foreach ((SoundEvent sound, float _) in _playing)
            {
                if (sound.IsValid)
                {
                    sound.Stop();
                }
            }
            _playing.Clear();
        }
    }
}

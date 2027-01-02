using System.Collections.Generic;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace MKVArsenal.Quad
{
    // The engine: short recordings at eight speeds, each started a little before the last one fades out.
    public class EngineSound
    {
        // Each clip lasts 1.25 s and fades in and out over 0.25 s (see tools/make_sounds.py).
        private const float NextAfter = 1f, ClipLength = 1.35f, StartLength = 0.85f;

        private class Playing
        {
            public SoundEvent Event;
            public float Until;
        }

        private readonly Scene _scene;
        private readonly List<Playing> _playing = new List<Playing>();
        private bool _running;
        private float _next;

        public EngineSound(Scene scene) => _scene = scene;

        public void Update(float now, bool on, Vec3 place, float speed, Agent mount)
        {
            for (int i = _playing.Count - 1; i >= 0; i--)
            {
                if (now > _playing[i].Until || !_playing[i].Event.IsValid)
                {
                    End(_playing[i]);
                    _playing.RemoveAt(i);
                }
                else
                {
                    _playing[i].Event.SetPosition(place);
                }
            }
            if (!on)
            {
                _running = false;
                return;
            }
            if (!_running)
            {
                _running = true;
                _next = now + StartLength;
                Start("quadbike/start", now, place);
            }
            else if (now >= _next)
            {
                _next = now + NextAfter;
                Start("quadbike/engine_" + Motion.EngineStep(speed, mount.GetMaximumForwardUnlimitedSpeed()), now, place);
            }
        }

        private void Start(string name, float now, Vec3 place)
        {
            int id = SoundEvent.GetEventIdFromString(name);
            SoundEvent sound = id >= 0 ? SoundEvent.CreateEvent(id, _scene) : null;
            if (sound == null || !sound.IsValid)
            {
                return;
            }
            sound.PlayInPosition(place);
            _playing.Add(new Playing { Event = sound, Until = now + ClipLength });
        }

        private static void End(Playing playing)
        {
            if (playing.Event.IsValid)
            {
                playing.Event.Stop();
            }
        }

        public void Stop()
        {
            _playing.ForEach(End);
            _playing.Clear();
            _running = false;
        }

        public static void PlayOnce(string name, Vec3 place)
        {
            int id = SoundEvent.GetEventIdFromString(name);
            if (id >= 0)
            {
                Mission.Current?.MakeSound(id, place, false, true, -1, -1);
            }
        }
    }
}

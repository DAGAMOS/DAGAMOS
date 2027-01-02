using System;
using NavalDLC.Missions.Objects;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Gunboat
{
    // The twin cannons of one boat: turning, aiming, recoil.
    public class Turret
    {
        private readonly MissionShip _ship;
        private readonly Dress.Parts _parts;
        private readonly float[] _recoil = new float[2];
        private float _turn, _tip = 0.06f;            // where the turret points now: to the left, and up
        private float _wantedTurn, _wantedTip = 0.06f;
        private Vec3 _exact;                          // the perfect direction for the target, in the world
        private bool _hasTarget, _inRange;
        private int _next;                            // which barrel fires next
        private float _readyAt;

        public Turret(MissionShip ship, Dress.Parts parts)
        {
            _ship = ship;
            _parts = parts;
        }

        public bool Ready(float now) => now >= _readyAt;
        public bool OnTarget => _hasTarget && _inRange && Gunnery.OnTarget(_turn, _tip, _wantedTurn, _wantedTip);

        public void AimAt(Vec3 target, float shellSpeed, float friction)
        {
            MatrixFrame ship = _ship.GlobalFrame;
            MatrixFrame gun = Dress.GunFrame(_turn, _tip, _next == 0 ? -1 : 1, 0f);
            Vec3 from = ship.TransformToParent(gun.origin + gun.rotation.f * ModelFile.Muzzle);
            Vec3 way = target - from;
            float flat = way.AsVec2.Length;
            if (flat < 1f)
            {
                return;
            }
            _inRange = Gunnery.Elevation(flat, way.z, shellSpeed, friction, out float angle);
            float cos = (float)Math.Cos(angle);
            _exact = new Vec3(way.x / flat * cos, way.y / flat * cos, (float)Math.Sin(angle));
            Vec3 seen = ship.rotation.TransformToLocal(in _exact);
            _wantedTurn = (float)Math.Atan2(-seen.x, seen.y);
            _wantedTip = (float)Math.Asin(Math.Max(-1f, Math.Min(1f, seen.z)));
            _hasTarget = true;
        }

        // Nobody at the guns: back to pointing ahead.
        public void Rest()
        {
            _hasTarget = false;
            _wantedTurn = 0f;
            _wantedTip = 0.06f;
        }

        // Takes the next barrel. Returns where the shell starts and where it goes.
        public void Fire(float now, float reload, out Vec3 muzzle, out Vec3 direction)
        {
            MatrixFrame ship = _ship.GlobalFrame;
            MatrixFrame gun = Dress.GunFrame(_turn, _tip, _next == 0 ? -1 : 1, 0f);
            muzzle = ship.TransformToParent(gun.origin + gun.rotation.f * (ModelFile.Muzzle + 0.3f));
            direction = _exact;
            _recoil[_next] = 0.45f;
            _next = 1 - _next;
            _readyAt = now + reload;
        }

        public void Show(float dt)
        {
            Gunnery.Follow(ref _turn, ref _tip, _wantedTurn, _wantedTip, dt);
            for (int i = 0; i < 2; i++)
            {
                _recoil[i] *= (float)Math.Exp(-5f * dt); // the springs push the barrels out again
            }
            Dress.Aim(_parts, _turn, _tip, _recoil[0], _recoil[1]);
        }
    }
}

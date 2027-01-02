using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace MKVArsenal.Quad
{
    // A horse slows down gently. Pulling back on a quad should stop it, so this helps while you hold "back".
    public class Brakes
    {
        private const float MinSpeed = 0.4f;

        private Agent _rider;         // who is braking now, or null
        private float _usualLimit;    // the speed limit this rider had before
        private float _allowed;       // how fast the quad may still be

        public void Update(float dt, Agent mount, float strength)
        {
            Agent rider = mount.RiderAgent;
            bool pulling = rider != null && rider.IsActive() && rider.IsMainAgent && rider.MovementInputVector.y < -0.1f;
            Vec3 forward = mount.Frame.rotation.f;
            float speed = Vec3.DotProduct(mount.GetRealGlobalVelocity(), forward);
            if (!pulling || speed < MinSpeed || !mount.IsOnLand())
            {
                Release();
                return;
            }
            if (_rider != rider)
            {
                Release();
                _rider = rider;
                _usualLimit = rider.GetMaximumSpeedLimit();
                _allowed = speed;
            }
            _allowed = Motion.BrakeTo(speed, _allowed, strength, dt);
            // Tell the game how fast it may go, and push back if it doesn't slow down that quickly by itself.
            rider.SetMaximumSpeedLimit(_allowed, false);
            Vec3 push = forward * -Motion.BrakePush(speed, _allowed);
            mount.AddAcceleration(in push);
        }

        public void Release()
        {
            if (_rider != null && _rider.IsActive())
            {
                _rider.SetMaximumSpeedLimit(_usualLimit, false);
            }
            _rider = null;
        }
    }
}

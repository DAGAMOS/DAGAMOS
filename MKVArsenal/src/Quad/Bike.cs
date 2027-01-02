using System;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace MKVArsenal.Quad
{
    // One quad bike in a battle or town: follows its invisible horse and moves the wheels, handlebars and body.
    public class Bike
    {
        public const float BackToSeat = 0.02f;            // the seat is this much above the horse's back bone
        private const float PelvisToSeat = 0.11f;         // and this much below the middle of the rider's hips
        private const float MaxStep = 0.7f;               // ignore ground that is further up or down than this (walls, holes)
        private const float DustEvery = 0.14f;

        public readonly Agent Mount;
        public bool Wrecked { get; private set; }
        public bool Gone { get; private set; }

        private readonly Scene _scene;
        private readonly Motion _motion = new Motion();
        private readonly EngineSound _engine;
        private readonly Brakes _brakes = new Brakes();
        // The parts: body, handlebars, then the wheels front left, front right, rear left, rear right.
        private static readonly int[] Groups = { ModelFile.Body, ModelFile.Steering, ModelFile.Wheel, ModelFile.Wheel, ModelFile.Wheel, ModelFile.Wheel };
        private readonly GameEntity[] _parts = new GameEntity[6];
        private readonly MetaMesh[] _models = new MetaMesh[6];
        private GameEntity _smoke;

        private readonly float[] _ground = new float[4]; // how far the ground at each wheel is above the middle
        private Vec3 _seat;           // where the seat is, measured from the horse: right, forward, up
        private bool _seated;         // measured from a real rider, not guessed
        private float _bounce, _size, _pitch, _roll;
        private Vec3 _last;
        private bool _hasLast;
        private float _nextDust;
        private float _age;
        private bool _described;

        private Agent _holder;        // whose hands are on the handlebars
        private Mat3 _leftHand, _rightHand;
        private float _sitting;       // seconds the same rider has sat calmly

        public static float SizeFor(float seatHeight) => Math.Max(0.9f, Math.Min(1.35f, seatHeight / ModelFile.SeatZ));

        public Bike(Agent mount, Scene scene)
        {
            Mount = mount;
            _scene = scene;
            _engine = new EngineSound(scene);
            float horse = mount.AgentScale > 0.1f ? mount.AgentScale : 0.72f;
            _seat = new Vec3(0f, 0.05f * horse, 1.36f * horse + BackToSeat);
            _size = SizeFor(_seat.z);

            // The parts stand on their own in the world. (v1.1.1 hung them on the hidden horse, and the game drew neither.)
            for (int i = 0; i < _parts.Length; i++)
            {
                _models[i] = Models.Part(Groups[i]);
                _parts[i] = GameEntity.CreateEmpty(_scene);
                _parts[i].AddMultiMesh(_models[i]);
            }
        }

        private void RemoveParts()
        {
            foreach (GameEntity part in _parts)
            {
                part.Remove(0);
            }
        }

        public void Update(float dt, float now, Settings settings, bool audible)
        {
            if (Gone || Wrecked || dt <= 0f || Mount.AgentVisuals == null || !Mount.AgentVisuals.IsValid())
            {
                return;
            }
            MatrixFrame horse = Mount.AgentVisuals.GetGlobalFrame();
            Vec3 middle = horse.origin, up = new Vec3(0f, 0f, 1f);
            Vec3 forward = horse.rotation.f;
            forward.z = 0f;
            if (forward.LengthSquared < 1e-6f)
            {
                return;
            }
            forward.Normalize();
            var right = new Vec3(forward.y, -forward.x, 0f);

            float moved = _hasLast ? Vec3.DotProduct(middle - _last, forward) : 0f;
            _last = middle;
            _hasLast = true;
            _motion.Update(dt, moved, (float)Math.Atan2(forward.y, forward.x), _size);

            Agent rider = Mount.RiderAgent;
            bool riding = rider != null && rider.IsActive();
            MeasureSeat(dt, riding ? rider : null, middle, right, forward);

            // The quad's own middle, so that its seat ends up under the rider.
            float adjust = settings.SeatHeight;
            Vec3 center = middle + forward * (_seat.y - ModelFile.SeatY * _size);
            bool flying = !Mount.IsOnLand();
            FeelGround(dt, center, right, forward, flying);

            // Tilt with the ground under the wheels.
            float front = (_ground[0] + _ground[1]) / 2f, rear = (_ground[2] + _ground[3]) / 2f;
            float leftSide = (_ground[0] + _ground[2]) / 2f, rightSide = (_ground[1] + _ground[3]) / 2f;
            _pitch = Motion.Follow(_pitch, (float)Math.Atan((front - rear) / (2f * ModelFile.AxleY * _size)), dt, 7f);
            _roll = Motion.Follow(_roll, (float)Math.Atan((rightSide - leftSide) / (2f * ModelFile.TrackX * _size)), dt, 7f);
            Mat3 wheelBase = Tilt(right, forward, up, _pitch, _roll);
            Mat3 bodyTilt = Tilt(right, forward, up, _pitch + _motion.LeanBack, _roll - _motion.LeanSide);

            // The body stays calm and only hints at the rider's bouncing; the wheels stay on the ground.
            float lift = Motion.Clamp(_seat.z - ModelFile.SeatZ * _size, 0.12f) + _bounce + adjust;
            // Tilting moves the seat a little; take that back out, because the rider doesn't tilt along.
            Vec3 tilted = bodyTilt.f * (ModelFile.SeatY * _size) + bodyTilt.u * (ModelFile.SeatZ * _size);
            lift += ModelFile.SeatZ * _size - tilted.z;
            Place(0, center + up * lift, bodyTilt);

            Vec3 pivot = center + up * lift + bodyTilt.f * (ModelFile.PivotY * _size) + bodyTilt.u * (ModelFile.PivotZ * _size);
            Mat3 bars = Turn(bodyTilt, _motion.Steer * 0.8f);
            Place(1, pivot, bars);

            for (int i = 0; i < 4; i++)
            {
                int side = i % 2 == 0 ? -1 : 1, end = i < 2 ? 1 : -1;
                Vec3 hub = center + wheelBase.s * (side * ModelFile.TrackX * _size) + wheelBase.f * (end * ModelFile.AxleY * _size);
                hub.z = middle.z + _ground[i] + ModelFile.WheelRadius * _size;
                Mat3 turned = end > 0 ? Turn(wheelBase, _motion.Steer) : wheelBase;
                // Rolling forward takes the top of the wheel forward.
                float cos = (float)Math.Cos(_motion.Roll), sin = (float)Math.Sin(_motion.Roll);
                Vec3 f = turned.f * cos - turned.u * sin, u = turned.u * cos + turned.f * sin;
                Place(2 + i, hub, new Mat3(turned.s * side, f * side, u));
            }

            HoldBars(dt, riding && settings.HandsOnBars ? rider : null, pivot, bars, right, forward);
            _engine.Update(now, riding && audible && settings.EngineSound, center + up * 0.5f, _motion.Speed, Mount);
            if (Math.Abs(_motion.Speed) > 5f && !flying && now >= _nextDust)
            {
                _nextDust = now + DustEvery;
                int wheel = MBRandom.NondeterministicRandomInt % 2 == 0 ? 2 : 3;
                Vec3 spot = center - forward * (ModelFile.AxleY * _size) + right * ((wheel == 2 ? -1 : 1) * ModelFile.TrackX * _size);
                spot.z = middle.z + _ground[wheel];
                Mission.Current?.AddParticleSystemBurstByName("psys_game_hoof_default_col_s", new MatrixFrame(new Mat3(right, forward, up), spot), false);
            }
            DropArrows();
            Describe(dt);
        }

        // One line in the game's log, a few seconds into the battle, in case the quad can't be seen.
        private void Describe(float dt)
        {
            _age += dt;
            if (_described || _age < 3f)
            {
                return;
            }
            _described = true;
            GameEntity body = _parts[0];
            TaleWorlds.Library.Debug.Print($"[MKVArsenal] quad: {_models[0].MeshCount} pieces, has data {_models[0].HasVertexBufferOrEditDataOrPackageItem()}, "
                + $"visible {body.IsVisibleIncludeParents()}, size {_size:0.00}, {body.GetGlobalFrame().origin.Distance(Mount.Position):0.00} m from its mount");
        }

        // Finds out where the rider really sits. The slow part sets the seat; a little of the quick rest becomes the suspension's bounce.
        // (Up to v1.1.0 all of it did, so the whole quad shook to the rhythm of a galloping horse.)
        private void MeasureSeat(float dt, Agent rider, Vec3 middle, Vec3 right, Vec3 forward)
        {
            float bounce = 0f;
            if (rider != null && rider.AgentVisuals != null && rider.AgentVisuals.IsValid() && rider.Monster.PelvisBoneIndex >= 0 && !GettingOnOrOff(rider))
            {
                Vec3 hips = rider.AgentVisuals.GetGlobalFrame().TransformToParent(rider.GetBoneEntitialFrame(rider.Monster.PelvisBoneIndex, true).origin) - middle;
                var now = new Vec3(0f, Vec3.DotProduct(hips, forward), hips.z - PelvisToSeat);
                if (now.z > 0.55f && now.z < 1.9f && Math.Abs(now.y) < 0.9f && Math.Abs(Vec3.DotProduct(hips, right)) < 0.6f)
                {
                    float pace = _seated ? 0.4f : 6f;
                    _seat.y = Motion.Follow(_seat.y, now.y, dt, pace);
                    _seat.z = Motion.Follow(_seat.z, now.z, dt, pace);
                    _seated |= Math.Abs(_seat.z - now.z) < 0.01f;
                    _size = Motion.Follow(_size, SizeFor(_seat.z), dt, pace);
                    // Standing still, the hidden horse shifts about; a parked quad shouldn't.
                    bounce = (now.z - _seat.z) * Math.Min(1f, Math.Abs(_motion.Speed) / 2.5f) * 0.12f;
                }
            }
            _bounce = Motion.Follow(_bounce, Motion.Clamp(bounce, 0.02f), dt, 8f);
        }

        private void FeelGround(float dt, Vec3 center, Vec3 right, Vec3 forward, bool flying)
        {
            for (int i = 0; i < 4; i++)
            {
                float height = 0f;
                if (!flying)
                {
                    Vec3 spot = center + right * ((i % 2 == 0 ? -1 : 1) * ModelFile.TrackX * _size) + forward * ((i < 2 ? 1 : -1) * ModelFile.AxleY * _size);
                    height = _scene.GetGroundHeightAtPosition(spot + new Vec3(0f, 0f, MaxStep)) - center.z;
                    if (!(Math.Abs(height) <= MaxStep))
                    {
                        height = 0f;
                    }
                }
                _ground[i] = Motion.Follow(_ground[i], height, dt, 10f);
            }
        }

        // Keeps the rider's hands on the grips while they hold no weapon or shield.
        private void HoldBars(float dt, Agent rider, Vec3 pivot, Mat3 bars, Vec3 right, Vec3 forward)
        {
            bool calm = rider != null && !GettingOnOrOff(rider) && rider.GetPrimaryWieldedItemIndex() == EquipmentIndex.None
                && rider.GetOffhandWieldedItemIndex() == EquipmentIndex.None;
            if (!calm || (_holder != null && _holder != rider))
            {
                LetGo();
                return;
            }
            if (_holder == null)
            {
                _sitting += dt;
                sbyte leftBone = rider.Monster.OffHandBoneIndex, rightBone = rider.Monster.MainHandBoneIndex;
                if (_sitting < 0.5f || leftBone < 0 || rightBone < 0)
                {
                    return;
                }
                // Remember how the hands are turned in the normal riding pose, and only move them to the grips.
                MatrixFrame person = rider.AgentVisuals.GetGlobalFrame();
                _leftHand = Local(person, rider.GetBoneEntitialFrame(leftBone, true).rotation, right, forward);
                _rightHand = Local(person, rider.GetBoneEntitialFrame(rightBone, true).rotation, right, forward);
                _holder = rider;
            }
            var ahead = new Mat3(right, forward, new Vec3(0f, 0f, 1f));
            MatrixFrame left = Hand(-1, _leftHand, ahead, pivot, bars, forward), rightFrame = Hand(1, _rightHand, ahead, pivot, bars, forward);
            rider.SetHandInverseKinematicsFrame(in left, in rightFrame);
        }

        private MatrixFrame Hand(int side, Mat3 turned, Mat3 ahead, Vec3 pivot, Mat3 bars, Vec3 forward)
        {
            Vec3 grip = pivot + bars.s * (side * ModelFile.GripX * _size) + bars.f * ((ModelFile.GripY - ModelFile.PivotY) * _size)
                + bars.u * ((ModelFile.GripZ - ModelFile.PivotZ) * _size);
            // The bone is the wrist, which sits a bit behind and above the grip.
            Vec3 wrist = grip - forward * 0.075f + new Vec3(0f, 0f, 0.03f);
            return new MatrixFrame(new Mat3(ahead.TransformToParent(turned.s), ahead.TransformToParent(turned.f), ahead.TransformToParent(turned.u)), wrist);
        }

        private static Mat3 Local(MatrixFrame person, Mat3 bone, Vec3 right, Vec3 forward)
        {
            Vec3 Axis(Vec3 v)
            {
                Vec3 world = person.rotation.TransformToParent(in v);
                world.Normalize();
                return new Vec3(Vec3.DotProduct(world, right), Vec3.DotProduct(world, forward), world.z);
            }
            return new Mat3(Axis(bone.s), Axis(bone.f), Axis(bone.u));
        }

        private void LetGo()
        {
            _sitting = 0f;
            if (_holder != null)
            {
                if (_holder.IsActive())
                {
                    _holder.ClearHandInverseKinematics();
                }
                _holder = null;
            }
        }

        // Arrows that hit stick to the invisible horse, where they would float in the air.
        private void DropArrows()
        {
            for (int i = Mount.GetAttachedWeaponsCount() - 1; i >= 0; i--)
            {
                Mount.DeleteAttachedWeapon(i);
            }
        }

        // Out of health: a bang, a burnt and smoking quad that stays where it stopped.
        public void Wreck()
        {
            if (Wrecked || Gone)
            {
                return;
            }
            Wrecked = true;
            _brakes.Release();
            LetGo();
            _engine.Stop();
            MatrixFrame frame = _parts[0].GetGlobalFrame();
            var spot = new MatrixFrame(Mat3.Identity, frame.origin + new Vec3(0f, 0f, 0.5f));
            Mission.Current?.AddParticleSystemBurstByName("psys_game_burning_boulder_coll", spot, false);
            EngineSound.PlayOnce("quadbike/wreck", spot.origin);
            foreach (MetaMesh model in _models)
            {
                for (int i = 0; i < model.MeshCount; i++)
                {
                    model.GetMeshAtIndex(i).Color = 0xFF070605;
                }
            }
            _smoke = GameEntity.CreateEmpty(_scene);
            _smoke.SetGlobalFrame(in spot);
            _smoke.AddParticleSystemComponent("psys_burnt_wood_smoke");
        }

        // The horse was taken out of the scene without dying.
        public void Remove()
        {
            if (Gone || Wrecked)
            {
                return;
            }
            Gone = true;
            _brakes.Release();
            LetGo();
            _engine.Stop();
            RemoveParts();
        }

        public void Silence() => _engine.Stop();

        public void Brake(float dt, float strength)
        {
            if (!Gone && !Wrecked && Mount.IsActive())
            {
                _brakes.Update(dt, Mount, strength);
            }
        }

        // ----- Small geometry helpers -----

        private static bool GettingOnOrOff(Agent rider)
        {
            Agent.ActionCodeType action = rider.GetCurrentActionType(0);
            return action == Agent.ActionCodeType.Mount || action == Agent.ActionCodeType.Dismount;
        }

        // Puts a part somewhere in the world.
        private void Place(int part, Vec3 origin, Mat3 rotation)
        {
            var frame = new MatrixFrame(new Mat3(rotation.s * _size, rotation.f * _size, rotation.u * _size), origin);
            // "false": this is a movement, not a jump. Otherwise the game blurs the quad like the ground that rushes by.
            _parts[part].SetGlobalFrame(in frame, false);
        }

        // pitch lifts the front, roll lifts the right side.
        private static Mat3 Tilt(Vec3 right, Vec3 forward, Vec3 up, float pitch, float roll)
        {
            Vec3 f = forward * (float)Math.Cos(pitch) + up * (float)Math.Sin(pitch);
            Vec3 s = right * (float)Math.Cos(roll) + up * (float)Math.Sin(roll);
            Vec3 u = Vec3.CrossProduct(s, f);
            u.Normalize();
            s = Vec3.CrossProduct(f, u);
            s.Normalize();
            return new Mat3(s, f, u);
        }

        // Turned to the left by an angle, around its own up.
        private static Mat3 Turn(Mat3 m, float angle)
        {
            float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            return new Mat3(m.s * cos + m.f * sin, m.f * cos - m.s * sin, m.u);
        }
    }
}

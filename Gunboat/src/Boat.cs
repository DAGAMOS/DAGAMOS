using System;
using System.Collections.Generic;
using HarmonyLib;
using NavalDLC.Missions.NavalPhysics;
using NavalDLC.Missions.Objects;
using NavalDLC.Missions.Objects.UsableMachines;
using NavalDLC.Missions.ShipInput;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Gunboat
{
    // One gunboat in a battle: its engine, its helm, and everything that moves on it.
    public class Boat
    {
        private static readonly AccessTools.FieldRef<MissionShip, ShipInputRecord> Input = AccessTools.FieldRefAccess<MissionShip, ShipInputRecord>("_inputRecord");

        public readonly MissionShip Ship;
        public readonly Turret Turret;
        private readonly Dress.Parts _parts;
        private readonly EngineSound _engine;

        public Boat(MissionShip ship)
        {
            Ship = ship;
            _parts = Dress.Put(ship.GameEntity);
            Turret = new Turret(ship, _parts);
            _engine = new EngineSound(ship.GameEntity.Scene);
            ship.SetCustomSailSetting(true, SailInput.Raised); // there is no sail, so nobody should use it
            Seats.PullIn(ship);
        }

        public static bool IsGunboat(MissionShip ship) => ship?.ShipOrigin?.Hull?.StringId == Ids.Ship;

        public Agent Pilot
        {
            get
            {
                Agent pilot = Ship.ShipControllerMachine?.PilotAgent;
                return pilot != null && pilot.IsActive() ? pilot : null;
            }
        }

        public bool Works => !Ship.IsSinking && !Ship.BeingAbandoned && Ship.FireHitPoints > 0f;

        // ----- The engine. Runs in step with the game's physics. -----

        private float _push;
        private int _steps;
        private float _time, _bob, _rock, _fastest;

        public void Drive(float dt, float topSpeed, float calm)
        {
            NavalPhysics physics = Ship.Physics;
            if (!Works || physics == null || physics.IsAnchored)
            {
                _push = 0f;
                return;
            }
            float grip = Driving.Grip(physics.LastSubmergedHeightFactorForActuators);
            Mat3 rotation = Ship.GameEntity.GetBodyWorldTransform().rotation;
            Vec3 forward = rotation.f;
            forward.z = 0f;
            if (forward.Normalize() < 0.1f)
            {
                return;
            }
            float speed = Vec3.DotProduct(physics.LinearVelocity, forward);
            ShipInputRecord keys = Input(Ship);
            bool manned = Pilot != null;
            int throttle = !manned ? 0 : keys.RowerLongitudinal == RowerLongitudinalInput.Forward ? 1 : keys.RowerLongitudinal == RowerLongitudinalInput.Backward ? -1 : 0;
            bool tied = Ship.GetIsConnected();
            _push = Driving.Ease(_push, Driving.Push(throttle, speed, topSpeed, keys.RowerLongitudinal == RowerLongitudinalInput.Stop) * (tied ? 0.15f : 1f), dt);
            Vec3 spin = physics.AngularVelocity;
            Driving.Steady(speed, tied ? 0f : calm, out float bobbing, out float rocking, out float level);
            Vec3 push = (forward * _push - Vec3.Up * (physics.LinearVelocity.z * bobbing)) * grip;
            physics.ApplyForceToDynamicBody(in push, GameEntityPhysicsExtensions.ForceMode.Acceleration);
            if (!tied)
            {
                Vec3 lean = Vec3.CrossProduct(rotation.u, Vec3.Up); // turning around this makes the boat level again
                Vec3 turn = new Vec3(lean.x * level - spin.x * rocking, lean.y * level - spin.y * rocking, manned ? Driving.Turn(keys.RudderLateral, speed, spin.z) : 0f) * grip;
                physics.ApplyTorque(in turn, GameEntityPhysicsExtensions.ForceMode.Acceleration);
            }
            Measure(dt, speed, physics.LinearVelocity.z, spin, manned);
        }

        // For the game's log, twice a minute: how rough the ride really is.
        private void Measure(float dt, float speed, float rising, Vec3 spin, bool manned)
        {
            if (!manned)
            {
                return;
            }
            _steps++;
            _time += dt;
            _bob += rising * rising;
            _rock += spin.x * spin.x + spin.y * spin.y;
            _fastest = Math.Max(_fastest, speed);
            if (_time >= 30f)
            {
                SubModule.Log($"ride: up to {_fastest:0.0} m/s, bobbing {Math.Sqrt(_bob / _steps):0.00} m/s, rocking {Math.Sqrt(_rock / _steps) * 57.3:0.0} degrees/s, {_steps / _time:0} steps a second");
                _steps = 0;
                _time = _bob = _rock = _fastest = 0f;
            }
        }

        // ----- What you see and hear. Runs once per picture. -----

        public void Show(float dt, float now, bool audible, Settings settings)
        {
            Turret.Show(dt);
            Dress.Steer(_parts, Driving.Clamp(Ship.VisualRudderRotationPercentage, 1f));
            MatrixFrame frame = Ship.GlobalFrame;
            _engine.Update(now, audible && settings.EngineSound && Works && Pilot != null, frame.TransformToParent(new Vec3(0f, -6f, 0.2f)), Ship.Physics.LinearVelocity.Length, settings.Speed);
        }

        public void Silence() => _engine.Stop();

        // ----- Changes to the fishing ship before the battle sets it up -----

        // The fishing ship is steered with a long handle at the back. Ours has a wheel in the cabin, so the whole helm moves there.
        public static void MoveHelm(MissionShip ship)
        {
            ShipControllerMachine helm = ship.GameEntity.GetFirstScriptOfTypeRecursive<ShipControllerMachine>();
            if (helm == null)
            {
                return;
            }
            WeakGameEntity place = helm.GameEntity;
            MatrixFrame old = place.GetLocalFrame(), frame = old;
            // The helmsman stands 1.2 m to the left of this point and a little behind it.
            frame.origin = new Vec3(1.2f, 1.25f, old.origin.z);
            Vec3 moved = frame.origin - old.origin;
            place.SetLocalFrame(ref frame, true);
            foreach (WeakGameEntity child in place.GetChildren())
            {
                if (child.Name == "camera_target" || child.Name == "front_camera_target")
                {
                    MatrixFrame target = child.GetLocalFrame(); // the camera should still look at the same spot of the boat
                    target.origin -= moved;
                    child.SetLocalFrame(ref target, true);
                }
                else if (child.Name == "controller")
                {
                    HoldWheel(helm, place, child);
                }
            }
            // One calm pose instead of leaning into the handle.
            Traverse code = Traverse.Create(helm);
            object calm = code.Field("_shipControlActionRelaxedIndex").GetValue();
            code.Field("_shipControlActionPushLeftIndex").SetValue(calm);
            code.Field("_shipControlActionPullRightIndex").SetValue(calm);
        }

        // The game turns the handle and puts the helmsman's hand on it. Make it turn on the spot, at the rim of our wheel.
        private static void HoldWheel(ShipControllerMachine helm, WeakGameEntity place, WeakGameEntity handle)
        {
            MatrixFrame frame = handle.GetLocalFrame(), helmOnShip = place.GetLocalFrame();
            frame.origin = new Vec3(ModelFile.WheelRadius * 0.92f, ModelFile.WheelY - 0.05f, ModelFile.WheelZ + 0.05f) - helmOnShip.origin;
            handle.SetLocalFrame(ref frame, true);
            Traverse.Create(helm).Field("_rudderRotationEntityInitialLocalFrame").SetValue(frame);
            foreach (WeakGameEntity child in handle.GetChildren())
            {
                if (child.Name == "hand_position")
                {
                    MatrixFrame hand = child.GetLocalFrame();
                    hand.origin = Vec3.Zero;
                    child.SetLocalFrame(ref hand, true);
                }
            }
        }

        // Nobody should appear inside the turret or the cabin, so only the places on the aft deck stay.
        public static void ClearSpawnPoints(MissionShip ship)
        {
            MatrixFrame frame = ship.GlobalFrame;
            foreach (string tag in new[] { "sp_troop_inner_deck", "sp_troop_outer_deck" })
            {
                var points = new List<WeakGameEntity>();
                ship.GameEntity.GetChildrenWithTagRecursive(points, tag);
                foreach (WeakGameEntity point in points)
                {
                    Vec3 spot = point.GetGlobalFrame().origin;
                    if (frame.TransformToLocal(in spot).y > -3.2f)
                    {
                        point.RemoveTag(tag);
                    }
                    else if (Math.Abs(frame.TransformToLocal(in spot).x) > 0.9f)
                    {
                        // A seat is there now, so this one goes to the free space at the very back.
                        MatrixFrame place = point.GetGlobalFrame();
                        place.origin = frame.TransformToParent(new Vec3(frame.TransformToLocal(in spot).x > 0f ? 0.35f : -0.35f, -7.7f, 0.56f));
                        point.SetGlobalFrame(in place, true);
                    }
                }
            }
        }
    }
}

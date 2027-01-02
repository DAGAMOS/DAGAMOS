using System;
using System.Collections.Generic;
using NavalDLC.Missions.MissionLogics;
using NavalDLC.Missions.Objects;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace Gunboat
{
    // Lives in every battle at sea. Keeps track of the gunboats and fires their cannons.
    public class GunboatBehavior : MissionLogic
    {
        private const float MaxAim = 450f;          // you can aim this far
        private const float CrewRange = 220f;       // your crew shoots at ships this close
        private const float HearingDistance = 180f;

        public static GunboatBehavior Current { get; private set; }

        private readonly List<Boat> _boats = new List<Boat>();
        private NavalShipsLogic _ships;
        private Shells _shells;
        private GameEntity _sight;                  // the ring that shows where you aim
        private MetaMesh _ring;
        private uint _ringColor;
        private bool _explained;
        private float _untilLook;
        private int _looks;
        private bool _broken;                       // set after an error, so a bug can't ruin your battle

        public override void OnBehaviorInitialize()
        {
            base.OnBehaviorInitialize();
            Current = this;
        }

        // Called by Patches as soon as the game has set up a gunboat.
        public void Add(MissionShip ship) => Guard("Gunboat model", () =>
        {
            if (Find(ship) != null)
            {
                return;
            }
            if (_shells == null)
            {
                _ships = Mission.GetMissionBehavior<NavalShipsLogic>();
                _shells = new Shells(Mission, _ships);
                _ships.ShipRemovedEvent += Forget;
            }
            _boats.Add(new Boat(ship));
            SubModule.Log("gunboat in battle: " + Dress.Describe(ship.GameEntity));
        });

        // A safety net: now and then, look for gunboats that were missed, and for parts of the fishing ship that came back.
        private void LookAgain(float dt)
        {
            _untilLook -= dt;
            if (_untilLook > 0f)
            {
                return;
            }
            _untilLook = _looks++ < 10 ? 0.5f : 3f;
            _ships = _ships ?? Mission.GetMissionBehavior<NavalShipsLogic>();
            if (_ships == null)
            {
                return; // a battle on land
            }
            foreach (MissionShip ship in new List<MissionShip>(_ships.AllShips))
            {
                if (Boat.IsGunboat(ship) && Find(ship) == null)
                {
                    SubModule.Log("a gunboat was missed at the start of the battle");
                    Boat.MoveHelm(ship);
                    Add(ship);
                }
            }
            foreach (Boat boat in _boats)
            {
                int back = Dress.HideAgain(boat.Ship.GameEntity);
                if (_looks <= 3 || (back > 0 && _looks < 30))
                {
                    SubModule.Log($"check {_looks}: {back} parts of the fishing ship were back; {Dress.Describe(boat.Ship.GameEntity)}");
                }
            }
        }

        private void Forget(MissionShip ship)
        {
            Boat boat = Find(ship);
            if (boat != null)
            {
                boat.Silence();
                _boats.Remove(boat);
            }
        }

        private Boat Find(MissionShip ship)
        {
            foreach (Boat boat in _boats)
            {
                if (boat.Ship == ship)
                {
                    return boat;
                }
            }
            return null;
        }

        // Runs in step with the game's physics.
        public override void OnFixedMissionTick(float fixedDt)
        {
            base.OnFixedMissionTick(fixedDt);
            Settings settings = Settings.Instance;
            if (!_broken && settings != null && _boats.Count > 0 && Mission.IsDeploymentFinished)
            {
                Guard("Gunboat engine", () =>
                {
                    foreach (Boat boat in _boats)
                    {
                        boat.Drive(settings.TopSpeed);
                    }
                });
            }
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            if (!_broken && dt > 0f)
            {
                Guard("Gunboat check", () => LookAgain(dt));
            }
            Settings settings = Settings.Instance;
            if (_broken || settings == null || _boats.Count == 0 || dt <= 0f)
            {
                return;
            }
            Guard("Gunboat cannons", () =>
            {
                _shells.Tick(dt);
                bool sight = false;
                foreach (Boat boat in _boats)
                {
                    Agent pilot = boat.Pilot;
                    if (!_shells.Usable || !Mission.IsDeploymentFinished || !settings.Cannons || pilot == null || !boat.Works)
                    {
                        boat.Turret.Rest();
                    }
                    else if (pilot.IsMainAgent)
                    {
                        sight = true;
                        YouFire(boat, pilot, settings);
                    }
                    else if (settings.CrewFires)
                    {
                        CrewFires(boat, pilot, settings);
                    }
                    else
                    {
                        boat.Turret.Rest();
                    }
                }
                if (!sight)
                {
                    _sight?.SetVisibilityExcludeParents(false);
                }
            });
        }

        // ----- You at the helm: the cannons follow your view, the attack button fires -----

        private void YouFire(Boat boat, Agent you, Settings settings)
        {
            if (!_explained)
            {
                _explained = true;
                InformationManager.DisplayMessage(new InformationMessage("Gunboat: W and S for the engine, A and D to steer, hold the left mouse button to fire the cannons where you look.", Colors.Green));
            }
            MatrixFrame camera = Mission.GetCameraFrame();
            Vec3 look = -camera.rotation.u; // a camera looks along its own "down"
            look.Normalize();
            Vec3 target = LookedAt(camera.origin, look, boat.Ship);
            boat.Turret.AimAt(target, Shells.Speed, _shells.Friction);
            bool free = !Mission.IsOrderMenuOpen && !ScreenManager.GetMouseVisibility();
            bool trigger = free && (Input.IsKeyDown(InputKey.LeftMouseButton) || Input.IsKeyDown(InputKey.ControllerRTrigger));
            bool ready = boat.Turret.Ready(Mission.CurrentTime);
            if (trigger && ready && boat.Turret.OnTarget)
            {
                Fire(boat, you, settings, settings.Reload);
            }
            ShowSight(camera, look, target, !boat.Turret.OnTarget ? 0xC03020u : ready ? 0xFFFFFFu : 0xE0A030u);
        }

        // Follows your view until it meets a ship, the shore or the water. Your own boat doesn't count.
        private Vec3 LookedAt(Vec3 eye, Vec3 look, MissionShip own)
        {
            Scene scene = Mission.Scene;
            float reach = MaxAim;
            float water = scene.GetWaterLevelAtPosition(own.GlobalFrame.origin.AsVec2, true, false);
            if (look.z < -0.001f && eye.z > water)
            {
                reach = Math.Min(reach, (water - eye.z) / look.z);
            }
            float from = 0f;
            for (int i = 0; i < 8 && from < reach; i++)
            {
                if (!scene.RayCastForClosestEntityOrTerrain(eye + look * from, eye + look * reach, out float distance, out WeakGameEntity hit, 0.05f))
                {
                    break;
                }
                from += distance;
                if (!hit.IsValid || hit.Root != own.GameEntity)
                {
                    return eye + look * from;
                }
                from += 0.6f; // step through our own boat
            }
            return eye + look * reach;
        }

        // Not at the target itself but on the way there, so that waves don't hide it. It always looks equally big.
        private void ShowSight(MatrixFrame camera, Vec3 look, Vec3 target, uint color)
        {
            if (_sight == null)
            {
                _ring = Models.Ring();
                _sight = GameEntity.CreateEmpty(Mission.Scene, false, false, false);
                _sight.AddMultiMesh(_ring);
            }
            if (_ringColor != color)
            {
                _ringColor = color;
                _ring.GetMeshAtIndex(0).Color = Paint.Light(color, 1f);
            }
            float distance = Math.Min(camera.origin.Distance(target) * 0.9f, 30f), size = distance * 0.011f;
            var frame = new MatrixFrame(new Mat3(camera.rotation.s * size, camera.rotation.f * size, camera.rotation.u * size), camera.origin + look * distance);
            _sight.SetGlobalFrame(in frame, false);
            _sight.SetVisibilityExcludeParents(true);
        }

        // ----- Someone else at the helm: the crew shoots at the nearest enemy ship -----

        private void CrewFires(Boat boat, Agent pilot, Settings settings)
        {
            MissionShip target = NearestEnemy(boat.Ship);
            if (target == null)
            {
                boat.Turret.Rest();
                return;
            }
            Vec3 place = target.GlobalFrame.origin + new Vec3(0f, 0f, 0.6f);
            float flight = place.Distance(boat.Ship.GlobalFrame.origin) / Shells.Speed;
            boat.Turret.AimAt(place + target.Physics.LinearVelocity * flight, Shells.Speed, _shells.Friction);
            if (boat.Turret.Ready(Mission.CurrentTime) && boat.Turret.OnTarget && !FriendInTheWay(boat.Ship, place))
            {
                Fire(boat, pilot, settings, settings.Reload * 2.5f); // slower than you
            }
        }

        private MissionShip NearestEnemy(MissionShip own)
        {
            MissionShip best = null;
            float closest = CrewRange;
            foreach (MissionShip ship in _ships.AllShips)
            {
                // Ships that are being boarded are left alone, because your own people may be on them.
                if (ship == own || own.Team == null || ship.Team == null || !ship.Team.IsEnemyOf(own.Team) || ship.IsSinking || ship.BeingAbandoned || ship.GetIsConnectedToEnemy())
                {
                    continue;
                }
                float distance = ship.GlobalFrame.origin.Distance(own.GlobalFrame.origin);
                if (distance < closest)
                {
                    closest = distance;
                    best = ship;
                }
            }
            return best;
        }

        private bool FriendInTheWay(MissionShip own, Vec3 target)
        {
            Vec2 from = own.GlobalFrame.origin.AsVec2, way = target.AsVec2 - from;
            float reach = way.Normalize();
            foreach (MissionShip ship in _ships.AllShips)
            {
                if (ship == own || ship.Team == null || own.Team == null || ship.Team.IsEnemyOf(own.Team))
                {
                    continue;
                }
                Vec2 there = ship.GlobalFrame.origin.AsVec2 - from;
                float along = Vec2.DotProduct(there, way);
                if (along > 0f && along < reach + 15f && (there - way * along).Length < 15f)
                {
                    return true;
                }
            }
            return false;
        }

        private void Fire(Boat boat, Agent shooter, Settings settings, float reload)
        {
            boat.Turret.Fire(Mission.CurrentTime, reload, out Vec3 muzzle, out Vec3 direction);
            _shells.Shoot(boat, shooter, muzzle, direction, settings.Damage);
        }

        // Runs after everything has moved and right before the picture is drawn.
        public override void OnPreDisplayMissionTick(float dt)
        {
            Settings settings = Settings.Instance;
            if (_broken || settings == null || _boats.Count == 0 || dt <= 0f)
            {
                return;
            }
            Guard("Gunboat", () =>
            {
                Vec3 ear = Mission.GetCameraFrame().origin;
                foreach (Boat boat in _boats)
                {
                    boat.Show(dt, Mission.CurrentTime, boat.Ship.GlobalFrame.origin.Distance(ear) < HearingDistance, settings);
                }
            });
        }

        protected override void OnEndMission()
        {
            foreach (Boat boat in _boats)
            {
                boat.Silence();
            }
            _boats.Clear();
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Guard(string what, Action action)
        {
            if (_broken)
            {
                return;
            }
            try
            {
                action();
            }
            catch (Exception e)
            {
                _broken = true;
                SubModule.Report(what, e);
            }
        }
    }
}

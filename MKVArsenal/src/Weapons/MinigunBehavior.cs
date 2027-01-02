using System;
using System.Collections.Generic;
using System.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;
using Debug = TaleWorlds.Library.Debug;

namespace MKVArsenal.Weapons
{
    // The rapid fire. To the game the minigun is a crossbow, so holding attack aims it and letting go fires one shot.
    // This adds a stream of bullets for as long as you hold.
    //
    // Companions can carry one too. Computer fighters let go almost at once, so each of their shots becomes a burst.
    public class MinigunBehavior : MissionLogic
    {
        private const float BulletSpeed = 200f;    // meters per second
        private const float AimDistance = 400f;
        private const float BurstSoundEvery = 0.2f; // the burst sound holds this much shooting
        private const float SparksEvery = 0.1f;
        private const float BarrelSpin = 30f;       // radians per second at full speed
        private const int CompanionBurst = 12;      // bullets per computer shot
        private const int MaxInAir = 150;           // the game follows every flying bullet, so don't let them pile up
        private const float LogEvery = 2f;

        private class Burst
        {
            public Agent Shooter;
            public Vec3 Direction;
            public int Left;
            public readonly FireClock Clock = new FireClock();
            public float NextSound, NextSparks;
        }

        private readonly FireClock _clock = new FireClock();
        private readonly List<Burst> _bursts = new List<Burst>();
        private ItemObject _bullet;
        private bool _firing;        // the trigger is held
        private float _spin, _angle; // barrel speed and position
        private float _nextSound, _nextSparks;
        private int _soundUp, _soundBurst, _soundShot, _soundDown, _soundPistol;
        private readonly Stopwatch _work = new Stopwatch(); // time spent in this mod, for the log
        private int _fired;
        private float _nextLog, _slowestFrame;
        private bool _broken;        // set after an error, so a bug can't ruin your battle

        public override void AfterStart()
        {
            base.AfterStart();
            _bullet = MBObjectManager.Instance.GetObject<ItemObject>(Ids.Bullet);
            _soundUp = SoundEvent.GetEventIdFromString("minigun/spin_up");
            _soundBurst = SoundEvent.GetEventIdFromString("minigun/burst");
            _soundShot = SoundEvent.GetEventIdFromString("minigun/shot");
            _soundDown = SoundEvent.GetEventIdFromString("minigun/spin_down");
            _soundPistol = SoundEvent.GetEventIdFromString("minigun/pistol");
            try
            {
                MeshPatches.Preload();
            }
            catch (Exception e)
            {
                SubModule.Report("Minigun model", e);
            }
        }

        public override void OnMissionTick(float dt)
        {
            Settings settings = Settings.Instance;
            if (_broken || settings == null || _bullet == null || dt <= 0f)
            {
                return;
            }
            try
            {
                _work.Start();
                TickPlayer(settings, dt);
                TickBursts(settings, dt);
                _work.Stop();
                LogSpeed(dt);
            }
            catch (Exception e)
            {
                _broken = true;
                SubModule.Report("Minigun rapid fire", e);
            }
        }

        // While shooting, writes a line to the game's log now and then. If the game ever lags, it shows whether this mod is why.
        private void LogSpeed(float dt)
        {
            _slowestFrame = Math.Max(_slowestFrame, dt);
            if (Mission.CurrentTime < _nextLog)
            {
                return;
            }
            if (_fired > 0)
            {
                Debug.Print($"[MKVArsenal] fired {_fired}, in the air {BulletsInAir()}, slowest frame {_slowestFrame * 1000f:0} ms, "
                    + $"this mod used {_work.ElapsedMilliseconds} ms of the last {LogEvery:0} s");
            }
            _nextLog = Mission.CurrentTime + LogEvery;
            _fired = 0;
            _slowestFrame = 0f;
            _work.Reset();
        }

        private void TickPlayer(Settings settings, float dt)
        {
            Agent player = Agent.Main;
            bool holding = player != null && player.IsActive() && HoldsGun(player, out _);
            EquipmentIndex box = holding ? FindAmmo(player) : EquipmentIndex.None;

            // "AttackReady" is the game's name for "holding the attack button, weapon aimed".
            bool trigger = holding && box != EquipmentIndex.None && player.Controller == AgentControllerType.Player
                && player.GetCurrentActionStage(1) == Agent.ActionStage.AttackReady;

            if (trigger != _firing)
            {
                _firing = trigger;
                if (holding)
                {
                    Play(trigger ? _soundUp : _soundDown, player);
                }
                _clock.Reset();
            }

            if (trigger)
            {
                int due = _clock.Tick(dt, settings.SpinUp, settings.FireRate * BannerBonus.FireRate(player));
                if (due > 0)
                {
                    FireAtCrosshair(player, box, due, settings);
                }
            }
            if (holding)
            {
                SpinBarrels(player, trigger, dt);
            }
        }

        private void FireAtCrosshair(Agent player, EquipmentIndex box, int count, Settings settings)
        {
            if (!settings.UnlimitedAmmo)
            {
                int left = player.Equipment[box].Amount;
                count = Math.Min(count, left);
                player.SetWeaponAmountInSlot(box, (short)(left - count), true);
            }

            Vec3 muzzle = Muzzle(player);
            Vec3 direction = CrosshairPoint(player, muzzle) - muzzle;
            direction.Normalize();
            for (int i = 0; i < count; i++)
            {
                Shoot(player, muzzle, direction, settings);
            }
            Effects(player, muzzle, direction, settings, ref _nextSound, ref _nextSparks);
        }

        // ----- Normal shots, and companions -----

        // The game calls this whenever someone fires a normal shot. (Our own stream doesn't trigger it.)
        public override void OnAgentShootMissile(Agent shooterAgent, EquipmentIndex weaponIndex, Vec3 position,
            Vec3 velocity, Mat3 orientation, bool hasRigidBody, int forcedMissileIndex)
        {
            string weapon = shooterAgent?.Equipment[weaponIndex].Item?.StringId;
            if (weapon == Ids.Pistol)
            {
                Play(_soundPistol, shooterAgent);
                if (Settings.Instance?.Sparks == true)
                {
                    Mission.AddParticleSystemBurstByName("psys_game_metal_metal_coll",
                        new MatrixFrame(Mat3.CreateMat3WithForward(velocity.NormalizedCopy()), position), false);
                }
            }
            if (weapon != Ids.Gun)
            {
                return;
            }
            Play(_soundShot, shooterAgent);
            if (_broken || _bullet == null || shooterAgent.Controller != AgentControllerType.AI)
            {
                return;
            }
            Vec3 direction = velocity;
            direction.Normalize();
            _bursts.Add(new Burst { Shooter = shooterAgent, Direction = direction, Left = CompanionBurst });
        }

        private void TickBursts(Settings settings, float dt)
        {
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                Burst burst = _bursts[i];
                Agent shooter = burst.Shooter;
                if (burst.Left <= 0 || !shooter.IsActive() || !HoldsGun(shooter, out _))
                {
                    _bursts.RemoveAt(i);
                    continue;
                }
                int due = Math.Min(burst.Clock.Tick(dt, 0f, settings.FireRate * BannerBonus.FireRate(shooter)), burst.Left);
                if (due <= 0)
                {
                    continue;
                }
                burst.Left -= due;
                Vec3 muzzle = Muzzle(shooter);
                for (int n = 0; n < due; n++)
                {
                    Shoot(shooter, muzzle, burst.Direction, settings);
                }
                Effects(shooter, muzzle, burst.Direction, settings, ref burst.NextSound, ref burst.NextSparks);
            }
        }

        // ----- Shared -----

        private void Shoot(Agent shooter, Vec3 muzzle, Vec3 direction, Settings settings)
        {
            if (BulletsInAir() >= MaxInAir)
            {
                return;
            }
            _fired++;
            Mat3 aim = Mat3.CreateMat3WithForward(in direction);
            // A random point in a circle around the aim. The square root spreads the bullets evenly.
            float off = (float)Math.Tan(settings.Spread * Math.PI / 180.0) * (float)Math.Sqrt(MBRandom.RandomFloat);
            float around = MBRandom.RandomFloat * 2f * (float)Math.PI;
            Vec3 way = aim.f + aim.s * (off * (float)Math.Cos(around)) + aim.u * (off * (float)Math.Sin(around));
            way.Normalize();

            // The game's damage is (speed / base speed) squared x bullet damage, so a lower base speed hits harder.
            float baseSpeed = BulletSpeed / (float)Math.Sqrt(Math.Max(settings.Damage, 0.01f));
            var bullet = new MissionWeapon(_bullet, null, shooter.Origin?.Banner, 1);
            Mission.AddCustomMissile(shooter, bullet, muzzle, way, Mat3.CreateMat3WithForward(in way), baseSpeed, BulletSpeed, false, null);
        }

        private int BulletsInAir()
        {
            int count = 0;
            var missiles = Mission.MissilesList;
            for (int i = 0; i < missiles.Count; i++)
            {
                if (missiles[i].Weapon.Item == _bullet)
                {
                    count++;
                }
            }
            return count;
        }

        // The tip of the barrels, or your eyes if the tip is poking through a wall.
        private Vec3 Muzzle(Agent agent)
        {
            Vec3 eyes = agent.GetEyeGlobalPosition();
            Vec3 tip = eyes + agent.LookDirection * 0.8f - new Vec3(0f, 0f, 0.15f);
            WeakGameEntity gun = agent.GetWeaponEntityFromEquipmentSlot(agent.GetPrimaryWieldedItemIndex());
            if (gun.IsValid)
            {
                tip = gun.GetGlobalFrame().TransformToParent(new Vec3(0f, Models.BarrelAxisY, Models.MuzzleZ));
            }
            return Mission.Scene.RayCastForClosestEntityOrTerrain(eyes, tip, out float _, 0.01f) ? eyes : tip;
        }

        // What is under the crosshair: follow a line from the camera until it meets a person, wall or the ground.
        private Vec3 CrosshairPoint(Agent player, Vec3 muzzle)
        {
            MatrixFrame camera = Mission.GetCameraFrame();
            Vec3 look = -camera.rotation.u; // a camera looks along its own "down"
            look.Normalize();
            // Start level with the muzzle, so things between the camera and your back don't count.
            Vec3 start = camera.origin + look * Math.Max(0f, Vec3.DotProduct(muzzle - camera.origin, look));
            float distance = AimDistance;
            if (Mission.Scene.RayCastForClosestEntityOrTerrain(start, start + look * AimDistance, out float wall, 0.01f))
            {
                distance = Math.Min(distance, wall);
            }
            if (Mission.RayCastForClosestAgent(start, start + look * distance, player.Index, 0.05f, out float person) != null)
            {
                distance = Math.Min(distance, person);
            }
            // Very close targets would bend the shot sideways, so never aim nearer than 3 meters.
            return start + look * Math.Max(distance, 3f);
        }

        private void Effects(Agent shooter, Vec3 muzzle, Vec3 direction, Settings settings, ref float nextSound, ref float nextSparks)
        {
            float now = Mission.CurrentTime;
            if (now >= nextSound)
            {
                nextSound = now + BurstSoundEvery;
                Play(_soundBurst, shooter);
            }
            if (settings.Sparks && now >= nextSparks)
            {
                nextSparks = now + SparksEvery;
                Mission.AddParticleSystemBurstByName("psys_game_metal_metal_coll",
                    new MatrixFrame(Mat3.CreateMat3WithForward(in direction), muzzle), false);
            }
        }

        private void Play(int sound, Agent agent)
        {
            if (sound >= 0)
            {
                Mission.MakeSound(sound, agent.GetEyeGlobalPosition(), false, true, -1, -1);
            }
        }

        // Turns the barrel part of the gun in your hands, speeding up and slowing down smoothly.
        private void SpinBarrels(Agent player, bool trigger, float dt)
        {
            _spin += ((trigger ? BarrelSpin : 0f) - _spin) * Math.Min(1f, dt * 4f);
            if (_spin < 0.1f)
            {
                return;
            }
            _angle = (_angle + _spin * dt) % (2f * (float)Math.PI);
            WeakGameEntity gun = player.GetWeaponEntityFromEquipmentSlot(player.GetPrimaryWieldedItemIndex());
            if (!gun.IsValid || gun.MultiMeshComponentCount == 0)
            {
                return;
            }
            MetaMesh model = gun.GetMetaMesh(0);
            if (model == null || model.MeshCount <= Models.FirstSpinning)
            {
                return;
            }
            MatrixFrame frame = MeshPatches.BarrelFrame(_angle);
            for (int i = Models.FirstSpinning; i < model.MeshCount; i++)
            {
                model.GetMeshAtIndex(i).SetLocalFrame(frame);
            }
        }

        private static bool HoldsGun(Agent agent, out EquipmentIndex slot)
        {
            slot = agent.GetPrimaryWieldedItemIndex();
            return slot != EquipmentIndex.None && agent.Equipment[slot].Item?.StringId == Ids.Gun;
        }

        // The first worn stack of ammo with something in it. Ordinary bolts work too.
        private static EquipmentIndex FindAmmo(Agent agent)
        {
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumPrimaryWeaponSlots; slot++)
            {
                MissionWeapon weapon = agent.Equipment[slot];
                if (!weapon.IsEmpty && weapon.Amount > 0 && weapon.CurrentUsageItem?.WeaponClass == WeaponClass.Bolt)
                {
                    return slot;
                }
            }
            return EquipmentIndex.None;
        }
    }
}

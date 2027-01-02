using System.Collections.Generic;
using NavalDLC.Missions.MissionLogics;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Gunboat
{
    // Shoots the shells, and makes them explode or splash where they come down.
    public class Shells
    {
        public const float Speed = 110f;
        private const float BlastRadius = 4.5f;
        private const int BlastDamage = 90;

        private class Shell
        {
            public Mission.Missile Missile;
            public Agent Shooter;
            public Vec3 Place, Velocity;
            public float Damage;
        }

        private readonly Mission _mission;
        private readonly NavalShipsLogic _ships;
        private readonly ItemObject _item;
        private readonly List<Shell> _flying = new List<Shell>();
        private readonly int _shot, _blast;

        public readonly float Friction;
        public bool Usable => _item != null;

        public Shells(Mission mission, NavalShipsLogic ships)
        {
            _mission = mission;
            _ships = ships;
            _item = Game.Current.ObjectManager.GetObject<ItemObject>(Ids.Shell);
            _shot = SoundEvent.GetEventIdFromString("gunboat/shot");
            _blast = SoundEvent.GetEventIdFromString("gunboat/blast");
            if (_item?.PrimaryWeapon != null)
            {
                Friction = ItemObject.GetAirFrictionConstant(_item.PrimaryWeapon.WeaponClass, _item.PrimaryWeapon.WeaponFlags);
            }
        }

        public void Shoot(Boat boat, Agent shooter, Vec3 muzzle, Vec3 direction, float damage)
        {
            // The game's damage is (speed / base speed) squared x shell damage, so a lower base speed hits harder.
            float baseSpeed = Speed / MathF.Sqrt(MathF.Max(damage, 0.01f));
            var weapon = new MissionWeapon(_item, null, shooter.Origin?.Banner, 1);
            Mat3 turned = Mat3.CreateMat3WithForward(in direction);
            Mission.Missile missile = _mission.AddCustomMissile(shooter, weapon, muzzle, direction, turned, baseSpeed, Speed, false, boat.Ship);
            if (missile == null)
            {
                return;
            }
            _ships.AddShipSiegeEngineMissile(missile); // without this, ships don't feel it
            _flying.Add(new Shell { Missile = missile, Shooter = shooter, Place = muzzle, Velocity = direction * Speed, Damage = damage });
            _mission.AddParticleSystemBurstByName("psys_game_burning_boulder_coll", new MatrixFrame(turned, muzzle), false);
            Sound(_shot, muzzle);
        }

        public void Tick(float dt)
        {
            for (int i = _flying.Count - 1; i >= 0; i--)
            {
                Shell shell = _flying[i];
                bool gone = !_mission.MissilesList.Contains(shell.Missile);
                Vec3 place = gone ? shell.Place + shell.Velocity * (dt * 0.5f) : shell.Missile.GetPosition();
                Vec3 velocity = gone ? Vec3.Zero : shell.Missile.GetVelocity();
                float water = _mission.Scene.GetWaterLevelAtPosition(place.AsVec2, true, false);
                if (place.z <= water + 0.1f)
                {
                    place.z = water;
                    Effect("psys_game_water_splash_3", place);
                    _flying.RemoveAt(i);
                }
                else if (gone || velocity.LengthSquared < shell.Velocity.LengthSquared * 0.3f) // stopped hard: it hit something
                {
                    Explode(shell, place);
                    _flying.RemoveAt(i);
                }
                else
                {
                    shell.Place = place;
                    shell.Velocity = velocity;
                }
            }
        }

        private void Explode(Shell shell, Vec3 place)
        {
            Effect("psys_game_burning_boulder_coll", place);
            Effect("psys_game_boulder_wood_coll", place);
            Sound(_blast, place);
            if (!shell.Shooter.IsActive())
            {
                return;
            }
            // Enemies close by are hurt too, less the further away they are.
            foreach (Agent near in _mission.GetNearbyAgents(place.AsVec2, BlastRadius, new MBList<Agent>()))
            {
                float distance = (near.Position + new Vec3(0f, 0f, 0.9f)).Distance(place);
                if (near.IsActive() && near.IsHuman && distance < BlastRadius && near.IsEnemyOf(shell.Shooter))
                {
                    Hurt(shell.Shooter, near, place, (int)(BlastDamage * MathF.Min(shell.Damage, 3f) * (1f - distance / (BlastRadius * 1.25f))));
                }
            }
        }

        private static void Hurt(Agent shooter, Agent victim, Vec3 from, int damage)
        {
            Vec3 away = victim.Position - from;
            away.Normalize();
            var blow = new Blow(shooter.Index)
            {
                DamageType = DamageTypes.Blunt,
                BoneIndex = victim.Monster.HeadLookDirectionBoneIndex,
                BaseMagnitude = damage,
                GlobalPosition = victim.Position + new Vec3(0f, 0f, 1f),
                DamagedPercentage = 1f,
                SwingDirection = away,
                Direction = away,
                InflictedDamage = damage,
                DamageCalculated = true,
            };
            blow.WeaponRecord.FillAsMeleeBlow(null, null, -1, -1);
            AttackCollisionData hit = AttackCollisionData.GetAttackCollisionDataForDebugPurpose(false, false, false, true, false, false, false, false, false, false, false, false,
                CombatCollisionResult.StrikeAgent, -1, 0, 2, blow.BoneIndex, BoneBodyPartType.Chest, victim.Monster.MainHandItemBoneIndex, Agent.UsageDirection.AttackLeft, -1,
                CombatHitResultFlags.NormalHit, 0.5f, 1f, 0f, 0f, 0f, 0f, 0f, 0f, Vec3.Up, blow.Direction, blow.GlobalPosition, Vec3.Zero, Vec3.Zero, victim.Velocity, Vec3.Up);
            victim.RegisterBlow(blow, in hit);
        }

        private void Effect(string name, Vec3 place) => _mission.AddParticleSystemBurstByName(name, new MatrixFrame(Mat3.Identity, place), false);

        private void Sound(int id, Vec3 place)
        {
            if (id >= 0)
            {
                _mission.MakeSound(id, place, false, true, -1, -1);
            }
        }
    }
}

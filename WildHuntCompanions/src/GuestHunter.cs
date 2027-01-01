// Adapted from the mod "Wild Hunt - The War Can Wait" by Kipsta (nexusmods.com/mountandblade2bannerlord/mods/16113),
// which is licensed CC BY-NC-SA 4.0. This file is under the same license: credit Kipsta, no commercial use.
// Changes: the lord who competes became a guest who hunts beside the player; real skill instead of a minimum.
using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using MathF = TaleWorlds.Library.MathF;

namespace WildHuntCompanions;

internal sealed class GuestHunter
{
	private readonly Hero _hero;

	private readonly float _skill;

	private Agent _target;

	private float _untilChoice;

	private float _untilPath;

	private Vec2 _way;

	private Vec2 _lastPlace;

	private float _still;

	private float _backing;

	private float _held;

	private float _hold;

	private float _pause = 2f;

	private bool _drawn;

	private float _missileSpeed;

	private float _friction;

	private float _range;

	private Agent.MovementControlFlag _steering;

	public Agent Agent { get; private set; }

	public int Shots { get; private set; }

	public int Skill { get; }

	private Vec3 Rider => (Agent.MountAgent ?? Agent).Velocity;

	public GuestHunter(Hero hero)
	{
		_hero = hero;
		Skill = GuestGear.RangedSkill(hero);
		_skill = MathF.Clamp((float)Skill / 300f, 0f, 1f);
	}

	public void Spawn(Mission mission, Agent player)
	{
		// A free spot a few steps beside the player.
		Vec2 direction = player.GetMovementDirection();
		Vec3 position = player.Position;
		for (int i = 0; i < 12; i++)
		{
			Vec2 point = player.Position.AsVec2 + Vec2.FromRotation(direction.RotationInRadians + (float)Math.PI / 2f + i * (float)Math.PI / 6f) * 5f;
			if (TryGetNav(mission.Scene, point, player.Position.z, out var spot, 0f))
			{
				position = spot.GetGroundVec3();
				break;
			}
		}
		Agent = mission.SpawnAgent(new AgentBuildData(_hero.CharacterObject).TroopOrigin(new SimpleAgentOrigin(_hero.CharacterObject)).Team(mission.PlayerTeam).InitialPosition(in position)
			.InitialDirection(in direction)
			.Equipment(GuestGear.For(_hero, 0))
			.Controller(AgentControllerType.None));
		Agent.SetMortalityState(Agent.MortalityState.Invulnerable);
		Agent.MountAgent?.SetMortalityState(Agent.MortalityState.Invulnerable);
		Agent.WieldInitialWeapons();
		MissionWeapon wieldedWeapon = Agent.WieldedWeapon;
		if (!wieldedWeapon.IsEmpty)
		{
			WeaponComponentData currentUsageItem = wieldedWeapon.CurrentUsageItem;
			_missileSpeed = wieldedWeapon.GetModifiedMissileSpeedForCurrentUsage();
			_friction = ItemObject.GetAirFrictionConstant(currentUsageItem.WeaponClass, currentUsageItem.WeaponFlags);
			_range = (currentUsageItem.IsConsumable ? 20f : 50f);
			_lastPlace = position.AsVec2;
		}
	}

	public void Tick(float dt, IReadOnlyList<Agent> animals, Agent player, bool mayShoot)
	{
		if (Agent != null && Agent.IsActive())
		{
			Choose(dt, animals, player);
			if (!mayShoot && _target != null)
			{
				StayBeside(dt, player);
			}
			else if (_target == null)
			{
				Agent.MovementInputVector = new Vec2(0f, (Rider.Length > 1.5f) ? (-1f) : 0f);
				Agent.MovementFlags = Agent.MovementControlFlag.None;
			}
			else
			{
				Ride(dt);
				Shoot(dt, player);
			}
		}
	}

	private void Choose(float dt, IReadOnlyList<Agent> animals, Agent player)
	{
		_untilChoice -= dt;
		if (_target != null && !_target.IsActive())
		{
			_target = null;
		}
		if (_untilChoice > 0f && _target != null)
		{
			return;
		}
		_untilChoice = 3f;
		float num = float.MaxValue;
		Agent huntedAnimal = null;
		foreach (Agent animal in animals)
		{
			if (animal.IsActive())
			{
				float num2 = animal.Position.Distance(Agent.Position) + ((animal == _target) ? (-20f) : 0f) + MathF.Max(0f, 30f - animal.Position.Distance(player.Position));
				if (!(num2 >= num))
				{
					num = num2;
					huntedAnimal = animal;
				}
			}
		}
		if (huntedAnimal != _target)
		{
			_untilPath = 0f;
		}
		_target = huntedAnimal;
	}

	private void Ride(float dt)
	{
		Vec2 asVec = Agent.Position.AsVec2;
		Vec2 asVec2 = _target.Position.AsVec2;
		float num = asVec.Distance(asVec2);
		_untilPath -= dt;
		if (_untilPath <= 0f)
		{
			_untilPath = 0.4f;
			_way = NextPoint(asVec, Goal(asVec, asVec2, num));
		}
		bool flag = _target.Velocity.Length < 3f && num < _range && CanSee();
		_still = ((!flag && asVec.Distance(_lastPlace) < 0.5f) ? (_still + dt) : 0f);
		if (_still == 0f)
		{
			_lastPlace = asVec;
		}
		if (_still > 1.5f)
		{
			_still = 0f;
			_backing = 1.2f;
		}
		_backing -= dt;
		Vec2 to = (_way - asVec).Normalized();
		float num2 = Angle((Agent.MountAgent ?? Agent).GetMovementDirection(), to);
		if (_backing > 0f)
		{
			num2 = 0f - num2;
		}
		_steering = ((!flag && !(MathF.Abs(num2) < 0.06f)) ? ((num2 > 0f) ? Agent.MovementControlFlag.TurnLeft : Agent.MovementControlFlag.TurnRight) : Agent.MovementControlFlag.None);
		float b = ((_backing > 0f) ? (-1f) : ((!flag) ? ((MathF.Abs(num2) > 1.2f && Rider.Length > 7f) ? (-1f) : 1f) : ((Rider.Length > 1.5f) ? (-1f) : 0f)));
		Agent.MovementInputVector = new Vec2(0f, b);
	}

	// Before the first shot: ride at the player's side instead of spoiling the stalk.
	private void StayBeside(float dt, Agent player)
	{
		Agent.MovementFlags = Agent.MovementControlFlag.None;
		_drawn = false;
		Vec2 place = Agent.Position.AsVec2;
		Vec2 facing = player.GetMovementDirection();
		Vec2 goal = player.Position.AsVec2 + new Vec2(facing.y, 0f - facing.x) * 5f - facing * 2f;
		float distance = place.Distance(goal);
		_untilPath -= dt;
		if (_untilPath <= 0f)
		{
			_untilPath = 0.4f;
			_way = NextPoint(place, goal);
		}
		if (distance < 4f)
		{
			Agent.MovementInputVector = new Vec2(0f, (Rider.Length > 1.5f) ? (-1f) : 0f);
			return;
		}
		float turn = Angle((Agent.MountAgent ?? Agent).GetMovementDirection(), (_way - place).Normalized());
		Agent.MovementFlags = (MathF.Abs(turn) < 0.06f) ? Agent.MovementControlFlag.None : ((turn > 0f) ? Agent.MovementControlFlag.TurnLeft : Agent.MovementControlFlag.TurnRight);
		Agent.LookDirection = (_way - place).Normalized().ToVec3();
		// Keep to the player's pace: a gallop past them would scare the herd.
		bool tooFast = Rider.Length > player.Velocity.Length + MathF.Min(4f, distance * 0.3f);
		Agent.MovementInputVector = new Vec2(0f, tooFast ? 0f : 1f);
	}

	private static bool TryGetNav(Scene scene, Vec2 point, float nearHeight, out WorldPosition result, float depth)
	{
		Vec3 spot = new Vec3(point.x, point.y, nearHeight + 50f);
		spot.z = scene.GetGroundHeightAtPosition(spot);
		result = new WorldPosition(scene, spot);
		return result.GetNavMesh() != UIntPtr.Zero && scene.GetWaterLevelAtPosition(point, false, true) - spot.z <= depth;
	}

	private Vec2 Goal(Vec2 place, Vec2 prey, float distance)
	{
		if (distance > _range * 1.2f)
		{
			return prey;
		}
		Vec2 asVec = _target.Velocity.AsVec2;
		asVec = ((asVec.Length > 2f) ? asVec.Normalized() : (prey - place).Normalized());
		float num = MathF.Min(12f, _range * 0.4f);
		Vec2 vec = prey + asVec * 12f + new Vec2(asVec.y, 0f - asVec.x) * num;
		if (!Agent.Mission.IsPositionInsideBoundaries(vec))
		{
			return prey;
		}
		return vec;
	}

	private Vec2 NextPoint(Vec2 place, Vec2 goal)
	{
		Scene scene = Agent.Mission.Scene;
		WorldPosition position = Agent.GetWorldPosition();
		if (!TryGetNav(scene, goal, Agent.Position.z, out var result, 0.7f) && !TryGetNav(scene, goal = _target.Position.AsVec2, Agent.Position.z, out result, 0.7f))
		{
			return goal;
		}
		if (position.GetNavMesh() == UIntPtr.Zero || scene.IsLineToPointClear(ref position, ref result, 1f))
		{
			return goal;
		}
		NavigationPath navigationPath = new NavigationPath();
		if (!scene.GetPathBetweenAIFaces(position.GetNavMesh(), result.GetNavMesh(), place, goal, 1f, navigationPath, null))
		{
			return goal;
		}
		for (int i = 0; i < navigationPath.Size; i++)
		{
			if (navigationPath[i].Distance(place) > 4f)
			{
				return navigationPath[i];
			}
		}
		return goal;
	}

	private void Shoot(float dt, Agent player)
	{
		Vec3 vec = Aim(Agent.GetEyeGlobalPosition());
		Agent.LookDirection = vec;
		Agent.ActionCodeType currentActionType = Agent.GetCurrentActionType(1);
		float num = Angle((Agent.MountAgent ?? Agent).GetMovementDirection(), vec.AsVec2.Normalized());
		bool flag = _target.Position.Distance(Agent.Position) < _range * 1.15f && num > -0.9f && num < 2.2f && !InDanger(player, vec) && CanSee();
		_pause -= dt;
		if (!_drawn)
		{
			Agent.MovementFlags = _steering;
			if (_pause > 0f || !flag)
			{
				return;
			}
			_drawn = true;
			_held = 0f;
			_hold = MBRandom.RandomFloatRanged(0.5f, 1.1f) + 0.6f * (1f - _skill);
		}
		Agent.MovementFlags = _steering | Agent.MovementControlFlag.AttackUp;
		_held += dt;
		if (currentActionType == Agent.ActionCodeType.ReadyRanged)
		{
			_hold -= dt;
		}
		if ((_hold <= 0f && (flag || _held > 5f)) || _held > 9f)
		{
			Agent.MovementFlags = _steering;
			_drawn = false;
			_pause = MBRandom.RandomFloatRanged(0.3f, 1f) + (1f - _skill);
		}
	}

	private static float Error(float spread)
	{
		return (MBRandom.RandomFloat + MBRandom.RandomFloat + MBRandom.RandomFloat - 1.5f) * 2f * spread;
	}

	private Vec3 Aim(Vec3 from)
	{
		Agent agent = _target;
		Vec3 vec = agent.CollisionCapsuleCenter - from;
		float num = MathF.Max(15f, _missileSpeed);
		float num2 = 0f;
		Vec3 vec2 = vec;
		for (int i = 0; i < 3; i++)
		{
			float length = vec2.Length;
			num2 = ((_friction > 0f) ? (((float)Math.Exp(_friction * length) - 1f) / (_friction * num)) : (length / num));
			vec2 = vec + (agent.Velocity - Rider) * num2;
			vec2.z += 4.905f * num2 * num2;
		}
		return vec2.NormalizedCopy();
	}

	private bool CanSee()
	{
		Vec3 eyeGlobalPosition = Agent.GetEyeGlobalPosition();
		Vec3 collisionCapsuleCenter = _target.CollisionCapsuleCenter;
		if (Agent.Mission.Scene.RayCastForClosestEntityOrTerrain(eyeGlobalPosition, collisionCapsuleCenter, out var collisionDistance))
		{
			return collisionDistance > eyeGlobalPosition.Distance(collisionCapsuleCenter) - 1f;
		}
		return true;
	}

	private bool InDanger(Agent player, Vec3 aim)
	{
		Vec3 vec = player.Position - Agent.Position;
		float num = Vec3.DotProduct(vec, aim);
		if (num > 0f && num < _target.Position.Distance(Agent.Position) + 10f)
		{
			return (vec - aim * num).Length < 3f;
		}
		return false;
	}

	public void OnShot(Vec3 position, Vec3 velocity)
	{
		Shots++;
		_missileSpeed = (velocity - Rider).Length;
		Mission.Missile missile = Agent.Mission.MissilesList.LastOrDefault((Mission.Missile m) => m.ShooterAgent == Agent);
		if (missile != null && _target != null)
		{
			float spread = MathF.Lerp(0.06f, 0.01f, _skill);
			Vec3 vec = (Aim(position) + new Vec3(Error(spread), Error(spread), Error(spread))).NormalizedCopy();
			Vec3 velocity2 = vec * _missileSpeed + Rider;
			missile.SetVelocity(in velocity2);
		}
		for (EquipmentIndex equipmentIndex = EquipmentIndex.WeaponItemBeginSlot; equipmentIndex < EquipmentIndex.NumAllWeaponSlots; equipmentIndex++)
		{
			MissionWeapon missionWeapon = Agent.Equipment[equipmentIndex];
			if (!missionWeapon.IsEmpty && missionWeapon.IsAnyConsumable() && missionWeapon.Amount <= 1)
			{
				Agent.SetWeaponAmountInSlot(equipmentIndex, missionWeapon.ModifiedMaxAmount, enforcePrimaryItem: true);
			}
		}
	}

	private static float Angle(Vec2 from, Vec2 to)
	{
		return MathF.Atan2(from.x * to.y - from.y * to.x, Vec2.DotProduct(from, to));
	}
}

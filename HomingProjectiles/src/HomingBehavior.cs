using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace HomingProjectiles
{
    // A "mission behavior" is code that runs inside a 3D scene. Every frame this one looks at
    // each projectile in the air, picks an enemy for it, and turns it a little toward that enemy.
    public class HomingBehavior : MissionLogic
    {
        private const float SearchInterval = 0.1f;    // A projectile without a target looks again 10 times a second.
        private const int MaxSearchesPerFrame = 30;   // Keeps huge battles smooth when everyone's arrows home.
        private const int MaxCandidatesChecked = 5;   // How many of the best targets we test for a clear path.
        private const float GiveUpAngle = 100f;       // Target is now behind the projectile: it missed.

        // What we remember about one projectile in flight.
        private class Flight
        {
            public Agent Target;      // Who it's chasing (null = nobody yet).
            public float NextSearch;  // When it may look for a target again.
            public bool Finished;     // It flew past its target, so leave it alone from now on.
            public int LastSeen;      // Number of the last frame it was still in the air.
        }

        private readonly Dictionary<Mission.Missile, Flight> _flights = new Dictionary<Mission.Missile, Flight>();
        private readonly List<Mission.Missile> _landed = new List<Mission.Missile>();
        private readonly List<KeyValuePair<float, Agent>> _candidates = new List<KeyValuePair<float, Agent>>();
        private int _frame;
        private int _searchesLeft;
        private bool _broken; // Set if something unexpected goes wrong, so a bug can't crash your battle.

        public override void OnMissionTick(float dt)
        {
            Settings settings = Settings.Instance;
            if (settings == null || _broken)
            {
                return;
            }

            try
            {
                CheckToggleKey(settings);
                if (!settings.Enabled || dt <= 0f)
                {
                    _flights.Clear();
                    return;
                }
                SteerAll(settings, dt);
            }
            catch (Exception e)
            {
                _broken = true;
                Debug.Print("[HomingProjectiles] " + e);
                InformationManager.DisplayMessage(new InformationMessage(
                    "Homing Projectiles hit an error and switched off for this battle.", Colors.Red));
            }
        }

        private void SteerAll(Settings settings, float dt)
        {
            _frame++;
            _searchesLeft = MaxSearchesPerFrame;

            // The game's own list of everything currently flying.
            var missiles = Mission.MissilesList;
            for (int i = 0; i < missiles.Count; i++)
            {
                Mission.Missile missile = missiles[i];
                if (missile == null || !ShouldHome(missile, settings))
                {
                    continue;
                }
                if (!_flights.TryGetValue(missile, out Flight flight))
                {
                    flight = new Flight();
                    _flights[missile] = flight;
                }
                flight.LastSeen = _frame;
                Guide(missile, flight, settings, dt);
            }

            ForgetLanded();
        }

        // Moves one projectile's direction toward its target.
        private void Guide(Mission.Missile missile, Flight flight, Settings settings, float dt)
        {
            if (flight.Finished)
            {
                return;
            }

            Vec3 position = missile.GetPosition();
            Vec3 velocity = missile.GetVelocity();
            float speed = HomingMath.Length(velocity);
            if (speed < 1f)
            {
                return; // Practically stopped.
            }

            Agent shooter = missile.ShooterAgent;

            // The target died or left while we were in the air: look for another.
            if (flight.Target != null && !IsValidTarget(flight.Target))
            {
                flight.Target = null;
            }
            if (flight.Target == null)
            {
                float now = Mission.CurrentTime;
                if (now < flight.NextSearch || _searchesLeft <= 0 || !shooter.IsActive())
                {
                    return;
                }
                _searchesLeft--;
                flight.NextSearch = now + SearchInterval;
                flight.Target = FindTarget(shooter, position, velocity, settings);
                if (flight.Target == null)
                {
                    return; // Nobody suitable: it flies like a normal arrow.
                }
            }

            Vec3 targetPosition = AimPoint(flight.Target, settings);
            if (HomingMath.AngleBetween(velocity, targetPosition - position) > HomingMath.ToRadians(GiveUpAngle))
            {
                flight.Finished = true; // Missed. Without this it would circle the target like a fly.
                return;
            }

            // A rider moves with their horse, so use the horse's speed for them.
            Agent mover = flight.Target.MountAgent ?? flight.Target;
            Vec3 aim = HomingMath.PredictTarget(position, speed, targetPosition, mover.AverageVelocity);
            float maxTurn = HomingMath.ToRadians(settings.TurnRate) * dt;
            Vec3 newVelocity = HomingMath.Steer(velocity, aim - position, maxTurn);

            // Hand the new direction to the game engine, which does the actual flying and hitting.
            missile.SetVelocity(in newVelocity);
        }

        // Picks the enemy closest to where the projectile is heading, with nothing in the way.
        private Agent FindTarget(Agent shooter, Vec3 position, Vec3 velocity, Settings settings)
        {
            float cone = HomingMath.ToRadians(settings.ConeAngle);
            _candidates.Clear();

            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent agent = agents[i];
                if (!IsValidTarget(agent) || agent == shooter)
                {
                    continue;
                }
                Vec3 toTarget = AimPoint(agent, settings) - position;
                if (HomingMath.Length(toTarget) > settings.Range
                    || HomingMath.AngleBetween(velocity, toTarget) > cone
                    || !shooter.IsEnemyOf(agent))
                {
                    continue;
                }
                _candidates.Add(new KeyValuePair<float, Agent>(HomingMath.Score(velocity, toTarget), agent));
            }

            _candidates.Sort((a, b) => a.Key.CompareTo(b.Key)); // Best first.
            for (int i = 0; i < _candidates.Count && i < MaxCandidatesChecked; i++)
            {
                Agent candidate = _candidates[i].Value;
                if (!settings.NeedLineOfSight || HasClearPath(shooter, candidate, position, AimPoint(candidate, settings)))
                {
                    return candidate;
                }
            }
            return null;
        }

        // Draws an invisible line to the target and asks the game if a wall, hill or friend is on it.
        // If a friend is in the way we simply don't pick a target yet. An arrow shot over your own
        // troops' heads will find a clear line a moment later, once it's above them.
        private bool HasClearPath(Agent shooter, Agent target, Vec3 from, Vec3 to)
        {
            Vec3 line = to - from;
            float distance = HomingMath.Length(line);
            if (distance < 1.5f)
            {
                return true;
            }
            Vec3 start = from + line * (0.5f / distance); // Half a meter ahead, so we don't hit the arrow itself.

            if (Mission.Scene.RayCastForClosestEntityOrTerrain(start, to, out float hitDistance, 0.01f)
                && hitDistance < distance - 1.5f)
            {
                return false;
            }

            Agent inTheWay = Mission.RayCastForClosestAgent(start, to, shooter.Index, 0.2f, out _);
            if (inTheWay == null || inTheWay == target)
            {
                return true;
            }
            Agent person = inTheWay.RiderAgent ?? inTheWay; // Hit a horse? Ask whose side its rider is on.
            return person == shooter || !shooter.IsFriendOf(person);
        }

        // Only living people can be targets: not horses, animals or the dead.
        private static bool IsValidTarget(Agent agent) => agent != null && agent.IsHuman && agent.IsActive();

        private static Vec3 AimPoint(Agent agent, Settings settings) =>
            settings.AimForHead ? agent.GetEyeGlobalPosition() : agent.GetChestGlobalPosition();

        // Is this an arrow, bolt, bullet or thrown weapon, shot by someone whose projectiles should home?
        private static bool ShouldHome(Mission.Missile missile, Settings settings)
        {
            Agent shooter = missile.ShooterAgent;
            if (shooter == null || !IsHandheld(missile.Weapon))
            {
                return false;
            }

            Agent player = Agent.Main;
            if (shooter == player)
            {
                return settings.ForPlayer;
            }
            if (!settings.ForAllies && !settings.ForEnemies)
            {
                return false;
            }
            Team playerTeam = Mission.Current?.PlayerTeam;
            if (playerTeam == null || shooter.Team == null)
            {
                return false;
            }
            return shooter.Team.IsEnemyOf(playerTeam) ? settings.ForEnemies : settings.ForAllies;
        }

        // Leaves out catapult and ballista shots: those need their high arc.
        private static bool IsHandheld(MissionWeapon weapon)
        {
            WeaponComponentData data = weapon.CurrentUsageItem;
            if (data == null)
            {
                return false;
            }
            switch (data.WeaponClass)
            {
                case WeaponClass.Boulder:
                case WeaponClass.BallistaBoulder:
                case WeaponClass.BallistaStone:
                    return false;
                default:
                    return true;
            }
        }

        // Projectiles that hit something disappear from the game's list, so drop our notes on them.
        private void ForgetLanded()
        {
            _landed.Clear();
            foreach (KeyValuePair<Mission.Missile, Flight> pair in _flights)
            {
                if (pair.Value.LastSeen != _frame)
                {
                    _landed.Add(pair.Key);
                }
            }
            foreach (Mission.Missile missile in _landed)
            {
                _flights.Remove(missile);
            }
        }

        // Turns homing on or off when you press the chosen key.
        private static void CheckToggleKey(Settings settings)
        {
            if (settings.ToggleKey == null
                || !Enum.TryParse(settings.ToggleKey.SelectedValue, out InputKey key)
                || !Input.IsKeyPressed(key)
                || IsTyping())
            {
                return;
            }

            settings.Enabled = !settings.Enabled;
            InformationManager.DisplayMessage(new InformationMessage(
                settings.Enabled ? "Homing projectiles: ON" : "Homing projectiles: OFF",
                settings.Enabled ? Colors.Green : Colors.Gray));
        }

        // True when a text box on screen has the keyboard focus.
        private static bool IsTyping()
        {
            var layer = ScreenManager.FocusedLayer as GauntletLayer;
            return layer?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
        }
    }
}

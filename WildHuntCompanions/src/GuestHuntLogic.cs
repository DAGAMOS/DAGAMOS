using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WildHuntCompanions
{
    // Added to every Wild Hunt scene. Brings the guest in and counts who shot what.
    internal sealed class GuestHuntLogic : MissionLogic
    {
        private const float ScareDistance = 18f;

        private bool _started;
        private bool _failed;
        private float _wait;
        private float _untilScare;
        private GuestHunter _guest;
        private List<Agent> _animals = new List<Agent>();
        private HuntReport _report;
        private Action<Agent> _startle;

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            if (_failed) return;
            if (!Log.Guard("the guest's hunt", () => Tick(dt))) _failed = true;
        }

        private void Tick(float dt)
        {
            Agent player = Mission.MainAgent;
            if (player == null || !player.IsActive()) return;
            if (!_started)
            {
                _started = true;
                Start(player);
            }
            if (_guest == null) return;

            _wait -= dt;
            _guest.Tick(dt, _animals, player, mayShoot: _wait <= 0f);

            _untilScare -= dt;
            if (_untilScare <= 0f)
            {
                _untilScare = 2f;
                ScareClose();
            }
        }

        private void Start(Agent player)
        {
            // By now Wild Hunt has placed the player, the animals and, in a contest, the rival.
            bool contest = Mission.Agents.Any(a => a.IsHuman && a != player);
            if (contest)
            {
                // A contest is a duel with a wager. Helpers would spoil it, so the guest waits for another day.
                if (HuntPlans.Current?.HasGuest == true) Log.Show("Your hunting guest stays out of the contest.");
                return;
            }
            _animals = Mission.Agents.Where(a => !a.IsHuman && a.RiderAgent == null && a != player.MountAgent).ToList();
            if (_animals.Count == 0) return;

            Hero hero = HuntPlans.Current?.TakeGuest();
            if (hero == null) return;
            _guest = new GuestHunter(hero);
            _guest.Spawn(Mission, player);
            _wait = Settings.Current.GuestWait;
            _report = new HuntReport { GuestId = hero.StringId, Game = _animals[0].Name?.ToString().ToLowerInvariant() };
            _startle = FindStartle();
            Log.Show(hero.Name + " rides with you.");
        }

        public override void OnAgentShootMissile(Agent shooterAgent, EquipmentIndex weaponIndex, Vec3 position, Vec3 velocity,
            Mat3 orientation, bool hasRigidBody, int forcedMissileIndex)
        {
            if (_guest == null) return;
            if (shooterAgent == _guest.Agent) Log.Guard("the guest's shot", () => _guest.OnShot(position, velocity));
            else if (shooterAgent == Mission.MainAgent) _wait = Math.Min(_wait, 1f);
        }

        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            if (_report == null || affectorAgent == null || !_animals.Contains(affectedAgent)) return;
            if (agentState != AgentState.Killed && agentState != AgentState.Unconscious) return;
            if (affectorAgent == _guest.Agent)
            {
                _report.GuestKills++;
                Log.Show(_guest.Agent.Name + " brought down an animal.");
            }
            else if (affectorAgent == Mission.MainAgent) _report.PlayerKills++;
        }

        protected override void OnEndMission()
        {
            if (_report != null)
            {
                Log.Info("hunt with " + _report.GuestId + ": player " + _report.PlayerKills + ", guest " + _report.GuestKills);
                HuntPlans.Current?.Finished(_report);
            }
            base.OnEndMission();
        }

        // Wild Hunt's animals only watch for the player. This makes them notice the guest too.
        private void ScareClose()
        {
            if (_startle == null) return;
            foreach (Agent animal in _animals)
            {
                if (animal.IsActive() && animal.Velocity.Length < 3f
                    && animal.Position.Distance(_guest.Agent.Position) < ScareDistance)
                    _startle(animal);
            }
        }

        // Wild Hunt has no public way to frighten an animal, so this looks it up by name. If an update
        // renames it, the animals simply ignore the guest until the first arrow. Nothing else depends on it.
        private Action<Agent> FindStartle()
        {
            try
            {
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                object hunt = Mission.MissionBehaviors.FirstOrDefault(b => b.GetType().FullName == "WildHunt.HuntMissionLogic");
                var animals = (hunt?.GetType().GetProperty("Animals", any)?.GetValue(hunt) as System.Collections.IEnumerable)?.Cast<object>().ToList();
                if (animals == null || animals.Count == 0) return null;
                PropertyInfo agentOf = animals[0].GetType().GetProperty("Agent", any);
                MethodInfo startle = animals[0].GetType().GetMethod("Startle", any, null, Type.EmptyTypes, null);
                if (agentOf == null || startle == null) return null;
                var byAgent = animals.ToDictionary(a => (Agent)agentOf.GetValue(a));
                return agent => { if (byAgent.TryGetValue(agent, out object animal)) startle.Invoke(animal, null); };
            }
            catch (Exception e)
            {
                Log.Info("animals will not notice the guest: " + e.Message);
                return null;
            }
        }
    }
}

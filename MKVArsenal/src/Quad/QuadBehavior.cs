using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace MKVArsenal.Quad
{
    // Lives in every battle and town. Gives each quad bike its visible model and keeps it moving.
    public class QuadBehavior : MissionLogic
    {
        private const int MaxEngines = 6;            // only the nearest quads make noise
        private const float HearingDistance = 90f;

        private readonly List<Bike> _bikes = new List<Bike>();
        private bool _broken;                        // set after an error, so a bug can't ruin your battle

        // False while our own model can't be drawn, so that Patches leaves the horse visible.
        public static bool CanDraw { get; private set; } = true;

        public override void OnBehaviorInitialize()
        {
            base.OnBehaviorInitialize();
            CanDraw = true;
        }

        public override void OnAgentBuild(Agent agent, Banner banner)
        {
            if (_broken || !Patches.IsQuad(agent))
            {
                return;
            }
            Guard(() =>
            {
                // Take the horse's own ideas away: running off when hit, strolling around, rearing up.
                agent.SetAgentFlags(agent.GetAgentFlags() & ~(AgentFlag.RunsAwayWhenHit | AgentFlag.CanGetScared | AgentFlag.CanRetreat | AgentFlag.CanWander | AgentFlag.CanRear));
                _bikes.Add(new Bike(agent, Mission.Scene));
            });
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            Settings settings = Settings.Instance;
            if (_broken || settings == null || _bikes.Count == 0 || dt <= 0f)
            {
                return;
            }
            Guard(() => _bikes.ForEach(bike => bike.Brake(dt, settings.BrakeStrength)));
        }

        // Runs after everyone has moved and right before the picture is drawn, so the quad never trails behind its rider.
        public override void OnPreDisplayMissionTick(float dt)
        {
            Settings settings = Settings.Instance;
            if (_broken || settings == null || _bikes.Count == 0)
            {
                return;
            }
            Guard(() =>
            {
                Vec3 ear = Mission.GetCameraFrame().origin;
                int engines = 0;
                _bikes.Sort((a, b) => Distance(a, ear).CompareTo(Distance(b, ear)));
                foreach (Bike bike in _bikes)
                {
                    bool audible = engines < MaxEngines && Distance(bike, ear) < HearingDistance * HearingDistance;
                    if (audible && !bike.Wrecked && bike.Mount.RiderAgent != null)
                    {
                        engines++;
                    }
                    bike.Update(dt, Mission.CurrentTime, settings, audible);
                }
            });
        }

        private static float Distance(Bike bike, Vec3 from) => bike.Gone || bike.Wrecked ? float.MaxValue : bike.Mount.Position.DistanceSquared(from);

        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            Bike bike = Find(affectedAgent);
            if (bike == null)
            {
                return;
            }
            Guard(() =>
            {
                if (agentState == AgentState.Killed || agentState == AgentState.Unconscious)
                {
                    bike.Wreck();
                }
                else
                {
                    bike.Remove();
                }
            });
        }

        public override void OnAgentDeleted(Agent affectedAgent)
        {
            Bike bike = Find(affectedAgent);
            if (bike != null)
            {
                Guard(bike.Remove);
                _bikes.Remove(bike);
            }
        }

        protected override void OnEndMission()
        {
            foreach (Bike bike in _bikes)
            {
                Guard(bike.Silence);
            }
            _bikes.Clear();
        }

        private Bike Find(Agent agent) => agent == null || !agent.IsMount ? null : _bikes.Find(b => b.Mount == agent);

        private void Guard(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                _broken = true;
                CanDraw = false;
                SubModule.Report("Quad bike", e);
            }
        }
    }
}

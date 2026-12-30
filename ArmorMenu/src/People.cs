using System.Collections.Generic;
using System.Linq;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace ArmorMenu
{
    // Works out who can be picked in the menu.
    public static class People
    {
        public const float AdultAge = 18f;

        // You first, then everyone suitable nearby, closest first.
        public static List<Agent> Around(Agent player, float distance)
        {
            Vec3 here = player.Position;
            var people = new List<Agent> { player };
            people.AddRange(player.Mission.Agents
                .Where(a => a != player && IsSuitable(a, player) && a.Position.Distance(here) <= distance)
                .OrderBy(a => a.Position.Distance(here)));
            return people;
        }

        // Adults only, always: children never appear in this menu. In fights, enemies are left out too.
        public static bool IsSuitable(Agent agent, Agent player)
        {
            if (agent == null || !agent.IsActive() || !agent.IsHuman || agent.AgentVisuals == null || !IsAdult(agent)) return false;
            return agent == player || agent.Mission.Mode == MissionMode.StartUp
                || agent.Mission.Mode == MissionMode.Conversation || !agent.IsEnemyOf(player);
        }

        // Both the body in the scene and the character behind it must be 18 or older.
        private static bool IsAdult(Agent agent) =>
            agent.Character != null && agent.Age >= AdultAge && agent.Character.Age >= AdultAge;

        // The person you are facing (within about 10 degrees), or you if there is nobody there.
        public static Agent LookedAt(Agent player, List<Agent> people)
        {
            Vec2 look = player.LookDirection.AsVec2.Normalized();
            Agent best = player;
            float bestDot = 0.985f;
            foreach (Agent other in people)
            {
                if (other == player) continue;
                float dot = Vec2.DotProduct(look, (other.Position - player.Position).AsVec2.Normalized());
                if (dot > bestDot) { bestDot = dot; best = other; }
            }
            return best;
        }
    }
}

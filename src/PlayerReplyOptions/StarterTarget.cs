// StarterTarget.cs: figures out who you want to start talking to when you press the hotkey.
// Checked in this order:
//   1. The person in the open dialogue window.
//   2. The closest person standing near you in a scene (town, castle, village).
//   3. The last NPC who spoke to you.

using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.MountAndBlade;

namespace PlayerReplyOptions
{
    internal static class StarterTarget
    {
        // How close (in meters) someone must be in a scene.
        private const float MaxDistance = 6f;

        public static TalkTarget Find(TalkTarget lastSpeaker)
        {
            // 1. Dialogue window
            ConversationManager conv = Campaign.Current?.ConversationManager;
            if (conv != null && conv.IsConversationInProgress)
            {
                if (conv.OneToOneConversationHero != null)
                    return new TalkTarget { Name = conv.OneToOneConversationHero.Name.ToString(), Hero = conv.OneToOneConversationHero, Place = TalkPlace.DialogueWindow };
                if (conv.OneToOneConversationAgent != null)
                    return new TalkTarget { Name = (conv.OneToOneConversationAgent as Agent)?.Name ?? conv.OneToOneConversationAgent.Character?.Name?.ToString() ?? "this person", Place = TalkPlace.DialogueWindow };
            }

            // 2. Closest person in the scene
            Mission mission = Mission.Current;
            Agent me = mission?.MainAgent;
            if (me != null)
            {
                Agent best = null;
                float bestDist = MaxDistance;
                foreach (Agent a in mission.Agents)
                {
                    if (a == me || !a.IsHuman || !a.IsActive()) continue;
                    float d = a.Position.Distance(me.Position);
                    if (d < bestDist) { bestDist = d; best = a; }
                }
                if (best != null)
                {
                    Hero hero = (best.Character as CharacterObject)?.HeroObject;
                    return new TalkTarget { Name = hero?.Name?.ToString() ?? best.Name, Hero = hero, Place = TalkPlace.SceneCircle };
                }
            }

            // 3. Whoever spoke to us last
            return lastSpeaker;
        }
    }
}

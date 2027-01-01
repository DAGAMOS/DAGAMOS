using System;
using System.Linq;
using System.Text.RegularExpressions;
using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;

namespace WildHuntCompanions
{
    // Everything that talks to AI Influence, using only its official Submod API.
    internal static class AiBridge
    {
        public const string ModId = "WildHuntCompanions";

        // Words that mean "hunting" in English and Spanish. "Bounty hunt" or "hunting bandits" can match
        // too, so a match alone never decides anything: at most the player gets asked.
        private static readonly Regex HuntWords = new Regex(
            @"\b(hunt|hunts|hunting|caza|cazar|cacemos|cacer[ií]as?)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static void Register()
        {
            // What the character is told before answering.
            AIInfluenceApi.Prompt.RegisterTurnContext(ModId, TurnContext);

            // What the character can decide to do.
            AIInfluenceApi.Actions.Register(ModId, new ModAction
            {
                Name = "join_hunt",
                Usage = "",
                Description = "You go hunting for wild game with the player soon. Use it only when you and the player have BOTH agreed to hunt together in this talk, whoever suggested it. Not for a mere mention of hunting.",
                IsAvailable = turn => CanOffer(turn),
                Execute = call => HuntPlans.Current?.Accept(call.Line?.SpeakerId)
            });
            AIInfluenceApi.Actions.Register(ModId, new ModAction
            {
                Name = "decline_hunt",
                Usage = "",
                Description = "You refuse to go hunting with the player, or the player turned down your suggestion to hunt together.",
                IsAvailable = turn => CanOffer(turn),
                Execute = call => HuntPlans.Current?.Decline(call.Line?.SpeakerId)
            });

            AIInfluenceApi.Events.PlayerSpoke += OnPlayerSpoke;
            AIInfluenceApi.Events.NpcSpoke += OnNpcSpoke;
            Log.Info("registered with AI Influence " + AIInfluenceApi.ModVersion);
        }

        // These two can run outside the game's main thread, so they only read.
        private static bool CanOffer(PromptTurn turn)
        {
            try
            {
                if (!IsTalkWithPlayer(turn)) return false;
                var plans = HuntPlans.Current;
                return plans != null && !plans.HasGuest && Guests.WhyNot(Guests.Find(turn.Speaker.Id)) == null;
            }
            catch { return false; }
        }

        private static string TurnContext(PromptTurn turn)
        {
            try
            {
                var plans = HuntPlans.Current;
                if (plans == null || !IsTalkWithPlayer(turn)) return null;
                string id = turn.Speaker.Id;
                if (plans.GuestId == id)
                    return "You have agreed to go hunting for wild game with the player. You set out together soon.";
                if (plans.HasGuest) return null;

                string obstacle = Guests.WhyNot(Guests.Find(id));
                if (obstacle != null)
                    return plans.TalkedAboutHunt(id) ? "You cannot go hunting with the player now: " + obstacle + "." : null;

                string text = plans.ProposerId == id
                    ? "You want to go hunting for wild game with the player and came to suggest it. Bring it up in your own way. "
                    : "You are free to go hunting for wild game with the player if asked. ";
                return text + "Decide by your character, your trust in the player and your duties; you may refuse. "
                     + "Once you have both agreed, pick mod:join_hunt. If one of you refuses, pick mod:decline_hunt.";
            }
            catch { return null; }
        }

        private static bool IsTalkWithPlayer(PromptTurn turn) =>
            turn != null && turn.Kind == TalkKind.Conversation && turn.PlayerPresent
            && turn.Speaker != null && turn.Speaker.IsHero && Settings.Current.InvitesEnabled;

        private static void OnPlayerSpoke(PlayerLine line)
        {
            string id = line.AddressedId;
            if (string.IsNullOrEmpty(id) && line.ListenerHeroIds != null)
            {
                var others = line.ListenerHeroIds.Where(x => x != "main_hero").ToList();
                if (others.Count == 1) id = others[0];
            }
            HuntPlans.Current?.NotePlayerLine(id, HuntWords.IsMatch(line.Text ?? ""));
        }

        private static void OnNpcSpoke(NpcLine line)
        {
            if (line.PlayerPresent && line.SpeakerIsHero)
                HuntPlans.Current?.NoteNpcLine(line.SpeakerId, HuntWords.IsMatch(line.Text ?? ""));
        }

        // ---- Main thread, running campaign ----

        // Asks AI Influence to send the hero to the player with this reason. "busy" = try again later.
        public static bool RequestProposal(Hero hero, string game, out bool busy)
        {
            busy = false;
            if (!AIInfluenceApi.IsReady) { busy = true; return false; }
            if (AIInfluenceApi.Npcs.Get(hero.StringId) == null)
                AIInfluenceApi.Npcs.Initialize(ModId, hero.StringId);
            string reason = "You would like to go hunting for wild game together with the player"
                + (game == null ? "" : "; " + game + " have been seen nearby")
                + ". Suggest it in your own way, for a reason that fits your character.";
            bool ok = AIInfluenceApi.Npcs.RequestMeeting(ModId, hero.StringId, reason, out MeetingRefusal refusal);
            busy = !ok && (refusal == MeetingRefusal.Busy || refusal == MeetingRefusal.PlayerUnreachable);
            Log.Info("proposal by " + hero.StringId + ": " + (ok ? "on the way" : refusal.ToString()));
            return ok;
        }

        public static void CancelProposal(string heroId) => Log.Guard("cancelling a proposal", () =>
        {
            if (AIInfluenceApi.IsReady) AIInfluenceApi.Npcs.CancelMeeting(ModId, heroId);
        });

        // The guest remembers the hunt and is a little happier and more trusting.
        public static void Remember(Hero guest, HuntReport report)
        {
            if (!AIInfluenceApi.IsReady) return;
            string id = guest.StringId;
            if (AIInfluenceApi.Npcs.Get(id) == null)
                AIInfluenceApi.Npcs.Initialize(ModId, id);
            AIInfluenceApi.Npcs.AddHistoryNote(ModId, id, report.ForMemory());
            AIInfluenceApi.Npcs.AdjustTrust(ModId, id, "main_hero", report.Total > 0 ? 0.04f : 0.02f);
            AIInfluenceApi.Npcs.AddMood(ModId, id, new MoodDraft
            {
                Feeling = report.Total > 0 ? "cheerful" : "relaxed",
                Reason = report.Total > 0 ? "a good hunt with the player" : "a ride in the wild with the player, though without prey",
                Lifts = true,
                Strength = 1,
                Days = 3f
            });
        }
    }

    // What happened in one hunt with a guest.
    internal sealed class HuntReport
    {
        public string GuestId;
        public string Game;
        public int PlayerKills;
        public int GuestKills;
        public int Total => PlayerKills + GuestKills;

        public string ForMemory()
        {
            string what = Game == null ? "" : " for " + Game;
            return Total == 0
                ? "You went hunting" + what + " with the player. You both came back without prey."
                : "You went hunting" + what + " with the player. You brought down " + GuestKills + ", the player " + PlayerKills + ".";
        }
    }
}

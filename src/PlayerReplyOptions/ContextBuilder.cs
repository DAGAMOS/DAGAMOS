// ContextBuilder.cs: turns game state into short plain-English notes for the AI.
// Three kinds of context, all read on the main thread:
//   - Player: who you are (name, age, clan, kingdom, family, party...) plus your own description
//     from player_description.txt in this mod's folder, if you wrote one.
//   - Scene: where the talk happens (settlement, owner, war, siege), time of day, who else is listening.
//   - Events: what the NPC knows that might matter (recent events, world news, mood, trust in you).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.ModuleManager;

namespace PlayerReplyOptions
{
    internal static class ContextBuilder
    {
        // ---------- Player ----------
        public static string DescribePlayer(Hero me)
        {
            if (me == null) return "";
            var p = new List<string>();
            p.Add($"{(me.IsFemale ? "Woman" : "Man")}, about {(int)me.Age} years old");
            if (me.Culture != null) p.Add($"culture: {me.Culture.Name}");
            if (me.Clan != null)
                p.Add($"head of clan {me.Clan.Name} (clan tier {me.Clan.Tier}, renown {(int)me.Clan.Renown})");
            if (me.Clan?.Kingdom != null)
            {
                string role = me.IsKingdomLeader ? "ruler" : me.Clan.IsUnderMercenaryService ? "mercenary" : "vassal";
                p.Add($"{role} of {me.Clan.Kingdom.Name}");
            }
            else p.Add("not sworn to any kingdom");
            if (me.Spouse != null) p.Add($"married to {me.Spouse.Name}");
            int troops = me.PartyBelongedTo?.MemberRoster?.TotalManCount ?? 0;
            if (troops > 0) p.Add($"leads a party of {troops} men");
            if (me.IsWounded) p.Add("currently wounded");
            if (me.IsPrisoner) p.Add("currently a prisoner");

            string text = string.Join("; ", p) + ".";
            string aiInfluence = ReadAIInfluenceDescription();
            if (!string.IsNullOrWhiteSpace(aiInfluence)) text += "\nPlayer's description of their character: " + aiInfluence.Trim();
            string custom = ReadCustomDescription();
            if (!string.IsNullOrWhiteSpace(custom)) text += "\nMore about the player's character: " + custom.Trim();
            return text;
        }

        // The description you wrote in AI Influence (Content Editor > Character), kept per campaign in
        // AIInfluence/save_data/<Campaign.UniqueGameId>/prompts/playerdescription.txt, the location
        // AI Influence documents in its technical guide. We only read it; we never change it.
        private static string ReadAIInfluenceDescription()
        {
            try
            {
                string id = Campaign.Current?.UniqueGameId;
                if (string.IsNullOrEmpty(id)) return null;
                string path = Path.Combine(ModuleHelper.GetModuleFullPath("AIInfluence"), "save_data", id, "prompts", "playerdescription.txt");
                if (!File.Exists(path)) return null;
                string t = File.ReadAllText(path);
                return t.Length > 2500 ? t.Substring(0, 2500) : t;
            }
            catch (Exception) { return null; }
        }

        // Your own text about your character: Modules/PlayerReplyOptions/player_description.txt
        private static string ReadCustomDescription()
        {
            try
            {
                string path = Path.Combine(ModuleHelper.GetModuleFullPath("PlayerReplyOptions"), "player_description.txt");
                if (!File.Exists(path)) return null;
                // Lines starting with # are notes for you and are ignored.
                string t = string.Join("\n", File.ReadAllLines(path).Where(l => !l.TrimStart().StartsWith("#")));
                return t.Length > 1500 ? t.Substring(0, 1500) : t;
            }
            catch (Exception) { return null; }
        }

        // ---------- Scene ----------
        public static string DescribeScene(string settlementId, TalkPlace place, IEnumerable<string> listenerIds, Hero npc)
        {
            var s = new List<string>();
            Hero me = Hero.MainHero;

            Settlement settlement = !string.IsNullOrEmpty(settlementId) ? Settlement.Find(settlementId) : me?.CurrentSettlement;
            if (settlement != null)
            {
                string kind = settlement.IsTown ? "town" : settlement.IsCastle ? "castle" : settlement.IsVillage ? "village" : "place";
                string where = $"In the {kind} of {settlement.Name}";
                if (settlement.MapFaction != null) where += $" ({settlement.MapFaction.Name})";
                if (settlement.OwnerClan != null) where += $", held by clan {settlement.OwnerClan.Name}";
                s.Add(where);
                if (settlement.Town != null && settlement.Town.IsUnderSiege) s.Add("the settlement is under siege");
                if (me?.MapFaction != null && settlement.MapFaction != null && settlement.MapFaction != me.MapFaction &&
                    FactionManager.IsAtWarAgainstFaction(me.MapFaction, settlement.MapFaction))
                    s.Add("this is enemy territory for the player");
            }
            else s.Add("Out in the open countryside");

            s.Insert(0, DescribeTime());
            s.Add(place == TalkPlace.SceneCircle ? "talking face to face in the street or hall" : "talking in a private conversation");

            if (npc != null && me != null && npc.MapFaction != null && me.MapFaction != null && npc.MapFaction != me.MapFaction)
            {
                bool war = FactionManager.IsAtWarAgainstFaction(me.MapFaction, npc.MapFaction);
                s.Add($"{npc.Name}'s faction ({npc.MapFaction.Name}) is {(war ? "AT WAR with" : "at peace with")} the player's");
            }

            var others = (listenerIds ?? Enumerable.Empty<string>())
                .Where(id => id != "main_hero" && id != npc?.StringId)
                .Select(id => Hero.Find(id)?.Name?.ToString())
                .Where(n => n != null).Take(5).ToList();
            if (others.Count > 0) s.Add("also listening: " + string.Join(", ", others));

            return string.Join("; ", s) + ".";
        }

        // ---------- Time ----------
        // e.g. "Time: late evening (about 21:00), autumn, year 1084"
        public static string DescribeTime()
        {
            CampaignTime now = CampaignTime.Now;
            int hour = (int)now.CurrentHourInDay;
            string part =
                hour < 5 ? "deep night" :
                hour < 7 ? "dawn" :
                hour < 11 ? "morning" :
                hour < 14 ? "midday" :
                hour < 18 ? "afternoon" :
                hour < 20 ? "evening, around sunset" :
                hour < 23 ? "late evening, after dark" : "night";
            return $"Time: {part} (about {hour:00}:00), {now.GetSeasonOfYear.ToString().ToLowerInvariant()}, year {now.GetYear}";
        }

        // ---------- Events, mood and trust ----------
        public static string DescribeEvents(Hero npc, NpcKnowledge knowledge)
        {
            if (npc == null || !SafeReady()) return "";
            var lines = new List<string>();
            try
            {
                NpcRelations rel = AIInfluenceApi.Npcs.GetRelations(npc.StringId);
                if (rel != null)
                {
                    if (!string.IsNullOrEmpty(rel.Mood))
                        lines.Add($"{npc.Name}'s mood: {rel.Mood}" + (string.IsNullOrEmpty(rel.MoodReason) ? "" : $" ({rel.MoodReason})"));
                    NpcBond bond = rel.With("main_hero");
                    if (bond != null)
                        lines.Add($"{npc.Name}'s trust in the player: {(bond.Trust >= 0.66f ? "high" : bond.Trust >= 0.33f ? "moderate" : "low")}");
                }

                // Things that happened around this NPC recently (newest last).
                if (knowledge != null)
                    foreach (NpcRecentEvent e in knowledge.RecentEvents.OrderBy(e => e.CampaignDay).Reverse().Take(3).Reverse())
                        lines.Add("Recent: " + Trim(e.Description, 220));

                // World news they know about: the player's own deeds first, then the most important.
                var news = AIInfluenceApi.Npcs.GetKnownWorldEvents(npc.StringId)
                    .OrderByDescending(e => e.PlayerInvolved).ThenByDescending(e => e.Importance).Take(4);
                foreach (WorldEventInfo e in news)
                    lines.Add($"News{(e.PlayerInvolved ? " (involves the player)" : "")}: {e.Title}. {Trim(e.Description, 220)}");
            }
            catch (Exception) { /* missing data is fine */ }
            return string.Join("\n", lines);
        }

        private static bool SafeReady() { try { return AIInfluenceApi.IsReady; } catch { return false; } }

        private static string Trim(string s, int max) => s == null ? "" : (s.Length > max ? s.Substring(0, max) + "..." : s);
    }
}

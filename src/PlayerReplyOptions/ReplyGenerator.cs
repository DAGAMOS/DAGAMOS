// ReplyGenerator.cs: builds the request we send to Player2 and turns its answer into reply options.
//
// It works in two halves:
//   1. TakeSnapshot() runs on the game's main thread and copies everything we need
//      (your traits, the NPC, recent lines). Game data must only be read on the main thread.
//   2. Generate() runs in the background with that copy, so the game never freezes while the AI thinks.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;

namespace PlayerReplyOptions
{
    // One suggested reply: a short tone label ("Honorable") and the line itself.
    internal sealed class ReplyOption
    {
        public string Tone;
        public string Text;
    }

    // Everything the background request needs, copied from the game.
    internal sealed class ConversationSnapshot
    {
        public string PlayerName, PlayerDescription, PlayerTraits;
        public string NpcName, NpcPersonality;
        public string LastNpcLine;
        public List<string> RecentLines = new List<string>();
        public int OptionCount;
    }

    internal static class ReplyGenerator
    {
        // How many earlier lines of the conversation we send as context.
        private const int HistoryLines = 14;

        public static ConversationSnapshot TakeSnapshot(NpcLine line, IReadOnlyList<string> ourOwnLog, int optionCount)
        {
            Hero me = Hero.MainHero;
            var snap = new ConversationSnapshot
            {
                PlayerName = me?.Name?.ToString() ?? "the player",
                PlayerDescription = DescribePlayer(me),
                PlayerTraits = DescribeTraits(me),
                NpcName = line.SpeakerName,
                LastNpcLine = line.Text,
                OptionCount = Math.Max(4, optionCount),
            };

            // Prefer AI Influence's own memory of this conversation; fall back to the lines we logged ourselves
            // (residents in towns often have no AI Influence data).
            IReadOnlyList<string> history = null;
            try
            {
                if (AIInfluenceApi.IsReady && line.SpeakerIsHero)
                {
                    NpcKnowledge npc = AIInfluenceApi.Npcs.Get(line.SpeakerId);
                    if (npc != null)
                    {
                        snap.NpcPersonality = npc.Personality;
                        history = npc.ConversationHistory;
                    }
                }
            }
            catch (Exception) { /* no data: use our own log */ }

            if (history == null || history.Count == 0) history = ourOwnLog;
            snap.RecentLines = history.Skip(Math.Max(0, history.Count - HistoryLines)).ToList();
            return snap;
        }

        // Background thread: ask Player2 and parse the answer. Throws on failure.
        public static List<ReplyOption> Generate(ConversationSnapshot s)
        {
            string system =
                "You write reply options for the PLAYER's character in a Mount & Blade II: Bannerlord conversation. " +
                "The NPC just finished speaking and is waiting for the player's answer. " +
                $"Write exactly {s.OptionCount} different replies the player could say next.\n" +
                "Rules:\n" +
                "- Each reply is 1 or 2 sentences, spoken in first person by the player, in a medieval tone.\n" +
                "- Write in the same language the NPC used.\n" +
                "- Make the first reply fit the player's personality traits most closely.\n" +
                "- Make the others clearly different in intent and tone (for example: diplomatic, bold or threatening, " +
                "curious or probing, humorous, generous, cunning). Avoid near-duplicates.\n" +
                "- Stay consistent with what was already said. Don't invent big facts about the player.\n" +
                "- 'tone' is a 1 to 2 word label in the same language, like \"Honorable\" or \"Cunning\".\n" +
                "Answer with ONLY this JSON and nothing else:\n" +
                "{\"options\":[{\"tone\":\"...\",\"text\":\"...\"}]}";

            var user = new StringBuilder();
            user.AppendLine($"Player character: {s.PlayerName}. {s.PlayerDescription}");
            user.AppendLine($"Player personality traits: {s.PlayerTraits}");
            user.AppendLine($"Talking to: {s.NpcName}.");
            if (!string.IsNullOrWhiteSpace(s.NpcPersonality))
                user.AppendLine($"{s.NpcName}'s personality: {Trim(s.NpcPersonality, 600)}");
            if (s.RecentLines.Count > 0)
            {
                user.AppendLine("Conversation so far (oldest first):");
                foreach (string l in s.RecentLines) user.AppendLine(Trim(l, 500));
            }
            user.AppendLine($"{s.NpcName} just said: \"{s.LastNpcLine}\"");
            user.AppendLine($"Write {s.OptionCount} reply options for {s.PlayerName}.");

            string answer = Player2Client.Complete(system, user.ToString());
            List<ReplyOption> options = Parse(answer);
            if (options.Count == 0)
                throw new Exception("Player2's answer had no options in it.");
            return options;
        }

        // Reads {"options":[{"tone":..,"text":..}, ...]}. If the AI ignored the format,
        // we fall back to treating each non-empty line as an option.
        private static List<ReplyOption> Parse(string answer)
        {
            var result = new List<ReplyOption>();
            List<string> texts = Json.FindAllStrings(answer, "text");
            List<string> tones = Json.FindAllStrings(answer, "tone");
            for (int i = 0; i < texts.Count; i++)
                if (!string.IsNullOrWhiteSpace(texts[i]))
                    result.Add(new ReplyOption { Text = texts[i].Trim(), Tone = i < tones.Count ? tones[i].Trim() : "" });

            if (result.Count == 0)
            {
                foreach (string raw in answer.Split('\n'))
                {
                    string l = raw.Trim().TrimStart('-', '*', ' ', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ')').Trim();
                    if (l.Length > 3 && !l.StartsWith("{") && !l.StartsWith("}"))
                        result.Add(new ReplyOption { Text = l, Tone = "" });
                }
            }
            return result;
        }

        private static string DescribePlayer(Hero me)
        {
            if (me == null) return "";
            var parts = new List<string>();
            if (me.Culture != null) parts.Add($"Culture: {me.Culture.Name}");
            if (me.Clan != null) parts.Add($"Clan: {me.Clan.Name}");
            if (me.Clan?.Kingdom != null) parts.Add($"Kingdom: {me.Clan.Kingdom.Name}");
            parts.Add(me.IsFemale ? "Woman" : "Man");
            return string.Join(". ", parts) + ".";
        }

        // Bannerlord traits go from -2 to +2. We turn them into words the AI understands.
        public static string DescribeTraits(Hero me)
        {
            if (me == null) return "unknown";
            var words = new List<string>
            {
                Word(me.GetTraitLevel(DefaultTraits.Mercy), "merciful", "cruel"),
                Word(me.GetTraitLevel(DefaultTraits.Valor), "brave", "cautious"),
                Word(me.GetTraitLevel(DefaultTraits.Honor), "honorable", "deceitful"),
                Word(me.GetTraitLevel(DefaultTraits.Generosity), "generous", "greedy"),
                Word(me.GetTraitLevel(DefaultTraits.Calculating), "calculating", "impulsive"),
            };
            words.RemoveAll(string.IsNullOrEmpty);
            return words.Count == 0 ? "balanced, no strong traits" : string.Join(", ", words);
        }

        private static string Word(int level, string positive, string negative)
        {
            switch (level)
            {
                case 2: return "very " + positive;
                case 1: return positive;
                case -1: return negative;
                case -2: return "very " + negative;
                default: return null;
            }
        }

        private static string Trim(string s, int max) => s == null ? "" : (s.Length > max ? s.Substring(0, max) + "..." : s);
    }
}

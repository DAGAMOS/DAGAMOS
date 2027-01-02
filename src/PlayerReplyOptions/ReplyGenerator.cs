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
        public string SceneContext;    // where, when, who else is there
        public string EventsContext;   // news, recent events, mood, trust
        public string Guidance;        // your own direction typed in the panel
        public string LastTalk;        // "Last time they talked before this conversation: 12 days ago."

        // Conversation starters (no NPC line to answer yet).
        public bool IsStarter;
        public bool HasMet;
        public string Relation;     // e.g. "friendly (relation 25)"
    }

    // Who you want to talk to, found by StarterTarget.Find().
    internal sealed class TalkTarget
    {
        public string Name;
        public Hero Hero;           // null for town residents and other non-heroes
        public TalkPlace Place;
    }

    internal static class ReplyGenerator
    {
        // How many earlier lines of the conversation we send as context.
        private static int HistoryLines => Settings.Current.HistoryLines;

        public static ConversationSnapshot TakeSnapshot(NpcLine line, IReadOnlyList<string> ourOwnLog, int optionCount)
        {
            Hero me = Hero.MainHero;
            var snap = new ConversationSnapshot
            {
                PlayerName = me?.Name?.ToString() ?? "the player",
                PlayerDescription = Settings.Current.IncludePlayer ? ContextBuilder.DescribePlayer(me) : "",
                PlayerTraits = DescribeTraits(me),
                NpcName = line.SpeakerName,
                LastNpcLine = line.Text,
                OptionCount = Math.Max(4, optionCount),
            };

            // Prefer AI Influence's own memory of this conversation; fall back to the lines we logged ourselves
            // (residents in towns often have no AI Influence data).
            IReadOnlyList<string> history = null;
            Hero npcHero = line.SpeakerIsHero ? Hero.Find(line.SpeakerId) : null;
            NpcKnowledge npc = null;
            try
            {
                if (AIInfluenceApi.IsReady && line.SpeakerIsHero)
                {
                    npc = AIInfluenceApi.Npcs.Get(line.SpeakerId);
                    if (npc != null)
                    {
                        snap.NpcPersonality = npc.Personality;
                        history = npc.ConversationHistory;
                    }
                }
            }
            catch (Exception) { /* no data: use our own log */ }

            if (Settings.Current.IncludeScene)
                snap.SceneContext = ContextBuilder.DescribeScene(line.SettlementId, line.Place, line.ListenerHeroIds, npcHero);
            if (Settings.Current.IncludeEvents)
                snap.EventsContext = ContextBuilder.DescribeEvents(npcHero, npc);
            snap.LastTalk = ContextBuilder.DescribeLastTalk(npcHero, npc, isNewConversation: false);

            if (history == null || history.Count == 0) history = ourOwnLog;
            snap.RecentLines = history.Skip(Math.Max(0, history.Count - HistoryLines)).ToList();
            return snap;
        }

        // Snapshot for conversation starters: greet someone new, or pick a past conversation back up.
        public static ConversationSnapshot TakeStarterSnapshot(TalkTarget target, IReadOnlyList<string> ourOwnLog, int optionCount)
        {
            Hero me = Hero.MainHero;
            var snap = new ConversationSnapshot
            {
                IsStarter = true,
                PlayerName = me?.Name?.ToString() ?? "the player",
                PlayerDescription = Settings.Current.IncludePlayer ? ContextBuilder.DescribePlayer(me) : "",
                PlayerTraits = DescribeTraits(me),
                NpcName = target.Name,
                OptionCount = Math.Max(4, optionCount),
            };

            IReadOnlyList<string> history = null;
            if (target.Hero != null)
            {
                Hero h = target.Hero;
                int rel = (int)h.GetRelationWithPlayer();
                snap.Relation = (rel >= 20 ? "friendly" : rel <= -20 ? "hostile" : "neutral") + $" (relation {rel})";
                var about = new List<string>();
                if (h.Clan != null) about.Add($"of clan {h.Clan.Name}");
                if (h.Culture != null) about.Add(h.Culture.Name.ToString());
                if (h.Occupation != Occupation.NotAssigned) about.Add(h.Occupation.ToString().ToLowerInvariant());
                if (about.Count > 0) snap.NpcName += $" ({string.Join(", ", about)})";

                NpcKnowledge npc = null;
                try
                {
                    if (AIInfluenceApi.IsReady)
                    {
                        npc = AIInfluenceApi.Npcs.Get(h.StringId);
                        if (npc != null)
                        {
                            snap.NpcPersonality = npc.Personality;
                            history = npc.ConversationHistory;
                        }
                    }
                }
                catch (Exception) { }
                if (Settings.Current.IncludeEvents)
                    snap.EventsContext = ContextBuilder.DescribeEvents(h, npc);
                snap.LastTalk = ContextBuilder.DescribeLastTalk(h, npc, isNewConversation: false);

                // Have we really talked before? Ask AI Influence how many talks it counted with the player.
                // (The game's own "has met" flag turns on the moment a conversation opens, so it can't be trusted here.)
                try
                {
                    if (AIInfluenceApi.IsReady)
                        snap.HasMet = (AIInfluenceApi.Npcs.GetRelations(h.StringId)?.With("main_hero")?.Interactions ?? 0) > 0;
                }
                catch (Exception) { }
            }
            if (Settings.Current.IncludeScene)
                snap.SceneContext = ContextBuilder.DescribeScene(null, target.Place, null, target.Hero);

            // Only real spoken lines count as a past conversation ([System: ...] and [Event: ...] notes don't),
            // and the greeting the NPC just said when the window opened doesn't either.
            var spoken = (history ?? new List<string>()).Where(IsSpokenLine).ToList();
            if (spoken.Count == 0) spoken = ourOwnLog.Where(IsSpokenLine).ToList();   // our log only holds lines with this person
            // Talked before = AI Influence counted a talk, or the player actually said something to them.
            bool pastTalk = snap.HasMet ||
                            spoken.Any(l => l.StartsWith("Player:") || l.StartsWith(snap.PlayerName + ":"));
            snap.HasMet = pastTalk;
            snap.RecentLines = pastTalk ? spoken.Skip(Math.Max(0, spoken.Count - HistoryLines)).ToList() : new List<string>();
            return snap;
        }

        // Length and format rules, from the MCM settings.
        private static string LengthAndFormatRules()
        {
            Settings c = Settings.Current;
            string rules = $"- Length: one paragraph at most (about {c.MaxWords} words max), no line breaks. Most should be shorter.\n";
            rules += c.UseActions
                ? "- Format: put actions or gestures between asterisks, then the spoken words without quotes, " +
                  "e.g. *bows slightly* Well met, my lady. Actions are optional; use them only when they add something.\n"
                : "- Format: spoken words only, without quotes and without actions in asterisks.\n";
            return rules;
        }

        // Safety net: one paragraph, no line breaks, and never longer than MaxReplyChars
        // (cut at the end of a sentence when possible).
        private static int MaxReplyChars => Math.Max(200, Settings.Current.MaxWords * 8);
        private static string OneParagraph(string text)
        {
            string t = System.Text.RegularExpressions.Regex.Replace(text ?? "", @"\s+", " ").Trim().Trim('"');
            if (t.Length <= MaxReplyChars) return t;
            string cut = t.Substring(0, MaxReplyChars);
            int end = Math.Max(cut.LastIndexOf(". "), Math.Max(cut.LastIndexOf("! "), cut.LastIndexOf("? ")));
            return end > 100 ? cut.Substring(0, end + 1) : cut.TrimEnd() + "...";
        }

        private static bool IsSpokenLine(string l) => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("[");

        // Background thread: ask Player2 and parse the answer. Throws on failure.
        public static List<ReplyOption> Generate(ConversationSnapshot s)
        {
            if (s.IsStarter) return GenerateStarters(s);

            string system =
                "You write reply options for the PLAYER's character in a Mount & Blade II: Bannerlord conversation. " +
                "The NPC just finished speaking and is waiting for the player's answer. " +
                $"Write exactly {s.OptionCount} different replies the player could say next.\n" +
                "Rules:\n" +
                "- Each reply is spoken in first person by the player, in a medieval tone.\n" +
                LengthAndFormatRules() +

                "- Write in the same language the NPC used.\n" +
                "- Make the first reply fit the player's personality traits most closely.\n" +
                "- Make the others clearly different in intent and tone (for example: diplomatic, bold or threatening, " +
                "curious or probing, humorous, generous, cunning). Avoid near-duplicates.\n" +
                "- Stay consistent with what was already said. Don't invent big facts about the player.\n" +
                "- Use the scene, the news and events, and the player's description when they are relevant " +
                "(for example: mention the war, the siege, a recent battle, the NPC's mood). Don't force them in.\n" +
                "- Respect the time of day: no 'good morning' at night, and late at night people are tired or wary.\n" +
                "- Fit the place: rowdy and casual in a tavern, formal in a lord's hall, guarded on the road, " +
                "practical at sea aboard ship.\n" +
                "- Fit how long it has been since they last talked: a long absence can be acknowledged, " +
                "a talk earlier today can be picked up directly.\n" +

                "- 'tone' is a 1 to 2 word label in the same language, like \"Honorable\" or \"Cunning\".\n" +
                "Answer with ONLY this JSON and nothing else:\n" +
                "{\"options\":[{\"tone\":\"...\",\"text\":\"...\"}]}";

            var user = new StringBuilder();
            user.AppendLine($"Player character: {s.PlayerName}. {s.PlayerDescription}");
            user.AppendLine($"Player personality traits: {s.PlayerTraits}");
            user.AppendLine($"Talking to: {s.NpcName}.");
            if (!string.IsNullOrWhiteSpace(s.NpcPersonality))
                user.AppendLine($"{s.NpcName}'s personality: {Trim(s.NpcPersonality, 600)}");
            if (!string.IsNullOrWhiteSpace(s.SceneContext)) user.AppendLine($"Scene and time of day: {s.SceneContext}");
            if (!string.IsNullOrWhiteSpace(s.LastTalk)) user.AppendLine(s.LastTalk);
            if (!string.IsNullOrWhiteSpace(s.EventsContext)) user.AppendLine($"What {s.NpcName} knows and feels:\n{s.EventsContext}");
            if (s.RecentLines.Count > 0)
            {
                user.AppendLine("Conversation so far (oldest first):");
                foreach (string l in s.RecentLines) user.AppendLine(Trim(l, 500));
            }
            user.AppendLine($"{s.NpcName} just said: \"{s.LastNpcLine}\"");
            AppendGuidance(user, s);
            user.AppendLine($"Write {s.OptionCount} reply options for {s.PlayerName}.");

            string answer = Player2Client.Complete(system, user.ToString());
            List<ReplyOption> options = Parse(answer);
            if (options.Count == 0)
                throw new Exception("Player2's answer had no options in it.");
            return options;
        }

        private static List<ReplyOption> GenerateStarters(ConversationSnapshot s)
        {
            bool resume = s.RecentLines.Count > 0;
            string system =
                "You write conversation openers for the PLAYER's character in a Mount & Blade II: Bannerlord conversation. " +
                "The player is about to speak first. " +
                $"Write exactly {s.OptionCount} different things the player could say to start talking.\n" +
                "Rules:\n" +
                (resume
                    ? "- They have talked before. Mix: picking up an earlier topic from the history, following up on something " +
                      "the NPC said or promised, and bringing up a fresh topic (news, war, trade, a favor, a personal question).\n"
                    : "- This is their FIRST conversation: they have never spoken before. Write introductions and " +
                      "first-meeting greetings. Do NOT refer to any past conversation, earlier meeting or shared history.\n") +
                "- Each opener is spoken in first person by the player, in a medieval tone.\n" +
                LengthAndFormatRules() +

                "- Fit the relationship: warmer if friendly, guarded or sharp if hostile.\n" +
                "- Use the scene, the news and events, and the player's description when they are relevant " +
                "(for example: mention the war, the siege, a recent battle, the NPC's mood). Don't force them in.\n" +
                "- Respect the time of day: no 'good morning' at night, and late at night people are tired or wary.\n" +
                "- Fit the place: rowdy and casual in a tavern, formal in a lord's hall, guarded on the road, " +
                "practical at sea aboard ship.\n" +
                "- Fit how long it has been since they last talked: a long absence can be acknowledged, " +
                "a talk earlier today can be picked up directly.\n" +

                "- Make the first opener fit the player's personality traits most closely; make the others clearly different " +
                "in intent and tone. Avoid near-duplicates.\n" +
                "- If there is conversation history, write in the language used there; otherwise in English.\n" +
                "- 'tone' is a 1 to 3 word label in the same language, like \"Greeting\", \"Follow-up\" or \"New topic\".\n" +
                "Answer with ONLY this JSON and nothing else:\n" +
                "{\"options\":[{\"tone\":\"...\",\"text\":\"...\"}]}";

            var user = new StringBuilder();
            user.AppendLine($"Player character: {s.PlayerName}. {s.PlayerDescription}");
            user.AppendLine($"Player personality traits: {s.PlayerTraits}");
            user.AppendLine($"Wants to talk to: {s.NpcName}.");
            user.AppendLine(s.HasMet ? "They have met before." : "They have never met.");
            if (!string.IsNullOrEmpty(s.Relation)) user.AppendLine($"Relationship: {s.Relation}.");
            if (!string.IsNullOrWhiteSpace(s.NpcPersonality))
                user.AppendLine($"Their personality: {Trim(s.NpcPersonality, 600)}");
            if (!string.IsNullOrWhiteSpace(s.SceneContext)) user.AppendLine($"Scene and time of day: {s.SceneContext}");
            if (!string.IsNullOrWhiteSpace(s.LastTalk)) user.AppendLine(s.LastTalk);
            if (!string.IsNullOrWhiteSpace(s.EventsContext)) user.AppendLine($"What {s.NpcName} knows and feels:\n{s.EventsContext}");
            if (resume)
            {
                user.AppendLine("Earlier conversation (oldest first):");
                foreach (string l in s.RecentLines) user.AppendLine(Trim(l, 500));
            }
            AppendGuidance(user, s);
            user.AppendLine($"Write {s.OptionCount} openers for {s.PlayerName}.");

            List<ReplyOption> options = Parse(Player2Client.Complete(system, user.ToString()));
            if (options.Count == 0)
                throw new Exception("Player2's answer had no options in it.");
            return options;
        }

        // Your typed direction goes last, so the AI gives it the most weight.
        private static void AppendGuidance(StringBuilder user, ConversationSnapshot s)
        {
            if (string.IsNullOrWhiteSpace(s.Guidance)) return;
            user.AppendLine($"IMPORTANT, the player's direction for these options (follow it in every option, " +
                            $"while still varying the tone): {s.Guidance}");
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
                    result.Add(new ReplyOption { Text = OneParagraph(texts[i]), Tone = i < tones.Count ? tones[i].Trim() : "" });

            if (result.Count == 0)
            {
                foreach (string raw in answer.Split('\n'))
                {
                    string l = raw.Trim().TrimStart('-', '*', ' ', '1', '2', '3', '4', '5', '6', '7', '8', '9', '.', ')').Trim();
                    if (l.Length > 3 && !l.StartsWith("{") && !l.StartsWith("}"))
                        result.Add(new ReplyOption { Text = OneParagraph(l), Tone = "" });
                }
            }
            return result;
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

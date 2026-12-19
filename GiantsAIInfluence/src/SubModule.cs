using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIInfluence.Modding;
using TaleWorlds.Library;
using TaleWorlds.ModuleManager;
using TaleWorlds.MountAndBlade;

namespace GiantsOfCalradia.AIInfluence
{
    // Tells AI Influence's characters about giants, using only AI Influence's official Submod API.
    //
    // Three pieces of text, all read from ModuleData/lore/*.txt so you can rewrite the lore
    // without touching code:
    //  1. world_lore.txt             -> every NPC knows giants exist (API: SetWorldRules).
    //  2. giant_character_notes.txt  -> an NPC who IS a giant knows it (API: RegisterCharacterNotes).
    //  3. player_lore.txt + who's in the conversation -> when giants are present, the NPC
    //     is told so this turn (API: RegisterTurnContext).
    // AI Influence places all of these where they don't slow the AI down (its prompt cache).
    public class SubModule : MBSubModuleBase
    {
        private const string ModId = "GiantsOfCalradia.AIInfluence";

        private string _characterNotes;
        private string _playerLore;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                string loreFolder = Path.Combine(ModuleHelper.GetModuleFullPath(ModId), "ModuleData", "lore");
                string worldLore = ReadLore(Path.Combine(loreFolder, "world_lore.txt"));
                _characterNotes = ReadLore(Path.Combine(loreFolder, "giant_character_notes.txt"));
                _playerLore = ReadLore(Path.Combine(loreFolder, "player_lore.txt"));

                // Set once: the world rules are the only text AI Influence keeps in its cache.
                if (!string.IsNullOrEmpty(worldLore))
                    AIInfluenceApi.Prompt.SetWorldRules(ModId, worldLore);

                // These two are called each time AI Influence builds a prompt, sometimes off the
                // main thread, so they only read GiantRegistry (a thread-safe copy of who's a giant).
                AIInfluenceApi.Prompt.RegisterCharacterNotes(ModId, NotesFor);
                AIInfluenceApi.Prompt.RegisterTurnContext(ModId, ContextFor);
                Debug.Print("[GiantsOfCalradia.AIInfluence] lore registered with AI Influence.");
            }
            catch (Exception e)
            {
                Debug.Print("[GiantsOfCalradia.AIInfluence] could not register lore: " + e);
            }
        }

        // 2. "More about you" for an NPC who is a giant.
        private string NotesFor(PromptSubject who)
        {
            if (who == null || !who.IsHero || !GiantRegistry.IsGiant(who.Id) || string.IsNullOrEmpty(_characterNotes))
                return null;
            return _characterNotes.Replace("{NAME}", who.Name ?? "You");
        }

        // 3. "Also true right now": which giants are in this conversation.
        private string ContextFor(PromptTurn turn)
        {
            if (turn == null)
                return null;

            var lines = new List<string>();
            string speakerId = turn.Speaker?.Id;
            string playerId = GiantRegistry.PlayerId;

            // The player, when they take part (talking face to face, or in a letter).
            bool playerInvolved = turn.PlayerPresent || turn.Kind == TalkKind.Letter || turn.Kind == TalkKind.Conversation;
            if (playerInvolved && GiantRegistry.IsPlayerGiant)
            {
                string howTheyKnow = turn.Kind == TalkKind.Letter
                    ? "The player is a giant, and you know it."
                    : "The player is a giant: you can plainly see how huge they are.";
                lines.Add(howTheyKnow);
                if (!string.IsNullOrEmpty(_playerLore))
                    lines.Add("About the player: " + _playerLore);
            }

            // Other giants who are part of this talk (not the speaker, who already knows).
            var others = (turn.ParticipantHeroIds ?? Array.Empty<string>())
                .Where(id => id != speakerId && id != playerId && id != "main_hero" && GiantRegistry.IsGiant(id))
                .Select(id => GiantRegistry.NameOf(id) ?? id)
                .Distinct()
                .ToList();
            if (others.Count > 0)
                lines.Add((others.Count == 1 ? others[0] + " is a giant." : string.Join(", ", others) + " are giants.")
                          + " Everyone here can see it.");

            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        // Reads a lore file, dropping the "# note" lines and blank lines.
        private static string ReadLore(string path)
        {
            if (!File.Exists(path))
            {
                Debug.Print("[GiantsOfCalradia.AIInfluence] lore file not found: " + path);
                return null;
            }
            var lines = File.ReadAllLines(path)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.StartsWith("#"));
            string text = string.Join("\n", lines);
            return text.Length == 0 ? null : text;
        }
    }
}

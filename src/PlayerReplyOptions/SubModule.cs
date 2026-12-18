// SubModule.cs: the "front door" of our mod.
// Bannerlord creates one SubModule object when the game starts and calls its methods
// at key moments (game loading, campaign starting, and so on). We override the ones we need.

using AIInfluence.Modding;                                  // AI Influence's public Submod API
using TaleWorlds.CampaignSystem;                            // Hero, Campaign
using TaleWorlds.CampaignSystem.CharacterDevelopment;       // DefaultTraits (Mercy, Valor, ...)
using TaleWorlds.Core;                                      // Game
using TaleWorlds.Library;                                   // InformationManager, Color
using TaleWorlds.MountAndBlade;                             // MBSubModuleBase

namespace PlayerReplyOptions
{
    public class SubModule : MBSubModuleBase
    {
        // Our id for every AI Influence API call. Must stay the same forever.
        public const string ModId = "player_reply_options";

        // Runs once, when the game itself loads (before any campaign).
        // The API docs say to subscribe to events here, exactly once.
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();

            // "When an NPC finishes a line, call OnNpcSpoke."
            AIInfluenceApi.Events.NpcSpoke += OnNpcSpoke;
        }

        // Runs when a campaign has started or a save has loaded.
        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            base.OnGameStart(game, starter);
            Say($"Player Reply Options loaded (AI Influence API v{AIInfluenceApi.Version}).");
        }

        // Called by AI Influence every time an NPC line is delivered.
        private static void OnNpcSpoke(NpcLine line)
        {
            // Only react when the NPC is talking to us, not NPCs chatting among themselves.
            if (!line.PlayerPresent || line.AddressedId != "main_hero")
                return;

            // Step 2 test: prove we can see the line and the player's traits.
            // Step 3 replaces this with real reply options from Player2.
            Say($"[Reply Options] {line.SpeakerName} finished speaking. Your traits: {DescribeTraits()}");
        }

        // Reads the player's personality traits from the game. Each is from -2 to +2.
        private static string DescribeTraits()
        {
            Hero me = Hero.MainHero;
            if (me == null) return "(no hero)";
            return $"Mercy {me.GetTraitLevel(DefaultTraits.Mercy)}, " +
                   $"Valor {me.GetTraitLevel(DefaultTraits.Valor)}, " +
                   $"Honor {me.GetTraitLevel(DefaultTraits.Honor)}, " +
                   $"Generosity {me.GetTraitLevel(DefaultTraits.Generosity)}, " +
                   $"Calculating {me.GetTraitLevel(DefaultTraits.Calculating)}";
        }

        // Shows a message in the bottom-left message log.
        private static void Say(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(text, Color.FromUint(0xFF8FD3FF)));
    }
}

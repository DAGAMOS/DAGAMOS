using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ComponentInterfaces;

namespace JuggernautArmor
{
    // The entry point. The game creates this class when it loads our mod.
    public class SubModule : MBSubModuleBase
    {
        private static readonly HashSet<string> Reported = new HashSet<string>();

        protected override void InitializeGameStarter(Game game, IGameStarter gameStarter)
        {
            base.InitializeGameStarter(game, gameStarter);
            gameStarter.AddModel<AgentApplyDamageModel>(new JuggernautDamageModel());
            if (gameStarter is CampaignGameStarter campaign)
            {
                campaign.AddBehavior(new GiveBehavior());
            }
        }

        // Full details go to the game's log; you see one short line per problem.
        public static void Report(string what, Exception e)
        {
            if (Reported.Add(what))
            {
                Debug.Print("[JuggernautArmor] " + what + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(what + " hit an error and may not work.", Colors.Red));
            }
        }
    }
}

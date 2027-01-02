using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Minigun
{
    // The entry point. The game creates this class when it loads our mod.
    public class SubModule : MBSubModuleBase
    {
        private static readonly HashSet<string> Reported = new HashSet<string>();

        private bool _patched;

        // Harmony lets a mod run its own code before one of the game's methods. We use it only for the 3D models.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_patched)
            {
                return; // Runs every time you return to the main menu.
            }
            _patched = true;
            try
            {
                MeshPatches.Apply(new Harmony("dagamos.minigun"));
            }
            catch (Exception e)
            {
                Report("Minigun model", e);
            }
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            base.OnGameStart(game, gameStarter);
            if (gameStarter is CampaignGameStarter campaign)
            {
                campaign.AddBehavior(new GiveBehavior());
            }
        }

        // A mission is any 3D scene: battle, siege, arena, town.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new MinigunBehavior());
        }

        // Full details go to the game's log; you see one short line per problem.
        public static void Report(string what, Exception e)
        {
            if (Reported.Add(what))
            {
                Debug.Print("[Minigun] " + what + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(what + " hit an error and may not work.", Colors.Red));
            }
        }
    }
}

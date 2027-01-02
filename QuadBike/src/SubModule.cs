using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace QuadBike
{
    // The entry point. The game creates this class when it loads our mod.
    public class SubModule : MBSubModuleBase
    {
        private static readonly HashSet<string> Reported = new HashSet<string>();

        private bool _patched;

        // Harmony lets a mod run its own code before one of the game's methods. We use it only to show the quad instead of a horse.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_patched)
            {
                return; // Runs every time you return to the main menu.
            }
            _patched = true;
            var harmony = new Harmony("dagamos.quadbike");
            Try("Quad bike model", () => Patches.Apply(harmony));
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            base.OnGameStart(game, gameStarter);
            if (gameStarter is CampaignGameStarter campaign)
            {
                campaign.AddBehavior(new GiveBehavior());
            }
        }

        public override void OnGameEnd(Game game)
        {
            base.OnGameEnd(game);
            Models.Forget();
        }

        // A mission is any 3D scene: battle, siege, arena, town.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new QuadBehavior());
        }

        // If one part breaks (after a game update, say), the rest keeps working.
        private static void Try(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Report(what, e);
            }
        }

        // Full details go to the game's log; you see one short line per problem.
        public static void Report(string what, Exception e)
        {
            if (Reported.Add(what))
            {
                Debug.Print("[QuadBike] " + what + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(what + " hit an error and may not work.", Colors.Red));
            }
        }
    }
}

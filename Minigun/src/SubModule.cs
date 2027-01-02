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

        // Harmony lets a mod run its own code before one of the game's methods. We use it for the 3D models and the banner's bonus.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_patched)
            {
                return; // Runs every time you return to the main menu.
            }
            _patched = true;
            var harmony = new Harmony("dagamos.minigun");
            Try("Minigun model", () => MeshPatches.Apply(harmony));
            Try("MK-IV standard", () => BannerBonus.Apply(harmony));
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
            MeshPatches.Forget();
        }

        // Runs once a campaign or custom battle is ready, after the items are loaded.
        public override void OnGameInitializationFinished(Game game)
        {
            base.OnGameInitializationFinished(game);
            Try("Weapon stats", GearStats.Apply);
            Try("MK-IV standard", BannerBonus.Describe);
        }

        // A mission is any 3D scene: battle, siege, arena, town.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            Try("Weapon stats", GearStats.Apply);
            Try("MK-IV standard", BannerBonus.Describe);
            mission.AddMissionBehavior(new MinigunBehavior());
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
                Debug.Print("[Minigun] " + what + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(what + " hit an error and may not work.", Colors.Red));
            }
        }
    }
}

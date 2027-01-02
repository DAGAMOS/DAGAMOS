using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Gunboat
{
    // The entry point. The game creates this class when it loads our mod.
    public class SubModule : MBSubModuleBase
    {
        private static readonly HashSet<string> Reported = new HashSet<string>();

        private bool _patched;

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_patched)
            {
                return; // Runs every time you return to the main menu.
            }
            _patched = true;
            var harmony = new Harmony("dagamos.gunboat");
            Try("Gunboat in battles", () => Patches.Battle(harmony));
            Try("Gunboat on the map and in ports", () => Patches.Pictures(harmony));
            Try("Gunboat in the dock", () => Patches.Dock(harmony));
            Try("Gunboat in custom battles", () => Patches.CustomBattle(harmony));
            Log("ready: " + string.Join(", ", harmony.GetPatchedMethods().Select(method => method.Name)));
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
            mission.AddMissionBehavior(new GunboatBehavior());
        }

        // If one part breaks (after a game update, say), the rest keeps working.
        public static void Try(string what, Action action)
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

        public static void Log(string text) => Debug.Print("[Gunboat] " + text);

        // Full details go to the game's log; you see one short line per problem.
        public static void Report(string what, Exception e)
        {
            if (Reported.Add(what))
            {
                Debug.Print("[Gunboat] " + what + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(what + " hit an error and may not work.", Colors.Red));
            }
        }
    }
}

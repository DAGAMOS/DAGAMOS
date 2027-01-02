using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ComponentInterfaces;

namespace MKVArsenal
{
    // The entry point. The game creates this class when it loads our mod, and it starts the three parts:
    // Weapons (src/Weapons), the juggernaut armor (src/Armor) and the quad bike (src/Quad).
    public class SubModule : MBSubModuleBase
    {
        private static readonly HashSet<string> Reported = new HashSet<string>();

        private bool _patched;

        // Harmony lets a mod run its own code before one of the game's methods. We use it to show our 3D models and for the banner's bonus.
        // Each part gets its own Try, so if one breaks after a game update, the others keep working.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_patched)
            {
                return; // Runs every time you return to the main menu.
            }
            _patched = true;
            Try("Weapon models", () => Weapons.MeshPatches.Apply(new Harmony("dagamos.mkvarsenal.weapons")));
            Try("MK-IV standard", () => Weapons.BannerBonus.Apply(new Harmony("dagamos.mkvarsenal.banner")));
            Try("Clan logo", () => Weapons.ClanLogo.Apply(new Harmony("dagamos.mkvarsenal.logo")));
            Try("Quad bike model", () => Quad.Patches.Apply(new Harmony("dagamos.mkvarsenal.quadbike")));
        }

        protected override void InitializeGameStarter(Game game, IGameStarter gameStarter)
        {
            base.InitializeGameStarter(game, gameStarter);
            gameStarter.AddModel<AgentApplyDamageModel>(new Armor.JuggernautDamageModel());
            if (gameStarter is CampaignGameStarter campaign)
            {
                campaign.AddBehavior(new GiveBehavior());
            }
        }

        public override void OnGameEnd(Game game)
        {
            base.OnGameEnd(game);
            Weapons.MeshPatches.Forget();
            Quad.Models.Forget();
        }

        // Runs once a campaign or custom battle is ready, after the items are loaded.
        public override void OnGameInitializationFinished(Game game)
        {
            base.OnGameInitializationFinished(game);
            Try("Weapon stats", Weapons.GearStats.Apply);
            Try("MK-IV standard", Weapons.BannerBonus.Describe);
        }

        // A mission is any 3D scene: battle, siege, arena, town.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            Try("Weapon stats", Weapons.GearStats.Apply);
            Try("MK-IV standard", Weapons.BannerBonus.Describe);
            mission.AddMissionBehavior(new Weapons.MinigunBehavior());
            mission.AddMissionBehavior(new Quad.QuadBehavior());
        }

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
                Debug.Print("[MKVArsenal] " + what + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(what + " hit an error and may not work.", Colors.Red));
            }
        }
    }
}

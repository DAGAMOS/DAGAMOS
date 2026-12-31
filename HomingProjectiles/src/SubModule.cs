using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace HomingProjectiles
{
    // The entry point. The game creates this class when it loads our mod
    // (SubModule.xml points to it by name).
    //
    // Harmony is a library that lets a mod run its own code before or after one of the game's methods.
    // The smithing and teleport cheats use it; homing doesn't need it.
    public class SubModule : MBSubModuleBase
    {
        private static readonly HashSet<string> Reported = new HashSet<string>();
        private readonly Harmony _harmony = new Harmony("dagamos.homingprojectiles");
        private bool _applied;

        // Runs once, when the main menu is about to appear and every mod has been loaded.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_applied)
            {
                return;
            }
            _applied = true;
            Try("Ctrl+K", () => AddCheat.Apply(_harmony));
            Try("Teleport", () => TeleportCheat.Apply(_harmony));
        }

        // Runs after a campaign (new or loaded) has finished setting up.
        public override void OnGameInitializationFinished(Game game)
        {
            base.OnGameInitializationFinished(game);
            Try("Free smithing", () => SmithingCheat.Apply(_harmony));
        }

        // Runs every frame, in menus too.
        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            Try("Ctrl+K", AddCheat.Tick);
        }

        // The game calls this every time a "mission" starts. A mission is any 3D scene:
        // a battle, a siege, an arena fight, a hideout, a walk around town.
        // We add our arrow-steering code and our ammo refill to each one.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new HomingBehavior());
            mission.AddMissionBehavior(new UnlimitedAmmoBehavior());
        }

        // If one cheat breaks (after a game update, say), the others and your game keep going.
        private static void Try(string cheat, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Report(cheat, e);
            }
        }

        // Full details go to the game's log; you see one short line per cheat.
        public static void Report(string cheat, Exception e)
        {
            if (Reported.Add(cheat))
            {
                Debug.Print("[HomingProjectiles] " + cheat + ": " + e);
                InformationManager.DisplayMessage(new InformationMessage(cheat + " cheat hit an error and may not work.", Colors.Red));
            }
        }
    }
}

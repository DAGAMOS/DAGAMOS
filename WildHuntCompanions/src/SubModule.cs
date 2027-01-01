using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WildHuntCompanions
{
    // Entry point: the game creates this class when it loads the mod.
    public class SubModule : MBSubModuleBase
    {
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            Log.Guard("connecting to AI Influence", AiBridge.Register);
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            base.OnGameStart(game, gameStarter);
            if (game.GameType is Campaign && gameStarter is CampaignGameStarter starter)
                starter.AddBehavior(new HuntPlans());
        }

        // Called for every battle, town visit, hunt... when its scene is being prepared.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            if (Campaign.Current != null && MissionState.Current?.MissionName == "WildHunt")
                mission.AddMissionBehavior(new GuestHuntLogic());
        }

        // Every frame. We only act while the campaign map is the active screen.
        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            if (Game.Current?.GameStateManager?.ActiveState is MapState)
                HuntPlans.Current?.MapTick();
        }
    }

    // Writes to the game's log, and keeps one failing step from crashing the game.
    internal static class Log
    {
        public static void Info(string text) => Debug.Print("[WildHuntCompanions] " + text);

        public static void Show(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(text, Color.FromUint(0xFFE0C070)));

        public static bool Guard(string what, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception e)
            {
                Info("error while " + what + ": " + e);
                return false;
            }
        }
    }
}

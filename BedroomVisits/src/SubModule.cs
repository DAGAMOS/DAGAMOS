using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace BedroomVisits
{
    // Entry point: the game creates this class when it loads the mod.
    public class SubModule : MBSubModuleBase
    {
        // All mods are loaded by now, so we can see whether AI Influence is one of them.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            AiLink.Connect();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarter)
        {
            base.OnGameStart(game, gameStarter);
            Visit.Current = null;
            if (game.GameType is Campaign && gameStarter is CampaignGameStarter starter)
                starter.AddBehavior(new VisitMenu());
        }

        // Called for every scene the game opens; we only act in our own bedrooms.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            var visit = Visit.Current;
            if (visit != null && mission.SceneName == visit.Room.Scene)
                mission.AddMissionBehavior(new RoomLogic(visit));
        }
    }

    // Writes to the game's log, and keeps one failing step from crashing the game.
    internal static class Log
    {
        public static void Info(string text) => Debug.Print("[BedroomVisits] " + text);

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

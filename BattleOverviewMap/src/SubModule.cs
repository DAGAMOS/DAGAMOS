using TaleWorlds.GauntletUI;
using TaleWorlds.MountAndBlade;

namespace BattleOverviewMap
{
    // The game creates this class when it loads our mod (see SubModule.xml).
    public class SubModule : MBSubModuleBase
    {
        // MCM's settings, or the defaults if MCM isn't loaded for some reason.
        private static Settings _fallback;
        public static Settings CurrentSettings => Settings.Instance ?? (_fallback ?? (_fallback = new Settings()));

        // Called when any scene starts (battles, towns, tournaments...). We add our map to each;
        // the map itself only shows up during actual fighting.
        public override void OnMissionBehaviorInitialize(Mission mission)
        {
            base.OnMissionBehaviorInitialize(mission);
            mission.AddMissionBehavior(new BattleMapView());
        }
    }
}

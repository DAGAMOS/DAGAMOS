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

        // Note: the map itself (BattleMapView) is added to every battle by the game, because it is
        // marked [DefaultView]. Adding it ourselves happened too late for the battle screen to see it.
    }
}

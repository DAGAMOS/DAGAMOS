using TaleWorlds.MountAndBlade;

namespace ArmorMenu
{
    // The game creates this class when it loads our mod (see SubModule.xml).
    // The menu itself (ArmorMenuView) is added to every scene by the game, because it is marked [DefaultView].
    public class SubModule : MBSubModuleBase
    {
        // MCM's settings, or the defaults if MCM isn't loaded for some reason.
        private static Settings _fallback;
        public static Settings CurrentSettings => Settings.Instance ?? (_fallback ?? (_fallback = new Settings()));
    }
}

using TaleWorlds.MountAndBlade;

namespace ArmorMenu
{
    // The game creates this class when it loads our mod (see SubModule.xml).
    // The menu itself in scenes (ArmorMenuView) is added by the game itself, because it is marked [DefaultView].
    public class SubModule : MBSubModuleBase
    {
        private MapDialogueMenu _mapDialogue;

        // Dialogue on the world map isn't a scene, so we look after that one here, every frame.
        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            if (_mapDialogue == null) _mapDialogue = new MapDialogueMenu();
            _mapDialogue.Tick();
        }

        // MCM's settings, or the defaults if MCM isn't loaded for some reason.
        private static Settings _fallback;
        public static Settings CurrentSettings => Settings.Instance ?? (_fallback ?? (_fallback = new Settings()));
    }
}

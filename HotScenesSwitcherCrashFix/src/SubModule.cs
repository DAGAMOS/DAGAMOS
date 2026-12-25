using System;
using HarmonyLib;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.GauntletUI.TextureProviders;
using TaleWorlds.MountAndBlade.View.Tableaus;

namespace HotScenesSwitcherCrashFix
{
    /// <summary>
    /// Entry point. The game creates this class because SubModule.xml names it.
    /// It adds the one hook below when the game starts.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private readonly Harmony _harmony = new Harmony("dagamos.HotScenesSwitcherCrashFix");

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                _harmony.PatchAll(typeof(SubModule).Assembly);
            }
            catch (Exception ex)
            {
                // A game update could rename the method. Then the fix is off, but the game still starts.
                Debug.Print("[HotScenesSwitcherCrashFix] Could not apply the fix: " + ex);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            _harmony.UnpatchAll(_harmony.Id);
            base.OnSubModuleUnloaded();
        }
    }

    /// <summary>
    /// The game has one shared popup window for cutscenes (HotScenes, weddings, births...).
    /// When a cutscene closes, the game throws away its "picture" (_sceneTableau becomes null).
    /// Position Switcher also shrinks the window while a HotScenes scene plays, then restores it.
    /// So when the NEXT cutscene opens, the game notices the size changed and resizes the picture
    /// one frame before the new picture exists, and crashes.
    ///
    /// The fix: when there is no picture, skip the resize. Nothing is lost, because the window
    /// always asks for a resize again as soon as the new scene is loaded.
    /// </summary>
    [HarmonyPatch(typeof(SceneTextureProvider), nameof(SceneTextureProvider.SetTargetSize))]
    internal static class SkipResizeWithoutScene
    {
        // Harmony fills ____sceneTableau with the private field _sceneTableau.
        // Returning false tells Harmony to skip the game's own method.
        private static bool Prefix(SceneTableau ____sceneTableau)
        {
            return ____sceneTableau != null;
        }
    }
}

using System;
using HarmonyLib;
using TaleWorlds.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.GauntletUI.Widgets.Mission.KillFeed.Personal;

namespace DamageFeedLeft
{
    /// <summary>
    /// Entry point. The game creates this class because SubModule.xml names it.
    /// It adds the one hook below when the game starts.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private readonly Harmony _harmony = new Harmony("dagamos.DamageFeedLeft");

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            try
            {
                _harmony.PatchAll(typeof(SubModule).Assembly);
            }
            catch (Exception ex)
            {
                // A game update could rename the feed. Then the feed stays in the middle, but the game still starts.
                Debug.Print("[DamageFeedLeft] Could not move the damage feed: " + ex);
            }
        }

        protected override void OnSubModuleUnloaded()
        {
            _harmony.UnpatchAll(_harmony.Id);
            base.OnSubModuleUnloaded();
        }
    }

    /// <summary>
    /// The game's damage feed is one widget that sits at the bottom center of the screen and
    /// stacks its lines upward. After each of its updates we pin it to the left instead.
    /// Doing it every frame is cheap (the game ignores a value that did not change), and it
    /// makes the sliders work while a battle is running.
    /// </summary>
    [HarmonyPatch(typeof(SingleplayerPersonalKillFeedWidget), "OnUpdate")]
    internal static class MoveFeedToLeft
    {
        // __instance is the feed widget itself.
        private static void Postfix(SingleplayerPersonalKillFeedWidget __instance)
        {
            Settings settings = Settings.Instance;
            __instance.HorizontalAlignment = HorizontalAlignment.Left;
            __instance.MarginLeft = settings?.DistanceFromLeft ?? Settings.DefaultLeft;
            __instance.MarginBottom = settings?.HeightFromBottom ?? Settings.DefaultBottom;
        }
    }
}

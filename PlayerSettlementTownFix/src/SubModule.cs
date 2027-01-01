using System;
using HarmonyLib;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace PlayerSettlementTownFix
{
    /// <summary>
    /// Entry point. The game creates this class because SubModule.xml names it.
    /// </summary>
    public class SubModule : MBSubModuleBase
    {
        private readonly Harmony _harmony = new Harmony("dagamos.PlayerSettlementTownFix");
        private bool _applied;

        // Runs when the main menu is about to show. By then every mod is loaded.
        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            if (_applied)
            {
                return;
            }

            _applied = true;
            try
            {
                int redirected = CallRedirector.Apply(_harmony);
                Debug.Print("[PlayerSettlementTownFix] Redirected callers: " + redirected);
                if (redirected == 0)
                {
                    Warn();
                }
            }
            catch (Exception ex)
            {
                Debug.Print("[PlayerSettlementTownFix] Could not apply the fix: " + ex);
                Warn();
            }
        }

        // Without the fix, building a town still crashes, so say it on screen.
        private static void Warn()
        {
            InformationManager.DisplayMessage(new InformationMessage(
                "Player Settlement - Town Crash Fix is not active. Building a town may crash.", Colors.Red));
        }

        protected override void OnSubModuleUnloaded()
        {
            _harmony.UnpatchAll(_harmony.Id);
            base.OnSubModuleUnloaded();
        }
    }
}

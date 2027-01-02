using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Actions;

namespace HomingProjectiles
{
    // Mothers never die in childbirth.
    //
    // Every death in the campaign goes through one place in the game, KillCharacterAction.ApplyInternal,
    // along with the reason for it. We stop it there when the reason is childbirth. Mods that use
    // the game's own childbirth death are covered too. All other deaths go ahead as normal.
    public static class ChildbirthCheat
    {
        private static bool _applied;

        public static void Apply(Harmony harmony)
        {
            if (_applied)
            {
                return;
            }
            var method = AccessTools.Method(typeof(KillCharacterAction), "ApplyInternal")
                         ?? throw new MissingMemberException("This game version has no KillCharacterAction.ApplyInternal");
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(ChildbirthCheat), nameof(BeforeDeath)));
            _applied = true;
        }

        // Returning false skips the death. "actionDetail" is the game's own name for the reason.
        private static bool BeforeDeath(KillCharacterAction.KillCharacterActionDetail actionDetail) =>
            actionDetail != KillCharacterAction.KillCharacterActionDetail.DiedInLabor
            || Settings.Instance?.NoChildbirthDeath != true;
    }
}

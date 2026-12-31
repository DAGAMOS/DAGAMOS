using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;

namespace HomingProjectiles
{
    // Makes the smithy free. The game asks one place, the "smithing model", what everything costs.
    // We let it work out the normal answer, then change that answer to zero.
    public static class SmithingCheat
    {
        private static readonly HashSet<MethodBase> Patched = new HashSet<MethodBase>();

        private static bool On => Settings.Instance?.FreeSmithing == true;

        // Runs when a campaign has loaded. We look up the model that is really in use,
        // because another mod may have replaced the game's own.
        public static void Apply(Harmony harmony)
        {
            Type model = Campaign.Current?.Models?.SmithingModel?.GetType();
            if (model == null)
            {
                return;
            }
            Patch(harmony, model, nameof(SmithingModel.GetSmithingCostsForWeaponDesign), nameof(FreeForging));
            Patch(harmony, model, nameof(SmithingModel.GetSmeltingOutputForItem), nameof(FreeSmelting));
            Patch(harmony, model, nameof(SmithingModel.GetRefiningFormulas), nameof(FreeRefining));
        }

        private static void Patch(Harmony harmony, Type model, string gameMethod, string ourMethod)
        {
            // If this class only inherits the method, step up to the class that really contains it.
            MethodInfo method = AccessTools.Method(model, gameMethod);
            method = method?.DeclaringType == null ? null : AccessTools.DeclaredMethod(method.DeclaringType, gameMethod);
            if (method != null && Patched.Add(method))
            {
                harmony.Patch(method, postfix: new HarmonyMethod(typeof(SmithingCheat), ourMethod));
            }
        }

        // Costs come as a list with one number per material. Negative means "uses up".
        private static void FreeForging(ref int[] __result)
        {
            if (On && __result != null)
            {
                __result = new int[__result.Length]; // A fresh list is all zeros.
            }
        }

        // Smelting gives metal (positive) and uses charcoal (negative). Keep the metal, drop the cost.
        private static void FreeSmelting(ref int[] __result)
        {
            if (On && __result != null)
            {
                __result = __result.Select(amount => Math.Max(0, amount)).ToArray();
            }
        }

        // Same recipes and same results, but nothing goes in.
        private static void FreeRefining(ref IEnumerable<Crafting.RefiningFormula> __result)
        {
            if (On && __result != null)
            {
                __result = __result.Select(f => new Crafting.RefiningFormula(
                    f.Input1, 0, f.Input2, 0, f.Output, f.OutputCount, f.Output2, f.Output2Count)).ToList();
            }
        }
    }
}

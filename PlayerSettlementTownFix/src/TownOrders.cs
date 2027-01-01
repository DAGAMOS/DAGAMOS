using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace PlayerSettlementTownFix
{
    /// <summary>
    /// Our version of Player Settlement's AddTown: it gives a newly built town its smithy orders.
    /// </summary>
    public static class TownOrders
    {
        private const int OrderSlotCount = 6;

        // Same inputs and output as the method it replaces, so the calling code fits unchanged.
        public static bool AddTown(
            CraftingCampaignBehavior behavior,
            Town town,
            out Dictionary<Town, CraftingCampaignBehavior.CraftingOrderSlots> craftingOrders)
        {
            craftingOrders = null;
            try
            {
                return AddTownCore(behavior, town, out craftingOrders);
            }
            catch (Exception ex)
            {
                // The smithy orders are optional. Losing them must never stop the town being built.
                Debug.Print("[PlayerSettlementTownFix] Could not create smithy orders: " + ex);
                return false;
            }
        }

        // Kept separate so that, if a later game update changes CreateTownOrder again,
        // the error happens inside the try block above instead of crashing the game.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool AddTownCore(
            CraftingCampaignBehavior behavior,
            Town town,
            out Dictionary<Town, CraftingCampaignBehavior.CraftingOrderSlots> craftingOrders)
        {
            craftingOrders = AccessTools.Field(typeof(CraftingCampaignBehavior), "_craftingOrders")
                .GetValue(behavior) as Dictionary<Town, CraftingCampaignBehavior.CraftingOrderSlots>;
            if (craftingOrders == null)
            {
                return false;
            }

            if (craftingOrders.ContainsKey(town))
            {
                return true;
            }

            var slots = new CraftingCampaignBehavior.CraftingOrderSlots();
            craftingOrders[town] = slots;

            // Who can place an order: people in town, and leaders of visiting parties (not the player's).
            List<Hero> customers = town.Settlement.HeroesWithoutParty.ToList();
            customers.AddRange(town.Settlement.Parties
                .Where(party => party.LeaderHero != null && !party.IsMainParty)
                .Select(party => party.LeaderHero));
            if (customers.Count == 0)
            {
                return true;
            }

            for (int slot = 0; slot < OrderSlotCount && slots.GetAvailableSlot() > -1; slot++)
            {
                // Game v1.5.7 wants the town as well. Older versions took only the hero and the slot.
                behavior.CreateTownOrder(town, customers[MBRandom.RandomInt(customers.Count)], slot);
            }

            return true;
        }
    }
}

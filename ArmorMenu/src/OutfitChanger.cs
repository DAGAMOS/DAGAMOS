using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ArmorMenu
{
    public static class OutfitChanger
    {
        // Gives the character the new outfit and redraws them.
        //
        // The game has a ready-made method for this (UpdateSpawnEquipmentAndRefreshVisuals), but it also hands
        // out brand new weapons: full quivers, repaired shields, dropped weapons back in hand. So we do the same
        // steps without that one: the weapons are re-attached exactly as they are right now.
        public static void Apply(Agent agent, Equipment outfit)
        {
            EquipmentIndex mainHand = agent.GetPrimaryWieldedItemIndex();
            EquipmentIndex offHand = agent.GetOffhandWieldedItemIndex();

            agent.InitializeSpawnEquipment(outfit);
            agent.AgentVisuals.ClearAllWeaponMeshes();
            // Rebuilds body, armor and weapons, and recalculates armor protection and weight.
            agent.EquipItemsFromSpawnEquipment(neededBatchedItems: true, prepareImmediately: true, useFaceCache: false, faceCacheID: 0);

            // Put back in hand whatever was in hand (shield first, like the game does), or nothing.
            Hold(agent, Agent.HandIndex.OffHand, offHand);
            Hold(agent, Agent.HandIndex.MainHand, mainHand);
            agent.PreloadForRendering();
        }

        private static void Hold(Agent agent, Agent.HandIndex hand, EquipmentIndex slot)
        {
            if (slot == EquipmentIndex.None)
                agent.TryToSheathWeaponInHand(hand, Agent.WeaponWieldActionType.Instant);
            else
                agent.TryToWieldWeaponInSlot(slot, Agent.WeaponWieldActionType.Instant, isWieldedOnSpawn: false);
        }
    }
}

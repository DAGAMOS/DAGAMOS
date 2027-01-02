using System;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace HomingProjectiles
{
    // Refills your arrows, bolts and thrown weapons right after each shot, so they never run out.
    // Only affects you, and only inside the battle: nothing here touches your inventory.
    public class UnlimitedAmmoBehavior : MissionLogic
    {
        private bool _justShot;

        // The game calls this whenever anyone shoots or throws something.
        // We only make a note of it here. The refill waits for the next frame, when the shot is finished.
        public override void OnAgentShootMissile(Agent shooterAgent, EquipmentIndex weaponIndex, TaleWorlds.Library.Vec3 position,
            TaleWorlds.Library.Vec3 velocity, TaleWorlds.Library.Mat3 orientation, bool hasRigidBody, int forcedMissileIndex)
        {
            if (shooterAgent != null && shooterAgent == Agent.Main)
            {
                _justShot = true;
            }
        }

        public override void OnMissionTick(float dt)
        {
            if (Settings.Instance?.UnlimitedAmmo != true)
            {
                return;
            }
            Agent player = Agent.Main;
            if (player == null || !player.IsActive())
            {
                return;
            }

            try
            {
                Refill(player, _justShot);
            }
            catch (Exception e)
            {
                SubModule.Report("Unlimited projectiles", e);
            }
            _justShot = false;
        }

        // Goes through your four weapon slots. "Consumable" means something that gets used up:
        // quivers of arrows, bolts, javelins, throwing axes and so on, but not bows, swords or shields.
        private static void Refill(Agent player, bool justShot)
        {
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumPrimaryWeaponSlots; slot++)
            {
                MissionWeapon weapon = player.Equipment[slot];
                if (weapon.IsEmpty || !weapon.IsAnyConsumable())
                {
                    continue;
                }
                short full = weapon.ModifiedMaxAmount;
                // Also refill anything already empty, for when you switch the cheat on after running out.
                if (weapon.Amount < full && (justShot || weapon.Amount == 0))
                {
                    player.SetWeaponAmountInSlot(slot, full, true);
                }
            }
        }
    }
}

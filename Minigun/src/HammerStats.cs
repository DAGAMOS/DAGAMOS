using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace Minigun
{
    // The game assumes weapons from an XML file are balanced in the middle, which makes hammers hit softly.
    // Smithed maces get real numbers, so this gives our hammer the same kind.
    public static class HammerStats
    {
        public static void Apply()
        {
            var hammer = MBObjectManager.Instance?.GetObject<ItemObject>(Ids.Hammer);
            if (hammer?.Weapons == null)
            {
                return;
            }
            foreach (WeaponComponentData w in hammer.Weapons)
            {
                float hit = w.WeaponClass == WeaponClass.TwoHandedMace ? HammerBalance.TwoHanded : HammerBalance.OneHanded;
                // Everything except the balance point, turning weight and damage multipliers stays as it was.
                w.Init(w.WeaponDescriptionId, w.PhysicsMaterial, w.ItemUsage, w.ThrustDamageType, w.SwingDamageType, w.BodyArmor,
                    w.WeaponLength, w.WeaponBalance, HammerBalance.Inertia, HammerBalance.Center, w.Handling, hit, hit, w.MaxDataValue,
                    w.PassbySoundCode, w.Accuracy, w.MissileSpeed, w.StickingFrame, w.AmmoClass, w.SweetSpotReach, w.SwingSpeed,
                    w.SwingDamage, w.ThrustSpeed, w.ThrustDamage, w.RotationSpeed, w.WeaponTier, w.ReloadPhaseCount);
            }
        }
    }
}

using System;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace MKVArsenal.Weapons
{
    // The game assumes weapons from an XML file are balanced in the middle and multiplies their damage by 1, so they
    // hit much softer than smithed ones. This gives ours real numbers, the way the smithy does.
    public static class GearStats
    {
        public static void Apply()
        {
            foreach (string id in new[] { Ids.Hammer, Ids.Sword, Ids.Knife, Ids.Tomahawk })
            {
                var item = MBObjectManager.Instance?.GetObject<ItemObject>(id);
                if (item?.Weapons == null)
                {
                    continue;
                }
                foreach (WeaponComponentData w in item.Weapons)
                {
                    GearBalance b = GearBalance.For(id, w.WeaponClass.ToString());
                    bool thrown = w.WeaponClass == WeaponClass.ThrowingAxe;
                    // Everything except the balance point, turning weight and damage multipliers stays as it was.
                    w.Init(w.WeaponDescriptionId, w.PhysicsMaterial, w.ItemUsage, w.ThrustDamageType, w.SwingDamageType, w.BodyArmor,
                        w.WeaponLength, w.WeaponBalance, b.Inertia, b.Center, w.Handling, b.Swing, b.Thrust, w.MaxDataValue,
                        w.PassbySoundCode, w.Accuracy, w.MissileSpeed, thrown ? InTarget() : w.StickingFrame, w.AmmoClass, w.SweetSpotReach,
                        w.SwingSpeed, w.SwingDamage, w.ThrustSpeed, w.ThrustDamage, w.RotationSpeed, w.WeaponTier, w.ReloadPhaseCount);
                }
            }
        }

        // How a thrown tomahawk sits in what it hit: blade in, handle sticking out. Worked out like the game's own axes.
        private static MatrixFrame InTarget()
        {
            const float headHeight = 0.25f, bladeReach = 0.108f;
            Mat3 turn = Mat3.Identity;
            turn.RotateAboutUp((float)Math.PI / 2f);
            turn.RotateAboutSide(-30f * (float)Math.PI / 180f);
            Vec3 place = -turn.u * headHeight - turn.f * (bladeReach * 0.8f);
            return new MatrixFrame(turn, place);
        }
    }
}

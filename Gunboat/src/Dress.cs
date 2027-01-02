using System;
using System.Collections.Generic;
using NavalDLC.Missions.Objects;
using TaleWorlds.Engine;
using TaleWorlds.Library;

namespace Gunboat
{
    // Our boat is the game's fishing ship, which floats, collides and can be boarded, but is never drawn. This puts our model on it.
    public static class Dress
    {
        // Parts of the fishing ship that don't collide with anything can be switched off completely.
        private static readonly HashSet<string> Off = new HashSet<string> { "sail_holder", "rope_cosmetics_holder", "knobs_holder", "wetness_decals", "ship_fishing_mast_holder_a" };
        // These stay: they keep water out of the boat, make waves and spray, or are needed for boarding.
        private static readonly HashSet<string> Keep = new HashSet<string>
        {
            "deckwater", "ship_water_clip", "ship_water_effects", "map_particle_system", "barrier_holder", "attachment_machine_holder",
            "ship_burning_system", "kinematic_batch_entity", "movement_particle_still",
        };

        private const string OurName = "dagamos_gunboat_model";

        // The moving parts of one boat.
        public class Parts
        {
            public GameEntity Hull, Turret, LeftGun, RightGun, Wheel;
        }

        public static Parts Put(WeakGameEntity ship)
        {
            Hide(ship);
            var parts = new Parts
            {
                Hull = Add(ship, ModelFile.Hull, Vec3.Zero),
                Turret = Add(ship, ModelFile.Turret, Vec3.Zero),
                LeftGun = Add(ship, ModelFile.Gun, Vec3.Zero),
                RightGun = Add(ship, ModelFile.Gun, Vec3.Zero),
                Wheel = Add(ship, ModelFile.Wheel, new Vec3(0f, ModelFile.WheelY, ModelFile.WheelZ)),
            };
            Aim(parts, 0f, 0.06f, 0f, 0f);
            return parts;
        }

        private static GameEntity Add(WeakGameEntity ship, int group, Vec3 place)
        {
            GameEntity part = GameEntity.CreateEmpty(ship.Scene, false, false, false);
            part.Name = OurName;
            part.EntityFlags |= EntityFlags.DontSaveToScene | EntityFlags.DoesNotAffectParentsLocalBb;
            part.AddMultiMesh(Models.Part(group));
            ship.AddChild(part.WeakEntity);
            var frame = new MatrixFrame(Mat3.Identity, place);
            part.SetFrame(ref frame);
            return part;
        }

        // The game may switch parts of its own ship back on, and then this hides them again. Returns how many it found.
        public static int HideAgain(WeakGameEntity ship) => Hide(ship);

        // Is our model on this ship?
        public static bool IsOn(WeakGameEntity ship)
        {
            foreach (WeakGameEntity child in ship.GetChildren())
            {
                if (child.Name == OurName)
                {
                    return true;
                }
            }
            return false;
        }

        // For the game's log: what can be seen of this ship right now.
        public static string Describe(WeakGameEntity ship)
        {
            string text = $"ship at {ship.GetGlobalFrame().origin}, {ship.ChildCount} parts, shown {ship.IsVisibleIncludeParents()};";
            foreach (WeakGameEntity child in ship.GetChildren())
            {
                MetaMesh model = child.Name == OurName && child.MultiMeshComponentCount > 0 ? child.GetMetaMesh(0) : null;
                if (model != null)
                {
                    text += $" ours at {child.GetGlobalFrame().origin}, shown {child.IsVisibleIncludeParents()}, mask {model.GetVisibilityMask()}, {model.MeshCount} pieces, has data {model.HasVertexBufferOrEditDataOrPackageItem()};";
                }
            }
            return text;
        }

        private static int Hide(WeakGameEntity entity)
        {
            int shown = 0;
            foreach (WeakGameEntity child in new List<WeakGameEntity>(entity.GetChildren()))
            {
                if (child.Name == OurName || Keep.Contains(child.Name))
                {
                    continue;
                }
                if (Off.Contains(child.Name) && child.GetVisibilityExcludeParents())
                {
                    shown++;
                    child.SetVisibilityExcludeParents(false);
                }
                // Everything else keeps working and colliding. Only its picture goes away.
                for (int i = 0; i < child.MultiMeshComponentCount; i++)
                {
                    MetaMesh picture = child.GetMetaMesh(i);
                    if (picture != null && picture.GetVisibilityMask() != 0)
                    {
                        shown++;
                        picture.SetVisibilityMask(0);
                    }
                }
                shown += Hide(child);
            }
            return shown;
        }

        // turn: to the left, tip: up, in radians. The recoils are how far each barrel has slid back.
        public static void Aim(Parts parts, float turn, float tip, float leftRecoil, float rightRecoil)
        {
            MatrixFrame turret = TurretFrame(turn);
            parts.Turret.SetFrame(ref turret, false);
            MatrixFrame left = GunFrame(turn, tip, -1, leftRecoil), right = GunFrame(turn, tip, 1, rightRecoil);
            parts.LeftGun.SetFrame(ref left, false);
            parts.RightGun.SetFrame(ref right, false);
        }

        private static MatrixFrame TurretFrame(float turn)
        {
            float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
            return new MatrixFrame(new Mat3(new Vec3(cos, sin, 0f), new Vec3(-sin, cos, 0f), new Vec3(0f, 0f, 1f)), new Vec3(0f, ModelFile.TurretY, ModelFile.TurretZ));
        }

        // Where a barrel is, as seen from the ship. side: -1 left, 1 right.
        public static MatrixFrame GunFrame(float turn, float tip, int side, float recoil)
        {
            MatrixFrame turret = TurretFrame(turn);
            Vec3 s = turret.rotation.s, ahead = turret.rotation.f, up = turret.rotation.u;
            Vec3 f = ahead * (float)Math.Cos(tip) + up * (float)Math.Sin(tip), u = up * (float)Math.Cos(tip) - ahead * (float)Math.Sin(tip);
            Vec3 pivot = turret.origin + s * (side * ModelFile.GunX) + ahead * ModelFile.TrunnionY + up * ModelFile.TrunnionZ;
            return new MatrixFrame(new Mat3(s, f, u), pivot - f * recoil);
        }

        // Turns the steering wheel. share: -1 to 1, positive = to the right.
        public static void Steer(Parts parts, float share)
        {
            float angle = -share * 2.2f, cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
            var axis = new Vec3(0f, -0.8f, 0.6f); // the wheel's axle points back and up, at the helmsman
            Vec3 Around(Vec3 v) => v * cos + Vec3.CrossProduct(axis, v) * sin + axis * (Vec3.DotProduct(axis, v) * (1f - cos));
            var frame = new MatrixFrame(new Mat3(Around(new Vec3(1f, 0f, 0f)), Around(new Vec3(0f, 1f, 0f)), Around(new Vec3(0f, 0f, 1f))),
                new Vec3(0f, ModelFile.WheelY, ModelFile.WheelZ));
            parts.Wheel.SetFrame(ref frame, false);
        }
    }
}

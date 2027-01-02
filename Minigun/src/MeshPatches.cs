using System;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade.View;

namespace Minigun
{
    // When the game asks "what does this item look like?", these answer for our items with the models in Models.cs.
    // A "prefix" runs before the game's own method; returning false means "skip the original, use my answer".
    public static class MeshPatches
    {
        // These are the game's own metal materials. The first one that exists is used.
        // weapon_steel is the polished steel of smithed blades; crude_iron is duller.
        private static readonly string[] SteelNames = { "weapon_steel", "weapon_iron", "siege_metal" };
        private static readonly string[] RoughNames = { "crude_iron", "weapon_iron", "siege_metal" };

        // The game's material for colored light: it shines by itself and brightens whatever is behind it.
        private static readonly string[] GlowNames = { "vertex_color_add_mat", "vertex_color_mat" };

        public static void Apply(Harmony harmony)
        {
            Type items = typeof(ItemCollectionElementViewExtensions);
            Type views = typeof(ItemObjectViewExtensions);
            Patch(harmony, AccessTools.Method(views, "GetMultiMeshCopy"), nameof(HeldPrefix));
            Patch(harmony, AccessTools.Method(views, "GetMultiMeshCopyWithGenderData"), nameof(HeldPrefix));
            Patch(harmony, AccessTools.Method(items, "GetHolsterMeshCopy"), nameof(WornPrefix));
            Patch(harmony, AccessTools.Method(items, "GetHolsterWithWeaponMeshCopy"), nameof(WornPrefix));
            Patch(harmony, AccessTools.Method(items, "GetFlyingMeshCopy"), nameof(FlyingPrefix));
        }

        private static void Patch(Harmony harmony, System.Reflection.MethodInfo method, string prefix)
        {
            if (method == null)
            {
                throw new MissingMethodException("The game no longer has the method that " + prefix + " needs.");
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(MeshPatches), prefix));
        }

        // __0 is the first argument of the game's method (the item), __result is the answer we hand back.
        public static bool HeldPrefix(ItemObject __0, ref MetaMesh __result)
        {
            switch (__0?.StringId)
            {
                case Ids.Gun: return !TryBuild(Models.Gun, ref __result);
                case Ids.Ammo:
                case Ids.Bullet: return !TryBuild(Models.Round, ref __result);
                default: return true;
            }
        }

        public static bool WornPrefix(ItemObject __0, ref MetaMesh __result) =>
            __0?.StringId != Ids.Ammo || !TryBuild(Models.AmmoBox, ref __result);

        public static bool FlyingPrefix(ItemObject __0, ref MetaMesh __result) =>
            (__0?.StringId != Ids.Ammo && __0?.StringId != Ids.Bullet) || !TryBuild(Models.Tracer, ref __result);

        // True if our model was built. If not, the game carries on and shows its own stand-in model.
        private static bool TryBuild(Func<Shape[]> model, ref MetaMesh result)
        {
            try
            {
                result = Build(model());
                return true;
            }
            catch (Exception e)
            {
                SubModule.Report("Minigun model", e);
                return false;
            }
        }

        // Turns our list of triangles into a real game model.
        private static MetaMesh Build(Shape[] shapes)
        {
            MetaMesh whole = MetaMesh.CreateMetaMesh();
            for (int i = 0; i < shapes.Length; i++)
            {
                Mesh mesh = Mesh.CreateMeshWithMaterial(FindMaterial(shapes[i].Glows ? GlowNames : shapes[i].Rough ? RoughNames : SteelNames));
                UIntPtr handle = mesh.LockEditDataWrite();
                try
                {
                    var corners = shapes[i].Corners;
                    for (int c = 0; c + 2 < corners.Count; c += 3)
                    {
                        mesh.AddFace(Add(mesh, corners[c], handle), Add(mesh, corners[c + 1], handle), Add(mesh, corners[c + 2], handle), handle);
                    }
                    if (!shapes[i].Glows)
                    {
                        mesh.ComputeTangents(); // lets the metal texture's bumps catch the light
                    }
                    mesh.UpdateBoundingBox();
                }
                finally
                {
                    mesh.UnlockEditDataWrite(handle);
                }
                mesh.Color = shapes[i].Color;
                if (shapes.Length > Models.FirstSpinning && i >= Models.FirstSpinning)
                {
                    mesh.SetLocalFrame(BarrelFrame(0f));
                }
                whole.AddMesh(mesh);
            }
            return whole;
        }

        // Where the barrels sit, turned by some angle.
        public static MatrixFrame BarrelFrame(float angle)
        {
            Mat3 rotation = Mat3.Identity;
            rotation.RotateAboutUp(angle); // "up" in the model's own directions is Z, along the barrels
            return new MatrixFrame(rotation, new Vec3(0f, Models.BarrelAxisY, 0f));
        }

        private static int Add(Mesh mesh, Shape.Corner c, UIntPtr handle) =>
            mesh.AddFaceCorner(new Vec3(c.X, c.Y, c.Z), new Vec3(c.NX, c.NY, c.NZ), new Vec2(c.U, c.V), c.Tint, handle);

        private static Material FindMaterial(string[] names)
        {
            foreach (string name in names)
            {
                Material material = Material.GetFromResource(name);
                if (material != null && material.IsValid)
                {
                    return material;
                }
            }
            return Material.GetDefaultMaterial();
        }
    }
}

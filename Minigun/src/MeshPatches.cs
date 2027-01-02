using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade.View;
using Debug = TaleWorlds.Library.Debug;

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

        // Building a model is slow, so each one is built once and kept here. The game gets cheap copies of it.
        // (Up to v1.3.0 every bullet fired built its own new models, which made the game lag.)
        private static readonly Dictionary<Func<Shape[]>, MetaMesh> Built = new Dictionary<Func<Shape[]>, MetaMesh>();

        // Called while a battle loads, so the slow part doesn't happen when you draw the gun.
        public static void Preload()
        {
            foreach (Func<Shape[]> model in new Func<Shape[]>[] { Models.Gun, Models.AmmoBox, Models.Round, Models.Tracer })
            {
                MetaMesh original = Original(model);
                original.PreloadForRendering();
                original.PreloadShaders(false, false);
            }
        }

        public static void Forget() => Built.Clear();

        private static MetaMesh Original(Func<Shape[]> model)
        {
            if (!Built.TryGetValue(model, out MetaMesh original) || !original.IsValid)
            {
                var time = Stopwatch.StartNew();
                original = Built[model] = Build(model());
                Debug.Print($"[Minigun] built model {model.Method.Name} in {time.ElapsedMilliseconds} ms");
            }
            return original;
        }

        private static MetaMesh Copy(MetaMesh original)
        {
            MetaMesh copy = original.CreateCopy();
            for (int i = 0; i < original.MeshCount; i++) // make sure the color and position of each part come along
            {
                Mesh from = original.GetMeshAtIndex(i), to = copy.GetMeshAtIndex(i);
                to.Color = from.Color;
                to.SetLocalFrame(from.GetLocalFrame());
            }
            return copy;
        }

        // True if our model was built. If not, the game carries on and shows its own stand-in model.
        private static bool TryBuild(Func<Shape[]> model, ref MetaMesh result)
        {
            try
            {
                result = Copy(Original(model));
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
                    shapes[i].Weld(out List<Shape.Corner> corners, out int[] triangles);
                    var ids = new int[corners.Count];
                    for (int c = 0; c < ids.Length; c++)
                    {
                        ids[c] = Add(mesh, corners[c], handle);
                    }
                    for (int t = 0; t + 2 < triangles.Length; t += 3)
                    {
                        mesh.AddFace(ids[triangles[t]], ids[triangles[t + 1]], ids[triangles[t + 2]], handle);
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
            // Once it's on the graphics card, free the editable version. The game does this for smithed weapons too.
            whole.SetEditDataPolicy(EditDataPolicy.KeepUntilFirstRender);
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

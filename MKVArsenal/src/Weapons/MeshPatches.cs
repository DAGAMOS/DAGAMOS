using System;
using System.Collections.Generic;
using System.Diagnostics;
using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade.View;
using Debug = TaleWorlds.Library.Debug;

namespace MKVArsenal.Weapons
{
    // When the game asks "what does this item look like?", these answer for our items with the models in Models.cs.
    // A "prefix" runs before the game's own method; returning false means "skip the original, use my answer".
    public static class MeshPatches
    {
        // These are the game's own metal materials. The first one that exists is used.
        // weapon_steel is the polished steel of smithed blades; crude_iron is duller.
        private static readonly string[] SteelNames = { "weapon_steel", "weapon_iron", "siege_metal" };
        private static readonly string[] RoughNames = { "crude_iron", "weapon_iron", "siege_metal" };

        // Plain white, seen from both sides, so our own colors decide how the cloth looks.
        private static readonly string[] ClothNames = { "plain_white_2sided", "plain_white1" };

        // The game's material for colored light: it shines by itself and brightens whatever is behind it.
        private static readonly string[] GlowNames = { "vertex_color_add_mat", "vertex_color_mat" };

        public static void Apply(Harmony harmony)
        {
            Type items = typeof(ItemCollectionElementViewExtensions);
            Type views = typeof(ItemObjectViewExtensions);
            Patch(harmony, AccessTools.Method(views, "GetMultiMeshCopy"), nameof(HeldPrefix));
            Patch(harmony, AccessTools.Method(views, "GetMultiMeshCopyWithGenderData"), nameof(HeldPrefix));
            Patch(harmony, AccessTools.Method(items, "GetHolsterMeshCopy"), nameof(WornPrefix));
            Patch(harmony, AccessTools.Method(items, "GetHolsterWithWeaponMeshCopy"), nameof(SheathedPrefix));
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
                case Ids.Hammer: return !TryBuild(BreachingModels.Hammer, ref __result);
                case Ids.Shield: return !TryBuild(BreachingModels.Shield, ref __result);
                case Ids.Tomahawk: return !TryBuild(BladeModels.Tomahawk, ref __result);
                case Ids.Sword: return !TryBuild(BladeModels.Sword, ref __result);
                case Ids.Knife: return !TryBuild(BladeModels.Knife, ref __result);
                case Ids.Pistol: return !TryBuild(PistolModels.Pistol, ref __result);
                case Ids.Banner: return !TryBuild(BannerModels.Standard, ref __result) || !ClanLogo.AddTo(__result);
                case Ids.Magazines:
                case Ids.Ammo:
                case Ids.Bullet: return !TryBuild(Models.Round, ref __result);
                default: return true;
            }
        }

        // What you wear while the weapon is in your hand: ammo, or an empty sheath.
        public static bool WornPrefix(ItemObject __0, ref MetaMesh __result)
        {
            switch (__0?.StringId)
            {
                case Ids.Ammo: return !TryBuild(Models.AmmoBox, ref __result);
                case Ids.Magazines: return !TryBuild(PistolModels.Pouch, ref __result);
                case Ids.Sword: return !TryBuild(BladeModels.SwordSheathOnly, ref __result);
                case Ids.Knife: return !TryBuild(BladeModels.KnifeSheathOnly, ref __result);
                default: return true;
            }
        }

        // What you wear while the weapon is put away.
        public static bool SheathedPrefix(ItemObject __0, ref MetaMesh __result)
        {
            switch (__0?.StringId)
            {
                case Ids.Sword: return !TryBuild(BladeModels.SwordSheathed, ref __result);
                case Ids.Knife: return !TryBuild(BladeModels.KnifeSheathed, ref __result);
                default: return WornPrefix(__0, ref __result);
            }
        }

        public static bool FlyingPrefix(ItemObject __0, ref MetaMesh __result)
        {
            switch (__0?.StringId)
            {
                case Ids.Ammo:
                case Ids.Bullet:
                case Ids.Magazines: return !TryBuild(Models.Tracer, ref __result);
                case Ids.Tomahawk: return !TryBuild(BladeModels.Tomahawk, ref __result);
                default: return true;
            }
        }

        // Building a model is slow, so each one is built once and kept here. The game gets cheap copies of it.
        // (Up to v1.3.0 every bullet fired built its own new models, which made the game lag.)
        private static readonly Dictionary<Func<Shape[]>, MetaMesh> Built = new Dictionary<Func<Shape[]>, MetaMesh>();

        // Called while a battle loads, so the slow part doesn't happen when you draw the gun.
        public static void Preload()
        {
            foreach (Func<Shape[]> model in new Func<Shape[]>[]
                     {
                         Models.Gun, Models.AmmoBox, Models.Round, Models.Tracer, BreachingModels.Hammer, BreachingModels.Shield,
                         BladeModels.Tomahawk, BladeModels.Sword, BladeModels.SwordSheathed, BladeModels.SwordSheathOnly,
                         BladeModels.Knife, BladeModels.KnifeSheathed, BladeModels.KnifeSheathOnly, PistolModels.Pistol, PistolModels.Pouch,
                         BannerModels.Standard,
                     })
            {
                Original(model);
            }
        }

        public static void Forget()
        {
            Built.Clear();
            ClanLogo.Forget();
        }

        // The color of each part of the MK-IV standard, as we made it.
        public static uint[] StandardColors()
        {
            MetaMesh original = Original(BannerModels.Standard);
            var colors = new uint[original.MeshCount];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = original.GetMeshAtIndex(i).Color;
            }
            return colors;
        }

        private static MetaMesh Original(Func<Shape[]> model)
        {
            // The game can throw away a model's contents between battles. An empty one is invisible, so build it again.
            if (!Built.TryGetValue(model, out MetaMesh original) || !original.IsValid || !original.HasVertexBufferOrEditDataOrPackageItem())
            {
                var time = Stopwatch.StartNew();
                original = Built[model] = Build(model());
                long ms = time.ElapsedMilliseconds;
                Debug.Print($"[MKVArsenal] built model {model.Method.Name} in {ms} ms. Original: {Describe(original)}. Copy: {Describe(original.CreateCopy())}");
            }
            return original;
        }

        private static string Describe(MetaMesh model)
        {
            long faces = 0;
            for (int i = 0; i < model.MeshCount; i++)
            {
                faces += model.GetMeshAtIndex(i).GetFaceCount();
            }
            BoundingBox box = model.GetBoundingBox();
            return $"{model.MeshCount} parts, {faces} triangles, has data {model.HasVertexBufferOrEditDataOrPackageItem()}, from {box.min} to {box.max}";
        }

        // True if our model was built. If not, the game carries on and shows its own stand-in model.
        private static bool TryBuild(Func<Shape[]> model, ref MetaMesh result)
        {
            try
            {
                result = Settings.Instance?.FreshModels == true ? Build(model()) : Original(model).CreateCopy();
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
                Mesh mesh = Mesh.CreateMeshWithMaterial(FindMaterial(shapes[i].Cloth ? ClothNames : shapes[i].Glows ? GlowNames : shapes[i].Rough ? RoughNames : SteelNames));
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
                if (shapes[i].Spins)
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

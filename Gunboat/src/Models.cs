using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using Debug = TaleWorlds.Library.Debug;
using Path = System.IO.Path;

namespace Gunboat
{
    // Turns the numbers of ModelFile into 3D models that the game can draw.
    public static class Models
    {
        private static ModelFile _file;

        // Building is slow, so each part is built once and kept here. The game gets cheap copies.
        private static readonly MetaMesh[] Built = new MetaMesh[ModelFile.Groups];
        private static float _brightness;

        // Modules/Gunboat/Model, found from where our DLL is (Modules/Gunboat/bin/Win64_Shipping_Client).
        private static string Folder => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "..", "..", "Model"));

        public static void Forget() => Array.Clear(Built, 0, Built.Length);

        public static MetaMesh Part(int group)
        {
            float brightness = Settings.Instance?.Brightness ?? 1f;
            if (brightness != _brightness)
            {
                _brightness = brightness;
                Forget();
            }
            MetaMesh model = Built[group];
            // The game can throw away a model's contents between battles. An empty one is invisible, so build it again.
            if (model == null || !model.IsValid || !model.HasVertexBufferOrEditDataOrPackageItem())
            {
                var time = Stopwatch.StartNew();
                model = Built[group] = Build(group);
                Debug.Print($"[Gunboat] built part {group} in {time.ElapsedMilliseconds} ms: {model.MeshCount} pieces");
            }
            return model.CreateCopy();
        }

        private static MetaMesh Build(int group)
        {
            if (_file == null)
            {
                _file = ModelFile.Read(Path.Combine(Folder, "gunboat.bin"));
            }
            MetaMesh model = MetaMesh.CreateMetaMesh();
            foreach (ModelFile.Piece piece in _file.Pieces)
            {
                if (piece.Group == group)
                {
                    model.AddMesh(Build(piece));
                }
            }
            return model;
        }

        private static Mesh Build(ModelFile.Piece piece)
        {
            Paint.Get(piece.Kind, out Material material, out uint color);
            Mesh mesh = Mesh.CreateMeshWithMaterial(material);
            UIntPtr handle = mesh.LockEditDataWrite();
            try
            {
                float[] c = piece.Corners;
                var ids = new int[c.Length / ModelFile.Size];
                for (int i = 0; i < ids.Length; i++)
                {
                    int k = i * ModelFile.Size;
                    // Corners in nooks are a bit gray, which the game treats as less light from the sky.
                    uint light = (uint)(255f * Math.Max(0f, Math.Min(1f, c[k + 8])));
                    ids[i] = mesh.AddFaceCorner(new Vec3(c[k], c[k + 1], c[k + 2]), new Vec3(c[k + 3], c[k + 4], c[k + 5]),
                        new Vec2(c[k + 6], c[k + 7]), 0xFF000000 | light << 16 | light << 8 | light, handle);
                }
                int[] t = piece.Triangles;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    mesh.AddFace(ids[t[i]], ids[t[i + 1]], ids[t[i + 2]], handle);
                }
                mesh.ComputeTangents();
                mesh.UpdateBoundingBox();
            }
            finally
            {
                mesh.UnlockEditDataWrite(handle);
            }
            mesh.Color = color;
            return mesh;
        }

        // A thin ring that faces along Z: the sight that shows where the cannons aim.
        public static MetaMesh Ring()
        {
            Mesh mesh = Mesh.CreateMeshWithMaterial(Paint.Flat());
            UIntPtr handle = mesh.LockEditDataWrite();
            try
            {
                const int Steps = 32;
                void Band(float inner, float outer, float from, float to)
                {
                    int Corner(float angle, float r, float z) => mesh.AddFaceCorner(new Vec3((float)Math.Cos(angle) * r, (float)Math.Sin(angle) * r, 0f),
                        new Vec3(0f, 0f, z), new Vec2(0f, 0f), 0xFFFFFFFF, handle);
                    // Once for each side, because a surface can only be seen from its front.
                    mesh.AddFace(Corner(from, inner, 1f), Corner(from, outer, 1f), Corner(to, outer, 1f), handle);
                    mesh.AddFace(Corner(from, inner, 1f), Corner(to, outer, 1f), Corner(to, inner, 1f), handle);
                    mesh.AddFace(Corner(to, outer, -1f), Corner(from, outer, -1f), Corner(from, inner, -1f), handle);
                    mesh.AddFace(Corner(to, inner, -1f), Corner(to, outer, -1f), Corner(from, inner, -1f), handle);
                }
                for (int i = 0; i < Steps; i++)
                {
                    Band(0.86f, 1f, i * 2f * (float)Math.PI / Steps, (i + 1) * 2f * (float)Math.PI / Steps);
                    Band(0f, 0.13f, i * 2f * (float)Math.PI / Steps, (i + 1) * 2f * (float)Math.PI / Steps);
                }
                mesh.ComputeTangents();
                mesh.UpdateBoundingBox();
            }
            finally
            {
                mesh.UnlockEditDataWrite(handle);
            }
            MetaMesh model = MetaMesh.CreateMetaMesh();
            model.AddMesh(mesh);
            return model;
        }
    }
}

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using Debug = TaleWorlds.Library.Debug;
using Path = System.IO.Path;

namespace MKVArsenal.Quad
{
    // Turns the numbers of ModelFile into 3D models that the game can draw.
    public static class Models
    {
        private const int WholeQuad = ModelFile.Groups; // one place more: everything together

        private static ModelFile _file;

        // Building is slow, so each model is built once and kept here. The game gets cheap copies.
        private static readonly MetaMesh[] Built = new MetaMesh[ModelFile.Groups + 1];
        private static float _brightness;

        // Modules/MKVArsenal/Model, found from where our DLL is (Modules/MKVArsenal/bin/Win64_Shipping_Client).
        private static string Folder => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "..", "..", "Model"));

        // One moving group, around its own turning point.
        public static MetaMesh Part(int group) => Original(group).CreateCopy();

        // The whole quad standing still, for pictures, the inventory and the campaign map.
        public static MetaMesh Whole() => Original(WholeQuad).CreateCopy();

        public static void Forget() => Array.Clear(Built, 0, Built.Length);

        private static MetaMesh Original(int which)
        {
            float brightness = Settings.Instance?.Brightness ?? 1f;
            if (brightness != _brightness)
            {
                _brightness = brightness;
                Forget();
            }
            MetaMesh model = Built[which];
            // The game can throw away a model's contents between battles. An empty one is invisible, so build it again.
            if (model == null || !model.IsValid || !model.HasVertexBufferOrEditDataOrPackageItem())
            {
                var time = Stopwatch.StartNew();
                model = Built[which] = Build(which);
                BoundingBox box = model.GetBoundingBox();
                Debug.Print($"[MKVArsenal] built model {which} in {time.ElapsedMilliseconds} ms: {model.MeshCount} pieces, from {box.min} to {box.max}");
            }
            return model;
        }

        private static MetaMesh Build(int which)
        {
            MetaMesh model = MetaMesh.CreateMetaMesh();
            if (which != WholeQuad)
            {
                Add(model, which, 0f, 0f, 0f, 1f);
                return model;
            }
            Add(model, ModelFile.Body, 0f, 0f, 0f, 1f);
            Add(model, ModelFile.Steering, 0f, ModelFile.PivotY, ModelFile.PivotZ, 1f);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    // The left wheels are turned around, so that the hubs point out on both sides.
                    Add(model, ModelFile.Wheel, side * ModelFile.TrackX, end * ModelFile.AxleY, ModelFile.WheelRadius, side);
                }
            }
            return model;
        }

        private static void Add(MetaMesh model, int group, float x, float y, float z, float turn)
        {
            if (_file == null)
            {
                _file = ModelFile.Read(Path.Combine(Folder, "quad.bin"));
            }
            foreach (ModelFile.Piece piece in _file.Pieces)
            {
                if (piece.Group == group)
                {
                    model.AddMesh(Build(piece, x, y, z, turn));
                }
            }
        }

        // turn is 1, or -1 for half a turn around the vertical.
        private static Mesh Build(ModelFile.Piece piece, float x, float y, float z, float turn)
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
                    // Corners deep inside the quad are a bit gray, which the game treats as less light from the sky.
                    uint light = (uint)(255f * Math.Max(0f, Math.Min(1f, c[k + 8])));
                    ids[i] = mesh.AddFaceCorner(new Vec3(c[k] * turn + x, c[k + 1] * turn + y, c[k + 2] + z),
                        new Vec3(c[k + 3] * turn, c[k + 4] * turn, c[k + 5]), new Vec2(c[k + 6], c[k + 7]),
                        0xFF000000 | light << 16 | light << 8 | light, handle);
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
    }
}

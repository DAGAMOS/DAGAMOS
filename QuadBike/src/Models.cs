using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using Debug = TaleWorlds.Library.Debug;
using Path = System.IO.Path;

namespace QuadBike
{
    // Turns the numbers of ModelFile into 3D models that the game can draw.
    public static class Models
    {
        private static ModelFile _file;

        // Modules/QuadBike/Model, found from where our DLL is (Modules/QuadBike/bin/Win64_Shipping_Client).
        public static string Folder => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "..", "..", "Model"));

        // One moving group, around its own turning point.
        public static MetaMesh Part(int group)
        {
            MetaMesh model = MetaMesh.CreateMetaMesh();
            Add(model, group, 0f, 0f, 0f, 1f);
            return model;
        }

        // The whole quad standing still, for pictures, the inventory and the campaign map.
        public static MetaMesh Whole()
        {
            var time = Stopwatch.StartNew();
            MetaMesh model = MetaMesh.CreateMetaMesh();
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
            Debug.Print($"[QuadBike] built the whole model in {time.ElapsedMilliseconds} ms, {model.MeshCount} pieces");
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
                var ids = new int[c.Length / 8];
                for (int i = 0; i < ids.Length; i++)
                {
                    int k = i * 8;
                    ids[i] = mesh.AddFaceCorner(new Vec3(c[k] * turn + x, c[k + 1] * turn + y, c[k + 2] + z),
                        new Vec3(c[k + 3] * turn, c[k + 4] * turn, c[k + 5]), new Vec2(c[k + 6], c[k + 7]), 0xFFFFFFFF, handle);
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

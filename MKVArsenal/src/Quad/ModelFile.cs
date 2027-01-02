using System;
using System.Collections.Generic;
using System.IO;

namespace MKVArsenal.Quad
{
    // The quad's 3D model as plain numbers, read from Model/quad.bin (made by tools/make_quad.py).
    // This file knows nothing about the game, so tests/ can check it without starting Bannerlord.
    public class ModelFile
    {
        // The first three groups move separately. The last one is the picture of the armor kit.
        public const int Body = 0, Steering = 1, Wheel = 2, Plates = 3, Groups = 4;

        // What a piece is made of. Same order as KINDS in tools/quad.py; the last one is the stickers.
        public const int Paint = 0, Rubber = 1, Rim = 2, Metal = 3, Plastic = 4, Seat = 5, Silver = 6, Lamp = 7, Red = 8, Orange = 9, Black = 10, Writing = 11;

        // A corner: where it is (3 numbers), which way it faces (3), its spot on the metal picture (2), how much light gets there (1).
        public const int Size = 9;

        public class Piece
        {
            public int Group, Kind;
            public float[] Corners; // 9 numbers each, see below
            public int[] Triangles; // 3 corner numbers each
        }

        public readonly List<Piece> Pieces = new List<Piece>();

        // Measurements of the model in meters. They match tools/quad.py. X is right, Y is forward, Z is up, the ground is 0.
        public const float AxleY = 0.68f, TrackX = 0.475f, WheelRadius = 0.31f;
        public const float SeatY = -0.22f, SeatZ = 0.86f;
        public const float PivotY = 0.30f, PivotZ = 0.93f;                // the handlebars turn around here
        public const float GripX = 0.40f, GripY = 0.225f, GripZ = 1.13f;  // middle of each grip

        public static ModelFile Read(string path)
        {
            var model = new ModelFile();
            using (var file = new BinaryReader(File.OpenRead(path)))
            {
                if (new string(file.ReadChars(4)) != "QUAD")
                {
                    throw new InvalidDataException(path + " is not a quad bike model.");
                }
                int count = file.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    var piece = new Piece { Group = file.ReadInt32(), Kind = file.ReadInt32() };
                    int corners = file.ReadInt32(), triangles = file.ReadInt32();
                    piece.Corners = new float[corners * Size];
                    piece.Triangles = new int[triangles * 3];
                    Buffer.BlockCopy(file.ReadBytes(piece.Corners.Length * 4), 0, piece.Corners, 0, piece.Corners.Length * 4);
                    Buffer.BlockCopy(file.ReadBytes(piece.Triangles.Length * 4), 0, piece.Triangles, 0, piece.Triangles.Length * 4);
                    model.Pieces.Add(piece);
                }
            }
            return model;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace Gunboat
{
    // The gunboat's 3D model as plain numbers, read from Model/gunboat.bin (made by tools/make_gunboat.py).
    // This file knows nothing about the game, so tests/ can check it without starting Bannerlord.
    public class ModelFile
    {
        // The parts that move separately.
        public const int Hull = 0, Turret = 1, Gun = 2, Wheel = 3, Groups = 4;

        // What a piece is made of. Same order as KINDS in tools/gunboat.py.
        public const int Kinds = 16;

        // A corner: where it is (3 numbers), which way it faces (3), its spot on the metal picture (2), how much light gets there (1).
        public const int Size = 9;

        // Measurements in meters. They match tools/gunboat.py. X is right, Y is forward, Z is up.
        public const float TurretY = 4.45f, TurretZ = 1.10f;       // the turret turns around here
        public const float TrunnionY = 0.62f, TrunnionZ = 0.62f;   // from there: the guns tip up and down around here
        public const float GunX = 0.31f, Muzzle = 3.55f;           // distance of each barrel from the middle, and its length
        public const float WheelY = 1.33f, WheelZ = 1.60f, WheelRadius = 0.20f;

        // How high the aft deck is. The same line as DECK in tools/gunboat.py.
        private static readonly float[] DeckY = { -9.6f, -8f, -7f, -5.5f, -4.5f, -3f }, DeckZ = { 0.61f, 0.57f, 0.525f, 0.418f, 0.352f, 0.332f };

        public static float DeckHeight(float y)
        {
            for (int i = 1; i < DeckY.Length; i++)
            {
                if (y <= DeckY[i])
                {
                    return DeckZ[i - 1] + (DeckZ[i] - DeckZ[i - 1]) * Math.Max(0f, (y - DeckY[i - 1]) / (DeckY[i] - DeckY[i - 1]));
                }
            }
            return DeckZ[DeckZ.Length - 1];
        }

        public class Piece
        {
            public int Group, Kind;
            public float[] Corners;
            public int[] Triangles; // 3 corner numbers each
        }

        public readonly List<Piece> Pieces = new List<Piece>();

        public static ModelFile Read(string path)
        {
            var model = new ModelFile();
            using (var file = new BinaryReader(File.OpenRead(path)))
            {
                if (new string(file.ReadChars(4)) != "BOAT")
                {
                    throw new InvalidDataException(path + " is not a gunboat model.");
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

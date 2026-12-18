using System;
using System.IO;
using System.IO.Compression;

namespace BattleOverviewMap
{
    // Turns raw pixels (red, green, blue, alpha bytes) into a PNG file in memory.
    // We need this because the game's Texture.CreateFromMemory() loads pictures from image files,
    // the same way it loads player avatars downloaded from the internet.
    internal static class PngWriter
    {
        public static byte[] Encode(byte[] rgba, int width, int height)
        {
            using (var png = new MemoryStream())
            {
                // Every PNG starts with these 8 "magic" bytes.
                png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);

                // IHDR chunk: size, 8 bits per channel, color type 6 (RGBA).
                var header = new byte[13];
                WriteBigEndian(header, 0, (uint)width);
                WriteBigEndian(header, 4, (uint)height);
                header[8] = 8; header[9] = 6; header[10] = 0; header[11] = 0; header[12] = 0;
                WriteChunk(png, "IHDR", header);

                // IDAT chunk: the pixel rows, each starting with a 0 byte ("no filter"), zlib-compressed.
                int stride = width * 4;
                var raw = new byte[(stride + 1) * height];
                for (int y = 0; y < height; y++)
                {
                    raw[y * (stride + 1)] = 0;
                    Buffer.BlockCopy(rgba, y * stride, raw, y * (stride + 1) + 1, stride);
                }
                WriteChunk(png, "IDAT", Zlib(raw));

                WriteChunk(png, "IEND", new byte[0]);
                return png.ToArray();
            }
        }

        // zlib = a 2-byte header + deflate data + an Adler-32 checksum.
        private static byte[] Zlib(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                ms.WriteByte(0x78); ms.WriteByte(0x9C);
                using (var deflate = new DeflateStream(ms, CompressionLevel.Fastest, true))
                    deflate.Write(data, 0, data.Length);
                uint a = 1, b = 0;
                foreach (byte d in data) { a = (a + d) % 65521; b = (b + a) % 65521; }
                var sum = new byte[4];
                WriteBigEndian(sum, 0, (b << 16) | a);
                ms.Write(sum, 0, 4);
                return ms.ToArray();
            }
        }

        private static void WriteChunk(Stream s, string type, byte[] data)
        {
            var len = new byte[4];
            WriteBigEndian(len, 0, (uint)data.Length);
            s.Write(len, 0, 4);
            var typeBytes = new byte[] { (byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3] };
            s.Write(typeBytes, 0, 4);
            s.Write(data, 0, data.Length);
            uint crc = Crc(Crc(0xFFFFFFFF, typeBytes), data) ^ 0xFFFFFFFF;
            var crcBytes = new byte[4];
            WriteBigEndian(crcBytes, 0, crc);
            s.Write(crcBytes, 0, 4);
        }

        private static uint[] _crcTable;

        private static uint Crc(uint crc, byte[] data)
        {
            if (_crcTable == null)
            {
                _crcTable = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                    _crcTable[n] = c;
                }
            }
            foreach (byte d in data) crc = _crcTable[(crc ^ d) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        private static void WriteBigEndian(byte[] buf, int offset, uint v)
        {
            buf[offset] = (byte)(v >> 24); buf[offset + 1] = (byte)(v >> 16);
            buf[offset + 2] = (byte)(v >> 8); buf[offset + 3] = (byte)v;
        }
    }
}

using System;
using TaleWorlds.Engine;

namespace MKVArsenal.Quad
{
    // What the surfaces look like: one of the game's own materials, tinted with a color.
    // (v1.0.0 loaded its own paint pictures while playing. The game drew those black, so now there are none.)
    public static class Paint
    {
        // The first of the game's materials that exists is used.
        private static readonly string[] Matte = { "plain_white", "grey" };                       // pure white without shine: shows exactly the tint
        private static readonly string[] Steel = { "weapon_steel", "weapon_iron", "siege_metal" }; // light gray, polished
        private static readonly string[] Iron = { "crude_iron", "weapon_iron", "siege_metal" };    // mid gray, dull

        // In the order of ModelFile: paint, rubber, rim, metal, plastic, seat, silver, lamp, red, orange, black, writing.
        private static readonly string[][] Materials = { Matte, Matte, Steel, Iron, Matte, Matte, Steel, Matte, Matte, Matte, Matte, Matte };
        private static readonly uint[] Colors =
        {
            0x68724A, 0x2A2A29, 0xCECDB4, 0xA8ABAE, 0x38393A, 0x282829, 0xB0B3B4, 0xF0F4F6, 0xB41E14, 0xDC6A18, 0x0F0F0F, 0xD6D8C8,
        };

        public static void Get(int kind, out Material material, out uint color)
        {
            material = Find(Materials[kind]);
            float bright = Settings.Instance?.Brightness ?? 1f;
            uint Level(int shift) => (uint)Math.Min(255f, (Colors[kind] >> shift & 0xFF) * bright) << shift;
            color = 0xFF000000 | Level(16) | Level(8) | Level(0);
        }

        private static Material Find(string[] names)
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

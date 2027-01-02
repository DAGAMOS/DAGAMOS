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

        // In the order of ModelFile: paint, rubber, rim, metal, plastic, seat, silver, lamp, red, orange, black, writing.
        private static readonly string[][] Materials = { Matte, Matte, Steel, Matte, Matte, Matte, Steel, Matte, Matte, Matte, Matte, Matte };
        private static readonly uint[] Colors =
        {
            0x667049, 0x2C2C2B, 0xCECDB4, 0x55585B, 0x3C3D3E, 0x2A2A2B, 0xB0B3B4, 0xF0F4F6, 0xB41E14, 0xDC6A18, 0x0F0F0F, 0xD6D8C8,
        };

        public static void Get(int kind, out Material material, out uint color)
        {
            material = Find(Materials[kind]);
            float bright = Settings.Instance?.Brightness ?? 1f;
            uint Level(int shift) => (uint)Math.Round(255f * Math.Min(1f, AsLight(Colors[kind] >> shift & 0xFF) * bright)) << shift;
            color = 0xFF000000 | Level(16) | Level(8) | Level(0);
        }

        // Pictures store colors the way a screen shows them, but the game wants the amount of light. The two are not the same:
        // half of the screen scale is only a fifth of the light. (v1.1.0 skipped this step, so everything looked pale.)
        private static float AsLight(uint level) => (float)Math.Pow(level / 255.0, 2.2);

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

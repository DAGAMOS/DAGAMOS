using System;
using TaleWorlds.Engine;

namespace Gunboat
{
    // What the surfaces look like: one of the game's own materials, tinted with a color.
    public static class Paint
    {
        // The first of the game's materials that exists is used.
        private static readonly string[] Matte = { "plain_white", "grey" };                        // pure white without shine: shows exactly the tint
        private static readonly string[] Steel = { "weapon_steel", "weapon_iron", "siege_metal" }; // light gray, polished

        // In the order of KINDS in tools/gunboat.py.
        private static readonly (string[] Material, uint Color)[] Kinds =
        {
            (Matte, 0x6C725A), // paint: olive green
            (Matte, 0x2E3234), // bottom: the dark part under the painted line
            (Matte, 0x343635), // rubber
            (Matte, 0x6E6F68), // deck
            (Matte, 0x8C8D86), // tread: the raised pattern on the deck
            (Steel, 0x8C8F8E), // metal
            (Matte, 0x3A3C3C), // dark metal
            (Steel, 0xB0B3B4), // silver
            (Matte, 0xD6D6CE), // white
            (Matte, 0x3C4E58), // glass
            (Steel, 0xB88A48), // bronze
            (Matte, 0xB41E14), // red
            (Matte, 0x5CAAB0), // teal
            (Matte, 0xC4C7B0), // writing
            (Matte, 0x4A4E46), // inside
            (Matte, 0xE1E6E9), // lamp
        };

        public static void Get(int kind, out Material material, out uint color)
        {
            material = Find(Kinds[kind].Material);
            color = Light(Kinds[kind].Color, Settings.Instance?.Brightness ?? 1f);
        }

        public static Material Flat() => Find(Matte);

        // Pictures store colors the way a screen shows them, but the game wants the amount of light.
        // The two are not the same: half of the screen scale is only a fifth of the light.
        public static uint Light(uint color, float brightness)
        {
            uint Level(int shift) => (uint)Math.Round(255.0 * Math.Min(1.0, Math.Pow((color >> shift & 0xFF) / 255.0, 2.2) * brightness)) << shift;
            return 0xFF000000 | Level(16) | Level(8) | Level(0);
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

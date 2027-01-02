using System;
using System.IO;
using TaleWorlds.Engine;
using Path = System.IO.Path;

namespace QuadBike
{
    // The materials: what the surfaces look like. We copy one of the game's metal materials and give it our own pictures.
    public static class Paint
    {
        // The first of the game's materials that exists is used.
        private static readonly string[] Shiny = { "weapon_steel", "crude_iron", "siege_metal" };
        private static readonly string[] Dull = { "crude_iron", "weapon_iron", "siege_metal" };

        // For the "Simple paint" setting: one plain color per kind, in the order of ModelFile.
        private static readonly uint[] PlainColors =
        {
            0xFF6E7A48, 0xFF2A2A29, 0xFF9C9B88, 0xFF45484A, 0xFF383939, 0xFF262627, 0xFFA2A5A6, 0xFFF0F4F6, 0xFFB41E14, 0xFFDC6A18, 0xFF0C0C0C,
        };

        private static Material _painted;
        private static Texture _color, _shine, _flat;

        public static void Get(int kind, out Material material, out uint color)
        {
            if (Settings.Instance?.SimplePaint != true)
            {
                material = Painted();
                float bright = Settings.Instance?.Brightness ?? 1f;
                uint level = (uint)Math.Max(0f, Math.Min(255f, 255f * bright));
                color = 0xFF000000 | level << 16 | level << 8 | level;
                return;
            }
            bool dull = kind == ModelFile.Rubber || kind == ModelFile.Plastic || kind == ModelFile.Seat || kind == ModelFile.Paint || kind == ModelFile.Writing;
            material = Find(dull ? Dull : Shiny);
            color = PlainColors[kind == ModelFile.Writing ? ModelFile.Paint : kind];
        }

        public static void Forget() => _painted = null;

        private static Material Painted()
        {
            if (_painted != null && _painted.IsValid && Usable(_color) && Usable(_shine) && Usable(_flat))
            {
                return _painted;
            }
            if (!Usable(_color) || !Usable(_shine) || !Usable(_flat))
            {
                _color = Load("quad_color.png");
                _shine = Load("quad_shine.png");
                _flat = Load("quad_flat.png");
            }
            Material copy = Find(Dull).CreateCopy();
            copy.SetTexture(Material.MBTextureType.DiffuseMap, _color);
            copy.SetTexture(Material.MBTextureType.SpecularMap, _shine);
            copy.SetTexture(Material.MBTextureType.BumpMap, _flat);
            return _painted = copy;
        }

        private static bool Usable(Texture texture) => texture != null && texture.IsValid && !texture.IsReleased;

        private static Texture Load(string name)
        {
            Texture texture = Texture.CreateFromMemory(File.ReadAllBytes(Path.Combine(Models.Folder, name)));
            if (texture == null || !texture.IsValid)
            {
                throw new InvalidDataException("The game could not read " + name);
            }
            texture.Name = Path.GetFileNameWithoutExtension(name);
            return texture;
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

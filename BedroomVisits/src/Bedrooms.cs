using System.Collections.Generic;
using System.IO;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.ModuleManager;

namespace BedroomVisits
{
    // One bedroom map: its scene, the castle level it is built with, and what someone in it sees.
    internal sealed class Bedroom
    {
        public string Scene;
        public int Level;
        public string Look;

        public bool IsInstalled => File.Exists(Path.Combine(
            ModuleHelper.GetModuleFullPath("BedroomVisits"), "SceneObj", Scene, "scene.xscene"));
    }

    // Which bedroom belongs to which settlement culture.
    internal static class Bedrooms
    {
        // Scene and Level match tools/make_bedrooms.py, which builds the maps.
        private static readonly Dictionary<string, Bedroom> ByCulture = new Dictionary<string, Bedroom>
        {
            ["empire"] = new Bedroom { Scene = "bedroom_empire", Level = 2,
                Look = "an imperial bedroom with a fine bed, patterned carpets, a tapestry, cushioned chairs, candles and a marble bust" },
            ["battania"] = new Bedroom { Scene = "bedroom_battania", Level = 1,
                Look = "a Battanian chamber with a large bed, furs on the wooden floor, woven hangings, chests, torches and heavy curtains drawn shut" },
            ["khuzait"] = new Bedroom { Scene = "bedroom_khuzait", Level = 2,
                Look = "a Khuzait bedroom with a low lordly bed, carpets and furs, a painted wardrobe, chests and candles" },
            ["sturgia"] = new Bedroom { Scene = "bedroom_sturgia", Level = 3,
                Look = "a Sturgian bedroom with a carved bed, furs and hides, horns and antlers on the walls, shelves of books and drawn curtains" },
            ["nord"] = new Bedroom { Scene = "bedroom_nord", Level = 2,
                Look = "a Nordic bedroom behind a timber wall, with a carved bed, furs and carpets, a laid table, chests and torches" },
            ["vlandia"] = new Bedroom { Scene = "bedroom_vlandia", Level = 3,
                Look = "a Vlandian stone bedchamber with a canopied bed, tapestries, closets, books and candlelight" },
            ["aserai"] = new Bedroom { Scene = "bedroom_aserai", Level = 1,
                Look = "an Aserai bedroom with a wide bed, carved folding screens, carpets and cushions, vases, plants and candles" }
        };

        // The settlement's own bedroom, or the nearest thing that is installed. Null if none is.
        public static Bedroom For(Settlement settlement)
        {
            string culture = settlement.Culture?.StringId ?? "empire";
            foreach (string id in new[] { culture, culture == "nord" ? "sturgia" : "empire", "empire" })
                if (ByCulture.TryGetValue(id, out var bedroom) && bedroom.IsInstalled)
                    return bedroom;
            return null;
        }
    }
}

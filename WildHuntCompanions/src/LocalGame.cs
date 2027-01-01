using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ModuleManager;
using TaleWorlds.ObjectSystem;

namespace WildHuntCompanions
{
    // Which of Wild Hunt's animals live where the player is. Reads Wild Hunt's own quarry.xml,
    // so changes made there count here too.
    internal static class LocalGame
    {
        private const float Around = 4f;

        internal sealed class Animal
        {
            public string ItemId;
            public string Plural;
            public float Weight;
            public float Snow;
            public HashSet<string> Terrains;
        }

        public static List<Animal> Parse(XElement root)
        {
            char[] gaps = { ' ', ',' };
            return root.Elements("Animal").Select(e => new Animal
            {
                ItemId = (string)e.Attribute("item"),
                Plural = StripId((string)e.Attribute("plural")),
                Weight = (float?)e.Attribute("grounds") ?? 0f,
                Snow = (float?)e.Attribute("snow") ?? 0f,
                Terrains = new HashSet<string>(((string)e.Attribute("terrains") ?? "").Split(gaps, StringSplitOptions.RemoveEmptyEntries))
            }).Where(a => a.Weight > 0f && !string.IsNullOrEmpty(a.ItemId)).ToList();
        }

        // "{=wh_hare_plural}hares" -> "hares"
        private static string StripId(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            int end = text.StartsWith("{=") ? text.IndexOf('}') : -1;
            return text.Substring(end + 1);
        }

        // An animal that lives here or right around here, or null.
        public static Animal Here()
        {
            Animal found = null;
            Log.Guard("looking for game", () =>
            {
                string path = Path.Combine(ModuleHelper.GetModuleFullPath("WildHunt"), "ModuleData", "quarry.xml");
                var all = Parse(XDocument.Load(path).Root)
                    .Where(a => MBObjectManager.Instance.GetObject<ItemObject>(a.ItemId) != null).ToList();
                Vec2 center = MobileParty.MainParty.Position.ToVec2();
                var here = all.Where(a => LivesAt(a, center)).ToList();
                for (int i = 0; i < 8 && here.Count == 0; i++)
                {
                    Vec2 spot = center + Vec2.FromRotation(i * (float)Math.PI / 4f) * Around;
                    here = all.Where(a => LivesAt(a, spot)).ToList();
                }
                float luck = MBRandom.RandomFloat * here.Sum(a => a.Weight);
                found = here.FirstOrDefault(a => (luck -= a.Weight) <= 0f) ?? here.FirstOrDefault();
            });
            return found;
        }

        private static bool LivesAt(Animal animal, Vec2 spot)
        {
            var map = Campaign.Current.MapSceneWrapper;
            var place = new CampaignVec2(spot, true);
            if (!place.IsValid() || !animal.Terrains.Contains(map.GetFaceTerrainType(place.Face).ToString())) return false;
            return animal.Snow <= 0f || map.GetSnowAmountAtPosition(spot) / 255f >= animal.Snow;
        }
    }
}

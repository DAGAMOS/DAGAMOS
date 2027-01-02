using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace QuadBike
{
    public static class Ids
    {
        // These match the ids in ModuleData/quadbike_items.xml.
        public const string Quad = "dagamos_quadbike", Armor = "dagamos_quadbike_armor";
    }

    // Puts one quad bike and one armor kit in your inventory, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given, _armorGiven;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("dagamos_quadbike_given", ref _given);
            dataStore.SyncData("dagamos_quadbike_armor_given", ref _armorGiven); // apart, because the armor came later (v1.1.0)
        }

        // Runs while you are on the campaign map, so your party surely exists by now.
        private void OnMapTick(float dt)
        {
            if (!_given)
            {
                _given = true;
                Give(Ids.Quad, "A quad bike is in your inventory. Put it in your horse slot to ride it.");
            }
            if (!_armorGiven)
            {
                _armorGiven = true;
                Give(Ids.Armor, "Quad bike armor is in your inventory. Put it in the horse armor slot. It doesn't show on the quad.");
            }
        }

        // The button on the settings page.
        public static void GiveFromMenu()
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                Say("Load a campaign first, then press this on the map.", Colors.Yellow);
                return;
            }
            Give(Ids.Quad, "A quad bike was added to your inventory.");
            Give(Ids.Armor, "Quad bike armor was added to your inventory.");
        }

        private static void Give(string id, string message)
        {
            try
            {
                var item = MBObjectManager.Instance.GetObject<ItemObject>(id);
                if (item == null)
                {
                    Say("Quad bike: the item didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                    return;
                }
                MobileParty.MainParty.ItemRoster.AddToCounts(item, 1);
                Say(message, Colors.Green);
            }
            catch (Exception e)
            {
                SubModule.Report("Giving the quad bike", e);
            }
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

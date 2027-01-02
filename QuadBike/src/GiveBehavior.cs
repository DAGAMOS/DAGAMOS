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
        public const string Quad = "dagamos_quadbike"; // matches the id in ModuleData/quadbike_items.xml
    }

    // Puts one quad bike in your inventory, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore) => dataStore.SyncData("dagamos_quadbike_given", ref _given);

        // Runs while you are on the campaign map, so your party surely exists by now.
        private void OnMapTick(float dt)
        {
            if (!_given)
            {
                _given = true;
                Give();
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
            Give();
        }

        private static void Give()
        {
            try
            {
                var quad = MBObjectManager.Instance.GetObject<ItemObject>(Ids.Quad);
                if (quad == null)
                {
                    Say("Quad bike: the item didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                    return;
                }
                MobileParty.MainParty.ItemRoster.AddToCounts(quad, 1);
                Say("A quad bike is in your inventory. Put it in your horse slot to ride it.", Colors.Green);
            }
            catch (Exception e)
            {
                SubModule.Report("Giving the quad bike", e);
            }
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

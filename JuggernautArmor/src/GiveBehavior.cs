using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace JuggernautArmor
{
    // Puts one full suit in your inventory, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore) => dataStore.SyncData("dagamos_juggernaut_given", ref _given);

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
                foreach (string id in Suit.Ids)
                {
                    var piece = MBObjectManager.Instance.GetObject<ItemObject>(id);
                    if (piece == null)
                    {
                        Say("Juggernaut Armor: its items didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                        return;
                    }
                    MobileParty.MainParty.ItemRoster.AddToCounts(piece, 1);
                }
                Say("The juggernaut armor is in your inventory. Put on all five pieces.", Colors.Green);
            }
            catch (Exception e)
            {
                SubModule.Report("Giving the juggernaut armor", e);
            }
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

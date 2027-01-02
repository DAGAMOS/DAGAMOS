using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Minigun
{
    public static class Ids
    {
        // These match the ids in ModuleData/minigun_items.xml.
        public const string Gun = "dagamos_minigun";
        public const string Ammo = "dagamos_minigun_ammo";
        public const string Bullet = "dagamos_minigun_bullet";
    }

    // Puts one minigun and one ammo drum in your inventory, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore) => dataStore.SyncData("dagamos_minigun_given", ref _given);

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
                var gun = MBObjectManager.Instance.GetObject<ItemObject>(Ids.Gun);
                var ammo = MBObjectManager.Instance.GetObject<ItemObject>(Ids.Ammo);
                if (gun == null || ammo == null)
                {
                    Say("Minigun: its items didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                    return;
                }
                MobileParty.MainParty.ItemRoster.AddToCounts(gun, 1);
                MobileParty.MainParty.ItemRoster.AddToCounts(ammo, 1);
                Say("A minigun and an ammo drum are in your inventory. Equip both, then hold attack to fire.", Colors.Green);
            }
            catch (Exception e)
            {
                SubModule.Report("Giving the minigun", e);
            }
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

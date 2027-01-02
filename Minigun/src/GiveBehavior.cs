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
        public const string Hammer = "dagamos_breaching_hammer";
        public const string Shield = "dagamos_ballistic_shield";
    }

    // Puts one of each item in your inventory, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given, _givenBreaching;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("dagamos_minigun_given", ref _given);
            dataStore.SyncData("dagamos_breaching_given", ref _givenBreaching);
        }

        // Runs while you are on the campaign map, so your party surely exists by now.
        private void OnMapTick(float dt)
        {
            if (!_given)
            {
                _given = true;
                GiveGun();
            }
            if (!_givenBreaching)
            {
                _givenBreaching = true;
                GiveBreaching();
            }
        }

        // The buttons on the settings page.
        public static void GunFromMenu() => FromMenu(GiveGun);

        public static void BreachingFromMenu() => FromMenu(GiveBreaching);

        private static void FromMenu(Action give)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                Say("Load a campaign first, then press this on the map.", Colors.Yellow);
                return;
            }
            give();
        }

        private static void GiveGun() =>
            Give(Ids.Gun, Ids.Ammo, "A minigun and an ammo drum are in your inventory. Equip both, then hold attack to fire.");

        private static void GiveBreaching() =>
            Give(Ids.Hammer, Ids.Shield, "A breaching hammer and a ballistic shield are in your inventory.");

        private static void Give(string firstId, string secondId, string message)
        {
            try
            {
                var first = MBObjectManager.Instance.GetObject<ItemObject>(firstId);
                var second = MBObjectManager.Instance.GetObject<ItemObject>(secondId);
                if (first == null || second == null)
                {
                    Say("Minigun: its items didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                    return;
                }
                MobileParty.MainParty.ItemRoster.AddToCounts(first, 1);
                MobileParty.MainParty.ItemRoster.AddToCounts(second, 1);
                Say(message, Colors.Green);
            }
            catch (Exception e)
            {
                SubModule.Report("Giving items", e);
            }
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

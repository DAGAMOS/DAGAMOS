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
        public const string Tomahawk = "dagamos_tomahawk";
        public const string Sword = "dagamos_breaching_sword";
        public const string Knife = "dagamos_combat_knife";
        public const string Pistol = "dagamos_pistol";
        public const string Magazines = "dagamos_pistol_ammo";
        public const string Banner = "dagamos_mkiv_banner";
    }

    // Puts one of each item in your inventory, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given, _givenBreaching, _givenSidearms, _givenBanner;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("dagamos_minigun_given", ref _given);
            dataStore.SyncData("dagamos_breaching_given", ref _givenBreaching);
            dataStore.SyncData("dagamos_sidearms_given", ref _givenSidearms);
            dataStore.SyncData("dagamos_banner_given", ref _givenBanner);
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
            if (!_givenSidearms)
            {
                _givenSidearms = true;
                GiveSidearms();
            }
            if (!_givenBanner)
            {
                _givenBanner = true;
                GiveBanner();
            }
        }

        // The buttons on the settings page.
        public static void GunFromMenu() => FromMenu(GiveGun);

        public static void BreachingFromMenu() => FromMenu(GiveBreaching);

        public static void SidearmsFromMenu() => FromMenu(GiveSidearms);

        public static void BannerFromMenu() => FromMenu(GiveBanner);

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
            Give("A minigun and an ammo drum are in your inventory. Equip both, then hold attack to fire.", Ids.Gun, Ids.Ammo);

        private static void GiveBreaching() =>
            Give("A breaching hammer and a ballistic shield are in your inventory.", Ids.Hammer, Ids.Shield);

        private static void GiveSidearms() =>
            Give("Tomahawks, a breaching sword, a combat knife, a pistol and magazines are in your inventory.",
                Ids.Tomahawk, Ids.Sword, Ids.Knife, Ids.Pistol, Ids.Magazines);

        private static void GiveBanner() =>
            Give("The MK-IV standard is in your inventory. Put it in the banner slot of whoever leads a formation.", Ids.Banner);

        private static void Give(string message, params string[] ids)
        {
            try
            {
                ItemObject[] items = Array.ConvertAll(ids, id => MBObjectManager.Instance.GetObject<ItemObject>(id));
                if (Array.IndexOf(items, null) >= 0)
                {
                    Say("Minigun: its items didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                    return;
                }
                foreach (ItemObject item in items)
                {
                    MobileParty.MainParty.ItemRoster.AddToCounts(item, 1);
                }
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

using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace MKVArsenal
{
    // Puts one of everything in your inventory, once per campaign. The settings page has buttons for more.
    public class GiveBehavior : CampaignBehaviorBase
    {
        // Things that belong together are handed out together.
        private class Kit
        {
            public string Message;
            public string[] Items;
        }

        private static readonly Kit
            Gun = new Kit
            {
                Message = "A minigun and an ammo drum are in your inventory. Equip both, then hold attack to fire.",
                Items = new[] { Weapons.Ids.Gun, Weapons.Ids.Ammo },
            },
            Breaching = new Kit
            {
                Message = "A breaching hammer and a ballistic shield are in your inventory.",
                Items = new[] { Weapons.Ids.Hammer, Weapons.Ids.Shield },
            },
            Sidearms = new Kit
            {
                Message = "Tomahawks, a breaching sword, a combat knife, a pistol and magazines are in your inventory.",
                Items = new[] { Weapons.Ids.Tomahawk, Weapons.Ids.Sword, Weapons.Ids.Knife, Weapons.Ids.Pistol, Weapons.Ids.Magazines },
            },
            Juggernaut = new Kit
            {
                Message = "The juggernaut armor is in your inventory. Put on all five pieces.",
                Items = Armor.Suit.Ids,
            },
            Banner = new Kit
            {
                Message = "The MK-IV standard is in your inventory. Put it in the banner slot of whoever leads a formation.",
                Items = new[] { Weapons.Ids.Banner },
            },
            QuadBike = new Kit
            {
                Message = "A quad bike and its armor kit are in your inventory. Put them in your horse and horse armor slots.",
                Items = new[] { Quad.Ids.Quad, Quad.Ids.Armor },
            };

        private bool _given, _givenBanner; // apart, because the banner came later (v1.1.0)

        // The game files a behavior's saved data under this name, so it must be one that no other mod uses.
        public GiveBehavior() : base("MKVArsenal.GiveBehavior")
        {
        }

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("dagamos_mkvarsenal_given", ref _given);
            dataStore.SyncData("dagamos_mkvarsenal_banner_given", ref _givenBanner);
        }

        // Runs while you are on the campaign map, so your party surely exists by now.
        private void OnMapTick(float dt)
        {
            if (!_given)
            {
                _given = true;
                foreach (Kit kit in new[] { Gun, Breaching, Sidearms, Juggernaut, QuadBike })
                {
                    Give(kit, true);
                }
            }
            if (!_givenBanner)
            {
                _givenBanner = true;
                Give(Banner, true);
            }
        }

        // The buttons on the settings page.
        public static void GunFromMenu() => FromMenu(Gun);
        public static void BreachingFromMenu() => FromMenu(Breaching);
        public static void SidearmsFromMenu() => FromMenu(Sidearms);
        public static void BannerFromMenu() => FromMenu(Banner);
        public static void JuggernautFromMenu() => FromMenu(Juggernaut);
        public static void QuadBikeFromMenu() => FromMenu(QuadBike);

        private static void FromMenu(Kit kit)
        {
            if (Campaign.Current == null || MobileParty.MainParty == null)
            {
                Say("Load a campaign first, then press this on the map.", Colors.Yellow);
                return;
            }
            Give(kit, false);
        }

        private static void Give(Kit kit, bool onlyMissing)
        {
            try
            {
                ItemObject[] items = Array.ConvertAll(kit.Items, id => MBObjectManager.Instance.GetObject<ItemObject>(id));
                if (Array.IndexOf(items, null) >= 0)
                {
                    Say("MK-V Arsenal: some items didn't load. Check that the mod is ticked in the launcher.", Colors.Red);
                    return;
                }
                bool any = false;
                foreach (ItemObject item in items)
                {
                    if (!onlyMissing || !PartyHas(item))
                    {
                        MobileParty.MainParty.ItemRoster.AddToCounts(item, 1);
                        any = true;
                    }
                }
                if (any)
                {
                    Say(kit.Message, Colors.Green);
                }
            }
            catch (Exception e)
            {
                SubModule.Report("Giving items", e);
            }
        }

        // True if it is in the inventory or worn by you or a companion. That is the case in a campaign
        // that used the separate Minigun, Juggernaut Armor and Quad Bike mods before this one.
        private static bool PartyHas(ItemObject item)
        {
            if (MobileParty.MainParty.ItemRoster.GetItemNumber(item) > 0)
            {
                return true;
            }
            foreach (var member in MobileParty.MainParty.MemberRoster.GetTroopRoster())
            {
                Hero hero = member.Character?.HeroObject;
                if (hero != null && (Wears(hero.BattleEquipment, item) || Wears(hero.CivilianEquipment, item)))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Wears(Equipment equipment, ItemObject item)
        {
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
            {
                if (equipment?[slot].Item == item)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

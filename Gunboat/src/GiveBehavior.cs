using System;
using System.Linq;
using NavalDLC.Storyline;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;

namespace Gunboat
{
    // Puts one gunboat in your fleet, once per campaign.
    public class GiveBehavior : CampaignBehaviorBase
    {
        private bool _given;

        public override void RegisterEvents() => CampaignEvents.TickEvent.AddNonSerializedListener(this, OnMapTick);

        // Remembers in your save file that you already got it.
        public override void SyncData(IDataStore dataStore) => dataStore.SyncData("dagamos_gunboat_given", ref _given);

        // Runs while you are on the campaign map, so your party surely exists by now.
        private void OnMapTick(float dt)
        {
            if (!_given && Possible(out _))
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
            }
            else if (!Possible(out string why))
            {
                Say(why, Colors.Yellow);
            }
            else
            {
                Give();
            }
        }

        private static bool Possible(out string why)
        {
            MobileParty party = MobileParty.MainParty;
            why = null;
            if (party == null || !party.IsActive || Hero.MainHero.IsPrisoner || party.MapEvent != null)
            {
                why = "You can't get a gunboat right now. Try again when you travel freely.";
            }
            else if (NavalStorylineData.IsNavalStoryLineActive())
            {
                why = "The War Sails story decides which ships you have right now. Try again after this part of it.";
            }
            return why == null;
        }

        private static void Give() => SubModule.Try("Giving the gunboat", () =>
        {
            ShipHull hull = MBObjectManager.Instance.GetObject<ShipHull>(Ids.Ship);
            if (hull == null)
            {
                Say("Gunboat: the ship didn't load. Check that War Sails and this mod are ticked in the launcher.", Colors.Red);
                return;
            }
            MobileParty party = MobileParty.MainParty;
            ChangeShipOwnerAction.ApplyByProduction(PartyBase.MainParty, new Ship(hull));
            string where = "It is with your fleet.";
            if (!party.IsCurrentlyAtSea && !party.Anchor.IsValid)
            {
                // Your first ship, so it needs a place to wait for you: the nearest friendly port.
                Settlement port = NearestPort(party);
                if (port != null)
                {
                    party.Anchor.Settlement = port;
                    where = "It waits for you in the port of " + port.Name + ".";
                }
            }
            party.SetNavalVisualAsDirty();
            Say("You have a gunboat. " + where, Colors.Green);
        });

        private static Settlement NearestPort(MobileParty party)
        {
            var ports = Town.AllTowns.Where(town => town.Settlement.HasPort).ToList();
            var friendly = ports.Where(town => !party.MapFaction.IsAtWarWith(town.MapFaction)).ToList();
            return (friendly.Count > 0 ? friendly : ports).OrderBy(town => town.Settlement.PortPosition.Distance(party.Position)).FirstOrDefault()?.Settlement;
        }

        private static void Say(string text, Color color) => InformationManager.DisplayMessage(new InformationMessage(text, color));
    }
}

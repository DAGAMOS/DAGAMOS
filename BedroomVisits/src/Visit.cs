using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Localization;

namespace BedroomVisits
{
    // Who can be visited, and when.
    internal static class Rules
    {
        // Null if the player can visit someone now, otherwise the reason shown on the menu option.
        public static string WhyNotNow()
        {
            var s = Settings.Current;
            float hour = CampaignTime.Now.CurrentHourInDay;
            if (hour < s.StartHour && hour >= s.EndHour)
                return "You can only visit someone in their bedroom at night or early in the morning, between "
                     + s.StartHour + ":00 and " + s.EndHour + ":00.";
            if (Campaign.Current.IsMainHeroDisguised)
                return "You can't visit anyone while you are in disguise.";
            if (FactionManager.IsAtWarAgainstFaction(Settlement.CurrentSettlement.MapFaction, Hero.MainHero.MapFaction))
                return "You are at war with the owner of this settlement.";
            return null;
        }

        // Adult characters who are staying in this settlement: nobles, notables, wanderers and party leaders.
        public static List<Hero> Hosts(Settlement settlement) =>
            settlement.HeroesWithoutParty
                .Concat(settlement.Parties.Where(p => p.LeaderHero != null).Select(p => p.LeaderHero))
                .Distinct()
                .Where(h => h != Hero.MainHero && h.IsActive && !h.IsPrisoner
                            && h.PartyBelongedTo != MobileParty.MainParty
                            && h.Age >= 18f && h.CharacterObject.Age >= 18f)
                .OrderByDescending(h => h.GetRelationWithPlayer())
                .ToList();

        public static bool Welcomes(Hero host) => host.GetRelationWithPlayer() >= Settings.Current.MinRelation;
    }

    // The visit going on right now. AI Influence may ask about it from another thread, so nothing here changes.
    internal sealed class Visit
    {
        public static volatile Visit Current;

        public readonly Hero Host;
        public readonly string HostId;
        public readonly Bedroom Room;
        public readonly string Place;
        public readonly string TimeOfDay;
        public readonly Location Location;

        private Visit(Hero host, Settlement settlement, Bedroom room)
        {
            Host = host;
            HostId = host.StringId;
            Room = room;
            Place = (settlement.IsVillage ? "the village of " : settlement.IsCastle ? "the castle " : "the town of ") + settlement.Name;
            float hour = CampaignTime.Now.CurrentHourInDay;
            TimeOfDay = hour >= 4f && hour < 12f ? "early in the morning" : hour >= 4f ? "late in the evening" : "in the middle of the night";

            // A place of its own: it has no passages and belongs to no settlement's list of locations,
            // so nobody else can be in it and the host keeps their usual spot for later.
            var name = new TextObject("{=!}" + host.Name + "'s bedroom");
            Location = new Location("bedroom_visits_room", name, name, 0, true, false,
                "CanNever", "CanNever", "CanNever", "CanNever",
                new[] { room.Scene, room.Scene, room.Scene, room.Scene }, new LocationComplex());
        }

        public static void Start(Hero host)
        {
            var settlement = Settlement.CurrentSettlement;
            if (settlement == null || PlayerEncounter.LocationEncounter == null) return;
            // Time can have passed or things changed while the list was open.
            if (Rules.WhyNotNow() != null || !Rules.Hosts(settlement).Contains(host) || !Rules.Welcomes(host)) return;

            var room = Bedrooms.For(settlement);
            if (room == null)
            {
                Log.Show("Bedroom Visits: the bedroom maps are missing from Modules\\BedroomVisits\\SceneObj.");
                return;
            }

            // We don't come from, or go to, any other location.
            Campaign.Current.GameMenuManager.NextLocation = null;
            Campaign.Current.GameMenuManager.PreviousLocation = null;

            Current = new Visit(host, settlement, room);
            if (!Log.Guard("opening the bedroom", () => CampaignMission.OpenIndoorMission(room.Scene, room.Level, Current.Location, null)))
                Current = null;
        }
    }
}

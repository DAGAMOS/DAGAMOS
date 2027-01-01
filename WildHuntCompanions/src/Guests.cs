using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WildHuntCompanions
{
    // Who can come along on a hunt.
    internal static class Guests
    {
        // How far away (map distance) someone outside your party may be when the hunt starts.
        private const float NearDistance = 15f;

        public static Hero Find(string id) =>
            string.IsNullOrEmpty(id) || id == "main_hero" ? null : Hero.Find(id);

        public static bool InPlayerParty(Hero hero) =>
            hero.PartyBelongedTo != null && hero.PartyBelongedTo == MobileParty.MainParty && !hero.IsPrisoner;

        // null when the hero can hunt with the player, otherwise the reason in plain English (the AI reads it).
        public static string WhyNot(Hero hero)
        {
            if (hero == null || hero == Hero.MainHero || !hero.IsAlive) return "you are not available";
            if (hero.IsChild || hero.Age < 18f) return "you are too young";
            if (hero.IsPrisoner) return "you are a prisoner";
            if (hero.IsWounded) return "you are wounded";
            if (Hero.MainHero.IsPrisoner) return "the player is a prisoner";
            if (InPlayerParty(hero)) return Gear(hero);
            if (hero.MapFaction != null && Hero.MainHero.MapFaction != null
                && hero.MapFaction.IsAtWarWith(Hero.MainHero.MapFaction)) return "your realms are at war";
            var party = hero.PartyBelongedTo;
            if (party != null && (party.Army != null || party.MapEvent != null || party.BesiegedSettlement != null))
                return "your duties in the war keep you";
            if (hero.CurrentSettlement != null && hero.CurrentSettlement.IsUnderSiege) return "the place is under siege";
            return Gear(hero);
        }

        private static string Gear(Hero hero) =>
            Settings.Current.LendGear || (GuestGear.HasMount(hero.BattleEquipment) && GuestGear.HasRangedWeapon(hero.BattleEquipment))
                ? null : "you have no horse or no bow for it";

        public static bool IsNear(Hero hero)
        {
            if (InPlayerParty(hero)) return true;
            CampaignVec2 here = MobileParty.MainParty.Position;
            return here.Distance(hero.GetCampaignPosition()) <= NearDistance;
        }

        // Picks who proposes a hunt: people near the player, good hunters more often.
        public static List<Hero> Proposers()
        {
            var list = new List<(Hero Hero, float Weight)>();
            foreach (Hero hero in Hero.AllAliveHeroes)
            {
                if (!hero.IsLord && !hero.IsWanderer && !hero.IsNotable) continue;
                if (WhyNot(hero) != null || !IsNear(hero)) continue;
                bool close = InPlayerParty(hero) || hero.Clan == Clan.PlayerClan || hero.Spouse == Hero.MainHero;
                if (!close && hero.GetRelationWithPlayer() < Settings.Current.MinRelation) continue;
                float skill = Math.Max(GuestGear.RangedSkill(hero), hero.GetSkillValue(DefaultSkills.Riding));
                list.Add((hero, (20f + skill) * (close ? 2f : 1f) * (0.2f + MBRandom.RandomFloat)));
            }
            return list.OrderByDescending(x => x.Weight).Select(x => x.Hero).Take(3).ToList();
        }
    }
}

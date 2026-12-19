using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace GiantsOfCalradia
{
    // Same wrapping idea as GiantDamageModel, for hero health in the campaign.
    // A giant hero's maximum health gets the "Extra health" bonus from Mod Options.
    // The character screen's health tooltip shows it as "Giant blood".
    public class GiantStatsModel : CharacterStatsModel
    {
        private static readonly TextObject BonusName = new TextObject("{=giants_health}Giant blood");

        public override int MaxCharacterTier => BaseModel.MaxCharacterTier;

        public override ExplainedNumber MaxHitpoints(CharacterObject character, bool includeDescriptions = false)
        {
            ExplainedNumber hitpoints = BaseModel.MaxHitpoints(character, includeDescriptions);
            if (GiantRace.IsGiant(character))
                hitpoints.AddFactor(Settings.Current.HealthBonusPercent / 100f, BonusName);
            return hitpoints;
        }

        public override int GetTier(CharacterObject character) => BaseModel.GetTier(character);

        public override int WoundedHitPointLimit(Hero hero) => BaseModel.WoundedHitPointLimit(hero);
    }
}

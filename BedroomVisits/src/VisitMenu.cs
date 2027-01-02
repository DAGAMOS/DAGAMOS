using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace BedroomVisits
{
    // Adds "Visit someone in their bedroom" to the town, castle and village menus.
    internal sealed class VisitMenu : CampaignBehaviorBase
    {
        public override void RegisterEvents() =>
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddOptions);

        public override void SyncData(IDataStore dataStore) { } // nothing to save

        private static void AddOptions(CampaignGameStarter starter)
        {
            foreach (string menu in new[] { "town", "castle", "village" })
                starter.AddGameMenuOption(menu, "bedroom_visits_" + menu, "{=!}Visit someone in their bedroom",
                    Condition, _ => ChooseHost(), false, 2);
        }

        private static bool Condition(MenuCallbackArgs args)
        {
            if (Settlement.CurrentSettlement == null) return false;
            args.optionLeaveType = GameMenuOption.LeaveType.Mission;
            string problem = Rules.WhyNotNow()
                ?? (Rules.Hosts(Settlement.CurrentSettlement).Count == 0 ? "Nobody you could visit is staying here." : null);
            if (problem != null)
            {
                args.IsEnabled = false;
                args.Tooltip = Text(problem);
            }
            return true;
        }

        private static void ChooseHost()
        {
            var choices = new List<InquiryElement>();
            foreach (var hero in Rules.Hosts(Settlement.CurrentSettlement))
            {
                int relation = (int)hero.GetRelationWithPlayer();
                bool welcome = Rules.Welcomes(hero);
                string hint = "Relation: " + relation + (welcome ? "" : " (at least " + Settings.Current.MinRelation + " needed)");
                choices.Add(new InquiryElement(hero, hero.Name.ToString(),
                    new CharacterImageIdentifier(CharacterCode.CreateFrom(hero.CharacterObject)), welcome, hint));
            }
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                "Visit a bedroom", "Who do you want to visit? Characters whose relation with you is too low won't let you in.",
                choices, true, 1, 1, "Visit", "Cancel",
                picked => { if (picked?.FirstOrDefault()?.Identifier is Hero host) Visit.Start(host); },
                null));
        }

        private static TextObject Text(string plain) => new TextObject("{=!}" + plain);
    }
}

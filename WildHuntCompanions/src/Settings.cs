using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace WildHuntCompanions
{
    // The mod's page in Mod Options (MCM). Each property becomes a control there.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "WildHuntCompanions_v1";
        public override string DisplayName => "Wild Hunt Companions";
        public override string FolderName => "WildHuntCompanions";
        public override string FormatType => "json2";

        // MCM's saved settings, or the defaults if MCM isn't ready.
        public static Settings Current => Instance ?? Defaults;
        private static readonly Settings Defaults = new Settings();

        private const string Talk = "Conversations";

        [SettingPropertyBool("Characters can join hunts", Order = 0, RequireRestart = false,
            HintText = "Characters you talk to through AI Influence can agree to hunt with you.")]
        [SettingPropertyGroup(Talk, GroupOrder = 0)]
        public bool InvitesEnabled { get; set; } = true;

        [SettingPropertyBool("Ask me when the answer is unclear", Order = 1, RequireRestart = false,
            HintText = "If you talked about hunting but the AI didn't clearly accept or refuse, ask you what was agreed.")]
        [SettingPropertyGroup(Talk)]
        public bool AskWhenUnclear { get; set; } = true;

        private const string Propose = "Characters propose hunts";

        [SettingPropertyBool("Characters propose hunts themselves", Order = 0, RequireRestart = false,
            HintText = "Now and then a companion, family member or friendly noble seeks you out to suggest a hunt.")]
        [SettingPropertyGroup(Propose, GroupOrder = 1)]
        public bool ProposalsEnabled { get; set; } = true;

        [SettingPropertyInteger("Days between proposals", 1, 60, Order = 1, RequireRestart = false,
            HintText = "Average number of campaign days between two proposals.")]
        [SettingPropertyGroup(Propose)]
        public int ProposalDays { get; set; } = 12;

        [SettingPropertyInteger("Minimum relation for outsiders", -20, 100, Order = 2, RequireRestart = false,
            HintText = "Nobles and notables outside your party only propose a hunt at this relation or higher.")]
        [SettingPropertyGroup(Propose)]
        public int MinRelation { get; set; } = 10;

        private const string Hunt = "The hunt";

        [SettingPropertyInteger("Seconds the guest waits before shooting", 0, 120, Order = 0, RequireRestart = false,
            HintText = "Gives you the first shot. The guest starts earlier if you shoot first.")]
        [SettingPropertyGroup(Hunt, GroupOrder = 2)]
        public int GuestWait { get; set; } = 20;

        [SettingPropertyBool("Lend horse and bow to guests without them", Order = 1, RequireRestart = false,
            HintText = "Only for the hunt. Their own equipment doesn't change. Off: such guests can't come.")]
        [SettingPropertyGroup(Hunt)]
        public bool LendGear { get; set; } = true;
    }
}

using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace BedroomVisits
{
    // The mod's page in Mod Options (MCM). Each property becomes a control there.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "BedroomVisits_v1";
        public override string DisplayName => "Bedroom Visits";
        public override string FolderName => "BedroomVisits";
        public override string FormatType => "json2";

        // MCM's saved settings, or the defaults if MCM isn't ready.
        public static Settings Current => Instance ?? Defaults;
        private static readonly Settings Defaults = new Settings();

        private const string Rules = "When you can visit";

        [SettingPropertyInteger("Visits start at (hour)", 18, 23, Order = 0, RequireRestart = false,
            HintText = "From this hour of the evening you can visit someone in their bedroom.")]
        [SettingPropertyGroup(Rules)]
        public int StartHour { get; set; } = 21;

        [SettingPropertyInteger("Visits end at (hour)", 4, 10, Order = 1, RequireRestart = false,
            HintText = "From this hour of the morning visits are over until the next evening.")]
        [SettingPropertyGroup(Rules)]
        public int EndHour { get; set; } = 7;

        [SettingPropertyInteger("Minimum relation", -100, 100, Order = 2, RequireRestart = false,
            HintText = "Characters with a lower relation with you won't let you into their bedroom.")]
        [SettingPropertyGroup(Rules)]
        public int MinRelation { get; set; } = 10;
    }
}

using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace GiantsOfCalradia
{
    // Our page in Options > Mod Options. MCM draws a slider or checkbox for each property
    // below and saves your choices to a file, so they stay between game sessions.
    // Anywhere in the code, Settings.Instance gives the current values.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "GiantsOfCalradia_v1";
        public override string DisplayName => "Giants of Calradia";
        public override string FolderName => "GiantsOfCalradia";
        public override string FormatType => "json";

        // Settings.Instance is empty if MCM failed to load; then we use the defaults below.
        private static readonly Settings Defaults = new Settings();
        internal static Settings Current => Instance ?? Defaults;

        // ---- Body ----------------------------------------------------------------

        [SettingPropertyInteger("Extra health", 0, 300, "0'%'", Order = 0, RequireRestart = false,
            HintText = "How much more health a giant hero has than a human with the same perks. 50% means 150 instead of 100.")]
        [SettingPropertyGroup("Body", GroupOrder = 0)]
        public int HealthBonusPercent { get; set; } = 50;

        [SettingPropertyInteger("Extra melee damage", 0, 200, "0'%'", Order = 1, RequireRestart = false,
            HintText = "How much harder a giant hits with melee weapons, fists and kicks. Arrows and throwing weapons are unchanged.")]
        [SettingPropertyGroup("Body", GroupOrder = 0)]
        public int MeleeDamageBonusPercent { get; set; } = 25;

        [SettingPropertyBool("Can't be knocked down", Order = 2, RequireRestart = false,
            HintText = "Giants stay on their feet when a blow would knock a human down.")]
        [SettingPropertyGroup("Body", GroupOrder = 0)]
        public bool ResistKnockdown { get; set; } = true;

        [SettingPropertyBool("Can't be knocked back", Order = 3, RequireRestart = false,
            HintText = "Giants are not pushed back by heavy blows.")]
        [SettingPropertyGroup("Body", GroupOrder = 0)]
        public bool ResistKnockback { get; set; } = true;

        // ---- Family --------------------------------------------------------------

        [SettingPropertyBool("Children of a giant are giants", Order = 0, RequireRestart = false,
            HintText = "When on, a baby is born a giant if its mother or father is a giant. When off, children are always human.")]
        [SettingPropertyGroup("Family", GroupOrder = 1)]
        public bool ChildrenInheritGiantBlood { get; set; } = true;
    }
}

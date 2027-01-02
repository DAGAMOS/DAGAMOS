using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace JuggernautArmor
{
    // Our page in Options > Mod Options.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        private static readonly Settings Defaults = new Settings();
        public static Settings Current => Instance ?? Defaults;

        public override string Id => "JuggernautArmor_v1";
        public override string DisplayName => "Juggernaut Armor";
        public override string FolderName => "JuggernautArmor";
        public override string FormatType => "json";

        [SettingPropertyButton("Get the juggernaut armor", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds all five pieces to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Juggernaut Armor", GroupOrder = 0)]
        public Action GiveButton { get; set; } = GiveBehavior.GiveFromMenu;

        [SettingPropertyInteger("Damage blocked", 0, 100, "0'%'", Order = 1, RequireRestart = false,
            HintText = "How much of the damage that gets through the armor is removed with all five pieces on. Each piece gives a fifth of it. 100% means nothing hurts you.")]
        [SettingPropertyGroup("Juggernaut Armor", GroupOrder = 0)]
        public int DamageBlockedPercent { get; set; } = 75;

        [SettingPropertyBool("Unstoppable", Order = 2, RequireRestart = false,
            HintText = "With all five pieces on, hits don't interrupt you, push you back or knock you down.")]
        [SettingPropertyGroup("Juggernaut Armor", GroupOrder = 0)]
        public bool Unstoppable { get; set; } = true;
    }
}

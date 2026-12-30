using System.Collections.Generic;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;

namespace ArmorMenu
{
    // Our page in Options > Mod Options. MCM draws a control for each [SettingProperty...] and saves your choices.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "ArmorMenu_v1";
        public override string DisplayName => "Armor Menu";
        public override string FolderName => "ArmorMenu";
        public override string FormatType => "json";

        [SettingPropertyDropdown("Menu key", Order = 0, RequireRestart = false,
            HintText = "Press this key in a scene to open or close the armor menu.")]
        [SettingPropertyGroup("General")]
        public Dropdown<string> MenuKey { get; set; } = new Dropdown<string>(KeyNames, KeyNames.IndexOf("U"));

        [SettingPropertyBool("Allow in battles", Order = 1, RequireRestart = false,
            HintText = "When off, the menu only opens in towns, villages, castles and other peaceful scenes.")]
        [SettingPropertyGroup("General")]
        public bool AllowInBattles { get; set; } = true;

        [SettingPropertyInteger("People within", 3, 50, "0 m", Order = 2, RequireRestart = false,
            HintText = "How close someone must be to show up in the menu.")]
        [SettingPropertyGroup("General")]
        public int NearbyDistance { get; set; } = 15;

        // Names match the game's own key names (InputKey).
        private static readonly List<string> KeyNames = new List<string>
        {
            "B", "C", "G", "H", "J", "K", "L", "M", "N", "O", "P", "T", "U", "V", "X", "Y", "Z",
            "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
            "Insert", "Home", "PageUp", "Delete", "End", "PageDown", "CapsLock",
        };
    }
}

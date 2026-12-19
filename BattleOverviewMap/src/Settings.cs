using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using System.Collections.Generic;

namespace BattleOverviewMap
{
    // This class *is* our page in the Mod Configuration Menu (Options > Mod Options).
    // MCM reads the [SettingProperty...] tags and draws a slider, checkbox or dropdown for each one,
    // and saves your choices so they stay between game sessions.
    // Anywhere in our code, Settings.Instance gives us the current values.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "BattleOverviewMap_v2";
        public override string DisplayName => "Battle Overview Map";
        public override string FolderName => "BattleOverviewMap";
        public override string FormatType => "json";

        // ---------- General ----------

        [SettingPropertyBool("Enabled", Order = 0, RequireRestart = false,
            HintText = "Turn the battle map on or off without uninstalling the mod.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public bool Enabled { get; set; } = true;

        [SettingPropertyDropdown("Show / hide key", Order = 1, RequireRestart = false,
            HintText = "Press this key during a battle to show or hide the map.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public Dropdown<string> ToggleKey { get; set; } = new Dropdown<string>(KeyNames, KeyNames.IndexOf("B"));

        [SettingPropertyDropdown("Big map key", Order = 2, RequireRestart = false,
            HintText = "Press this key to open a big map in the middle of the screen. Press again to go back.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public Dropdown<string> BigMapKey { get; set; } = new Dropdown<string>(KeyNames, KeyNames.IndexOf("N"));

        [SettingPropertyBool("Show while holding Alt", Order = 2, RequireRestart = false,
            HintText = "While you hold Left Alt, the map is shown even if you hid it.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public bool ShowWhileAlt { get; set; } = true;

        [SettingPropertyBool("Shown when a battle starts", Order = 3, RequireRestart = false,
            HintText = "When on, the map is already open when a battle begins.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public bool ShowOnStart { get; set; } = true;

        [SettingPropertyBool("Also in towns, villages and castles", Order = 4, RequireRestart = false,
            HintText = "When on, the map also works when you walk around settlements, hideouts and arenas, not only in battles.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public bool ShowOutsideBattles { get; set; } = true;

        // ---------- Look ----------

        [SettingPropertyInteger("Map size", 150, 900, "0 px", Order = 0, RequireRestart = false,
            HintText = "Width and height of the map on screen.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public int MapSize { get; set; } = 300;

        [SettingPropertyDropdown("Screen corner", Order = 1, RequireRestart = false,
            HintText = "Which corner of the screen the map sits in.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public Dropdown<string> Corner { get; set; } = new Dropdown<string>(CornerNames, 0);

        [SettingPropertyDropdown("Map shape", Order = 2, RequireRestart = false,
            HintText = "Square with a frame, a circle, or a circle or square that fades out softly at the edges.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public Dropdown<string> MapShape { get; set; } = new Dropdown<string>(ShapeNames, 0);

        [SettingPropertyFloatingInteger("Opacity", 0.2f, 1f, "0%", Order = 3, RequireRestart = false,
            HintText = "How see-through the map is. 100% is fully solid.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public float Opacity { get; set; } = 0.5f;

        [SettingPropertyFloatingInteger("Soldier dot size", 2f, 12f, "0.0", Order = 4, RequireRestart = false,
            HintText = "Size of each soldier's dot on the map.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public float DotSize { get; set; } = 4f;

        [SettingPropertyBool("Show terrain heights", Order = 5, RequireRestart = false,
            HintText = "Color the ground by height (green low, brown and white high) with hill shading. Off = plain dark background.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public bool ShowTerrain { get; set; } = true;

        [SettingPropertyBool("Show buildings, walls and trees", Order = 6, RequireRestart = false,
            HintText = "Draw houses, walls, rocks and fences in grey and trees as dark green circles. Takes effect from the next battle.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public bool ShowObjects { get; set; } = true;

        [SettingPropertyBool("Darken outside the battle border", Order = 7, RequireRestart = false,
            HintText = "Darken the ground outside the battle's border. Takes effect from the next battle.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public bool DarkenOutside { get; set; } = true;

        [SettingPropertyBool("Follow me (zoomed in)", Order = 8, RequireRestart = false,
            HintText = "When on, the small map stays centered on you and shows only the area around you, bigger. The big map key still shows the whole battle.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public bool FollowPlayer { get; set; } = false;

        [SettingPropertyInteger("Zoomed-in view distance", 30, 400, "0 m", Order = 9, RequireRestart = false,
            HintText = "With 'Follow me' on: how many meters the map shows from you to its edge. Smaller = more zoomed in.")]
        [SettingPropertyGroup("Look", GroupOrder = 1)]
        public int FollowRadius { get; set; } = 100;

        // ---------- Colors ----------

        [SettingPropertyBool("Use banner colors", Order = 0, RequireRestart = false,
            HintText = "Color each side by its banner color instead of blue (you) / green (allies) / red (enemies).")]
        [SettingPropertyGroup("Colors", GroupOrder = 2)]
        public bool UseBannerColors { get; set; } = false;

        // The keys you can choose from. The names match the game's own key names (TaleWorlds InputKey).
        // We leave out keys the game already uses for movement and fighting, like W, A, S, D, Space, E, Q.
        // M is also left in the list, but note your Movement Speed Settings mod uses M for super sprint.
        private static readonly List<string> KeyNames = new List<string>
        {
            "B", "C", "G", "H", "J", "K", "L", "M", "N", "O", "P", "T", "U", "V", "X", "Y", "Z",
            "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
            "Insert", "Home", "PageUp", "Delete", "End", "PageDown", "CapsLock",
        };

        // Order matters: BattleMapWidget reads the corner by its position in this list.
        // Order matters: BattleMapWidget reads the shape by its position in this list.
        internal static readonly List<string> ShapeNames = new List<string>
        {
            "Square", "Circle", "Faded circle", "Faded square",
        };

        internal static readonly List<string> CornerNames = new List<string>
        {
            "Top right", "Top left", "Bottom right", "Bottom left",
        };
    }
}

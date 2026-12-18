using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using System.Collections.Generic;

namespace MovementSpeedSettings
{
    // This class *is* our page in the Mod Configuration Menu (Options > Mod Options).
    // MCM reads the [SettingProperty...] tags below and draws a slider or checkbox for each one.
    // It also saves your choices to a file, so they stay between game sessions.
    // Anywhere in our code, Settings.Instance gives us the current values.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        // A unique id for MCM's save file, plus the names shown in the menu.
        public override string Id => "MovementSpeedSettings_v1";
        public override string DisplayName => "Movement Speed Settings";
        public override string FolderName => "MovementSpeedSettings";
        public override string FormatType => "json";

        // A checkbox to turn the whole mod on or off without uninstalling it.
        [SettingPropertyBool("Enabled", Order = 0, RequireRestart = false,
            HintText = "Turn the speed changes on or off.")]
        [SettingPropertyGroup("General", GroupOrder = 0)]
        public bool Enabled { get; set; } = true;

        // Each slider is a multiplier: 1.0 (shown as 100%) is the normal game speed,
        // 1.5 (150%) is half again as fast, 10 (1000%) is ten times as fast.
        [SettingPropertyFloatingInteger("Running speed", 0.25f, 10f, "0%", Order = 1, RequireRestart = false,
            HintText = "Your speed when moving normally (running). 100% is the game's normal speed.")]
        [SettingPropertyGroup("Your character", GroupOrder = 1)]
        public float RunSpeed { get; set; } = 1f;

        [SettingPropertyFloatingInteger("Crouching speed", 0.25f, 10f, "0%", Order = 2, RequireRestart = false,
            HintText = "Your speed while crouching. 100% is the game's normal speed.")]
        [SettingPropertyGroup("Your character", GroupOrder = 1)]
        public float CrouchSpeed { get; set; } = 1f;

        // Horses. These change the horse's own top speed (the game's "MountSpeed").
        [SettingPropertyFloatingInteger("Your horse's speed", 0.25f, 10f, "0%", Order = 0, RequireRestart = false,
            HintText = "Top speed of the horse you're riding. 100% is the game's normal speed.")]
        [SettingPropertyGroup("Horses", GroupOrder = 3)]
        public float PlayerHorseSpeed { get; set; } = 1f;

        [SettingPropertyBool("Super sprint on horseback", Order = 1, RequireRestart = false,
            HintText = "When on, super sprint also speeds up your horse, using the super sprint speed.")]
        [SettingPropertyGroup("Horses", GroupOrder = 3)]
        public bool SprintOnHorse { get; set; } = true;

        [SettingPropertyFloatingInteger("NPC horse speed", 0.25f, 10f, "0%", Order = 2, RequireRestart = false,
            HintText = "Top speed of horses ridden by everyone else. 100% is the game's normal speed.")]
        [SettingPropertyGroup("Horses", GroupOrder = 3)]
        public float NpcHorseSpeed { get; set; } = 1f;

        // Everyone who isn't you: companions, soldiers, enemies, townspeople.
        [SettingPropertyFloatingInteger("NPC speed", 0.25f, 10f, "0%", Order = 0, RequireRestart = false,
            HintText = "On-foot speed of every other character (allies, enemies, townspeople). 100% is the game's normal speed.")]
        [SettingPropertyGroup("NPCs", GroupOrder = 4)]
        public float NpcSpeed { get; set; } = 1f;

        // Super sprint: press the chosen key once to turn it on, again to turn it off.
        // While it's on, this speed replaces the running speed (crouching keeps its own speed).
        [SettingPropertyFloatingInteger("Super sprint speed", 1f, 10f, "0%", Order = 0, RequireRestart = false,
            HintText = "Your speed while super sprint is on. 100% is the game's normal speed.")]
        [SettingPropertyGroup("Super sprint", GroupOrder = 2)]
        public float SprintSpeed { get; set; } = 3f;

        // A dropdown of keys to pick from. The number at the end (KeyNames.IndexOf...) picks the default.
        [SettingPropertyDropdown("Super sprint toggle key", Order = 1, RequireRestart = false,
            HintText = "Press this key in a scene to turn super sprint on or off.")]
        [SettingPropertyGroup("Super sprint", GroupOrder = 2)]
        public Dropdown<string> SprintKey { get; set; } = new Dropdown<string>(KeyNames, KeyNames.IndexOf("M"));

        // The keys you can choose from. The names match the game's own key names (TaleWorlds InputKey).
        // We leave out keys the game already uses for movement and fighting, like W, A, S, D, Space, E, Q.
        private static readonly List<string> KeyNames = new List<string>
        {
            "B", "C", "G", "H", "J", "K", "L", "M", "N", "O", "P", "T", "U", "V", "X", "Y", "Z",
            "D1", "D2", "D3", "D4", "D5", "D6", "D7", "D8", "D9", "D0",
            "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
            "CapsLock", "Tab", "LeftAlt", "LeftControl", "RightControl", "RightShift",
            "Insert", "Delete", "Home", "End", "PageUp", "PageDown",
            "Numpad0", "Numpad1", "Numpad2", "Numpad3", "Numpad4", "Numpad5", "Numpad6", "Numpad7", "Numpad8", "Numpad9",
            "MiddleMouseButton", "X1MouseButton", "X2MouseButton",
        };
    }
}

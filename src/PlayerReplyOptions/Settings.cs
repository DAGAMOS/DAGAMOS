// Settings.cs: the mod's page in MCM (Mod Options in the main/escape menu).
// Each property with a [SettingProperty...] attribute becomes a control in MCM, and MCM
// saves your choices to a file for you. The rest of the mod reads them through Settings.Current.

using System;
using System.Collections.Generic;
using System.Linq;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.InputSystem;

namespace PlayerReplyOptions
{
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "PlayerReplyOptions_v1";
        public override string DisplayName => "Player Reply Options";
        public override string FolderName => "PlayerReplyOptions";
        public override string FormatType => "json2";

        // ===== Generation =====
        private const string Gen = "Generation";

        [SettingPropertyBool("Show panel when an NPC speaks to you", Order = 0, RequireRestart = false,
            HintText = "Open the panel automatically after each NPC line. Off: use the hotkeys only.")]
        [SettingPropertyGroup(Gen, GroupOrder = 0)]
        public bool AutoShowPanel { get; set; } = true;

        [SettingPropertyBool("Generate replies automatically", Order = 1, RequireRestart = false,
            HintText = "Ask Player2 for replies right away instead of waiting for the Generate button. Uses more requests.")]
        [SettingPropertyGroup(Gen)]
        public bool AutoGenerate { get; set; } = false;

        [SettingPropertyInteger("Number of options", 4, 8, Order = 2, RequireRestart = false,
            HintText = "How many replies to ask for each time.")]
        [SettingPropertyGroup(Gen)]
        public int OptionCount { get; set; } = 4;

        [SettingPropertyInteger("Max words per reply", 20, 120, Order = 3, RequireRestart = false,
            HintText = "Upper limit for each reply. Replies are always a single paragraph.")]
        [SettingPropertyGroup(Gen)]
        public int MaxWords { get; set; } = 60;

        [SettingPropertyBool("Use *actions*", Order = 4, RequireRestart = false,
            HintText = "Allow gestures in asterisks before the speech, like *bows slightly* Well met.")]
        [SettingPropertyGroup(Gen)]
        public bool UseActions { get; set; } = true;

        // ===== Context =====
        private const string Ctx = "Context sent to the AI";

        [SettingPropertyInteger("Conversation history lines", 4, 30, Order = 0, RequireRestart = false,
            HintText = "How many earlier lines of the conversation the AI sees.")]
        [SettingPropertyGroup(Ctx, GroupOrder = 1)]
        public int HistoryLines { get; set; } = 14;

        [SettingPropertyBool("Player description", Order = 1, RequireRestart = false,
            HintText = "Your character details and AI Influence's playerdescription.txt for this save.")]
        [SettingPropertyGroup(Ctx)]
        public bool IncludePlayer { get; set; } = true;

        [SettingPropertyBool("Scene and time of day", Order = 2, RequireRestart = false,
            HintText = "Where you are, who holds it, wars, sieges, time, season, who is listening.")]
        [SettingPropertyGroup(Ctx)]
        public bool IncludeScene { get; set; } = true;

        [SettingPropertyBool("Events, mood and trust", Order = 3, RequireRestart = false,
            HintText = "The NPC's mood, trust in you, recent events and world news they know.")]
        [SettingPropertyGroup(Ctx)]
        public bool IncludeEvents { get; set; } = true;

        // ===== Panel =====
        private const string Ui = "Panel";

        [SettingPropertyInteger("Panel width", 250, 700, Order = 0, RequireRestart = false)]
        [SettingPropertyGroup(Ui, GroupOrder = 2)]
        public int PanelWidth { get; set; } = 370;

        [SettingPropertyInteger("Distance from top", 0, 800, Order = 1, RequireRestart = false)]
        [SettingPropertyGroup(Ui)]
        public int PanelTop { get; set; } = 80;

        [SettingPropertyInteger("Distance from right edge", 0, 1500, Order = 2, RequireRestart = false)]
        [SettingPropertyGroup(Ui)]
        public int PanelRight { get; set; } = 20;

        [SettingPropertyInteger("Background opacity (%)", 30, 100, Order = 3, RequireRestart = false)]
        [SettingPropertyGroup(Ui)]
        public int PanelOpacity { get; set; } = 95;

        [SettingPropertyBool("Show hotkey hints", Order = 4, RequireRestart = false)]
        [SettingPropertyGroup(Ui)]
        public bool ShowHints { get; set; } = true;

        // ===== Hotkeys =====
        private const string Keys = "Hotkeys";

        [SettingPropertyDropdown("Conversation starters: modifier", Order = 0, RequireRestart = false)]
        [SettingPropertyGroup(Keys, GroupOrder = 3)]
        public Dropdown<string> StarterMod { get; set; } = Modifiers("Ctrl");

        [SettingPropertyDropdown("Conversation starters: key", Order = 1, RequireRestart = false)]
        [SettingPropertyGroup(Keys)]
        public Dropdown<string> StarterKey { get; set; } = KeyList("G");

        [SettingPropertyDropdown("Hide panel: modifier", Order = 2, RequireRestart = false)]
        [SettingPropertyGroup(Keys)]
        public Dropdown<string> HideMod { get; set; } = Modifiers("Ctrl");

        [SettingPropertyDropdown("Hide panel: key", Order = 3, RequireRestart = false)]
        [SettingPropertyGroup(Keys)]
        public Dropdown<string> HideKey { get; set; } = KeyList("H");

        [SettingPropertyDropdown("Generate: modifier", Order = 4, RequireRestart = false)]
        [SettingPropertyGroup(Keys)]
        public Dropdown<string> GenerateMod { get; set; } = Modifiers("Ctrl");

        [SettingPropertyDropdown("Generate: key", Order = 5, RequireRestart = false,
            HintText = "Same as pressing the Generate button.")]
        [SettingPropertyGroup(Keys)]
        public Dropdown<string> GenerateKey { get; set; } = KeyList("R");

        // ---------- helpers ----------
        private static readonly string[] ModifierNames = { "None", "Ctrl", "Alt", "Shift" };
        private static readonly string[] KeyNames =
            Enumerable.Range('A', 26).Select(c => ((char)c).ToString())
            .Concat(Enumerable.Range(1, 12).Select(i => "F" + i)).ToArray();

        private static Dropdown<string> Modifiers(string selected) =>
            new Dropdown<string>(ModifierNames, Array.IndexOf(ModifierNames, selected));
        private static Dropdown<string> KeyList(string selected) =>
            new Dropdown<string>(KeyNames, Array.IndexOf(KeyNames, selected));

        // The settings to use: MCM's if it's loaded, otherwise the defaults above.
        private static Settings _fallback;
        public static Settings Current
        {
            get
            {
                try { if (Instance != null) return Instance; } catch (Exception) { }
                return _fallback ?? (_fallback = new Settings());
            }
        }

        // True on the frame the hotkey (modifier + key) is pressed.
        public static bool Pressed(Dropdown<string> modifier, Dropdown<string> key)
        {
            if (key?.SelectedValue == null || !Enum.TryParse(key.SelectedValue, out InputKey k)) return false;
            if (!Input.IsKeyPressed(k)) return false;
            bool ctrl = Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl);
            bool alt = Input.IsKeyDown(InputKey.LeftAlt) || Input.IsKeyDown(InputKey.RightAlt);
            bool shift = Input.IsKeyDown(InputKey.LeftShift) || Input.IsKeyDown(InputKey.RightShift);
            switch (modifier?.SelectedValue)
            {
                case "Ctrl": return ctrl && !alt;
                case "Alt": return alt && !ctrl;
                case "Shift": return shift && !ctrl && !alt;
                default: return !ctrl && !alt && !shift;
            }
        }

        public static string Describe(Dropdown<string> modifier, Dropdown<string> key) =>
            (modifier?.SelectedValue == "None" ? "" : modifier?.SelectedValue + "+") + key?.SelectedValue;
    }
}

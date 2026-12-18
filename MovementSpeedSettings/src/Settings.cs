using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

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
        [SettingPropertyGroup("General")]
        public bool Enabled { get; set; } = true;

        // Each slider is a multiplier: 1.0 (shown as 100%) is the normal game speed,
        // 1.5 (150%) is half again as fast, 0.5 (50%) is half as fast.
        [SettingPropertyFloatingInteger("Running speed", 0.25f, 3f, "0%", Order = 1, RequireRestart = false,
            HintText = "Your speed when moving normally (running). 100% is the game's normal speed.")]
        [SettingPropertyGroup("Speeds")]
        public float RunSpeed { get; set; } = 1f;

        [SettingPropertyFloatingInteger("Walking speed", 0.25f, 3f, "0%", Order = 2, RequireRestart = false,
            HintText = "Your speed while in walk mode. 100% is the game's normal speed.")]
        [SettingPropertyGroup("Speeds")]
        public float WalkSpeed { get; set; } = 1f;

        [SettingPropertyFloatingInteger("Crouching speed", 0.25f, 3f, "0%", Order = 3, RequireRestart = false,
            HintText = "Your speed while crouching. 100% is the game's normal speed.")]
        [SettingPropertyGroup("Speeds")]
        public float CrouchSpeed { get; set; } = 1f;
    }
}

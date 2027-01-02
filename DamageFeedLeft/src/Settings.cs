using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace DamageFeedLeft
{
    // Our page in Options > Mod Options. MCM draws a slider for each tagged property and saves it.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public const int DefaultLeft = 30;

        // The message log fills the bottom-left corner up to about 382 (its default size), so we start above it.
        public const int DefaultBottom = 400;

        public override string Id => "DamageFeedLeft_v1";
        public override string DisplayName => "Damage Feed on the Left";
        public override string FolderName => "DamageFeedLeft";
        public override string FormatType => "json";

        [SettingPropertyInteger("Distance from left edge", 0, 1600, "0", Order = 0, RequireRestart = false,
            HintText = "How far the damage feed sits from the left edge of the screen. The screen is about 1920 wide in these units.")]
        [SettingPropertyGroup("Position")]
        public int DistanceFromLeft { get; set; } = DefaultLeft;

        [SettingPropertyInteger("Height from bottom", 0, 1000, "0", Order = 1, RequireRestart = false,
            HintText = "Where the newest line appears; older lines stack up above it. The screen is 1080 tall in these units. 400 is just above the message log.")]
        [SettingPropertyGroup("Position")]
        public int HeightFromBottom { get; set; } = DefaultBottom;
    }
}

using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using System;

namespace QuadBike
{
    // Our page in Options > Mod Options.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "QuadBike_v1";
        public override string DisplayName => "Quad Bike";
        public override string FolderName => "QuadBike";
        public override string FormatType => "json";

        [SettingPropertyButton("Get a quad bike", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds a quad bike and its armor kit to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public Action GiveButton { get; set; } = GiveBehavior.GiveFromMenu;

        [SettingPropertyBool("Engine sound", Order = 1, RequireRestart = false, HintText = "The engine runs while someone rides.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public bool EngineSound { get; set; } = true;

        [SettingPropertyBool("Hands on the handlebars", Order = 2, RequireRestart = false,
            HintText = "Riders hold the handlebars while their weapons are put away. Turn this off if the arms look wrong.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public bool HandsOnBars { get; set; } = true;

        [SettingPropertyFloatingInteger("Seat height", -0.25f, 0.25f, "0.00 m", Order = 3, RequireRestart = false,
            HintText = "Moves the body of the quad up or down if the rider floats above the seat or sinks into it.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public float SeatHeight { get; set; } = 0f;

        [SettingPropertyFloatingInteger("Brakes", 4f, 25f, "0", Order = 2, RequireRestart = false,
            HintText = "How hard the quad brakes while you hold the back key. Higher stops sooner.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public float BrakeStrength { get; set; } = 14f;

        [SettingPropertyBool("Attach to the mount", Order = 5, RequireRestart = false,
            HintText = "Ties the quad to its hidden horse, so that it can't shake or lag behind. Turn this off if the quad disappears. Shows from the next battle.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public bool Attach { get; set; } = true;

        [SettingPropertyFloatingInteger("Paint brightness", 0.3f, 3f, "0.00", Order = 4, RequireRestart = false,
            HintText = "Makes all colors of the quad darker or lighter. Shows from the next battle or screen.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public float Brightness { get; set; } = 1f;
    }
}

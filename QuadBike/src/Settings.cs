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
            HintText = "Adds a quad bike to your inventory. Use it on the campaign map.")]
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

        [SettingPropertyFloatingInteger("Paint brightness", 0.2f, 1f, "0.00", Order = 4, RequireRestart = false,
            HintText = "Lower this if the quad looks too pale. Shows from the next battle or screen.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public float Brightness { get; set; } = 1f;

        [SettingPropertyBool("Simple paint", Order = 5, RequireRestart = false,
            HintText = "Plain colors without writing or shading. Turn this on only if the colors look broken.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 0)]
        public bool SimplePaint { get; set; } = false;
    }
}

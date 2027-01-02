using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace Gunboat
{
    // Our page in Options > Mod Options.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "Gunboat_v1";
        public override string DisplayName => "Gunboat";
        public override string FolderName => "Gunboat";
        public override string FormatType => "json";

        [SettingPropertyButton("Get a gunboat", Content = "Give me one", Order = 0, RequireRestart = false, HintText = "Adds a gunboat to your fleet. Use it on the campaign map.")]
        [SettingPropertyGroup("Boat", GroupOrder = 0)]
        public Action GiveButton { get; set; } = GiveBehavior.GiveFromMenu;

        [SettingPropertyFloatingInteger("Top speed in battle", 8f, 30f, "0 m/s", Order = 1, RequireRestart = false, HintText = "The game's own ships do about 7 to 13.")]
        [SettingPropertyGroup("Boat", GroupOrder = 0)]
        public float Speed { get; set; } = 20f;

        [SettingPropertyFloatingInteger("Calm ride", 0f, 2f, "0.0x", Order = 1, RequireRestart = false, HintText = "Higher: the waves shake the boat less. 0: as rough as the game's own ships.")]
        [SettingPropertyGroup("Boat", GroupOrder = 0)]
        public float CalmRide { get; set; } = 1f;

        [SettingPropertyBool("Engine sound", Order = 2, RequireRestart = false, HintText = "The engine runs while someone is at the helm.")]
        [SettingPropertyGroup("Boat", GroupOrder = 0)]
        public bool EngineSound { get; set; } = true;

        [SettingPropertyFloatingInteger("Paint brightness", 0.3f, 3f, "0.00", Order = 3, RequireRestart = false, HintText = "Makes all colors of the boat darker or lighter. Shows from the next battle or screen.")]
        [SettingPropertyGroup("Boat", GroupOrder = 0)]
        public float Brightness { get; set; } = 1f;

        [SettingPropertyBool("Cannons", Order = 0, RequireRestart = false, HintText = "Turn this off to sail without shooting.")]
        [SettingPropertyGroup("Cannons", GroupOrder = 1)]
        public bool Cannons { get; set; } = true;

        [SettingPropertyFloatingInteger("Damage", 0.2f, 5f, "0.0x", Order = 1, RequireRestart = false, HintText = "1.0x is 450 damage to a ship per shell. Small ships have about 4000 health.")]
        [SettingPropertyGroup("Cannons", GroupOrder = 1)]
        public float Damage { get; set; } = 1f;

        [SettingPropertyFloatingInteger("Time between shots", 0.3f, 5f, "0.0 s", Order = 2, RequireRestart = false, HintText = "The two barrels take turns.")]
        [SettingPropertyGroup("Cannons", GroupOrder = 1)]
        public float Reload { get; set; } = 0.9f;

        [SettingPropertyBool("Crew fires when you aren't steering", Order = 3, RequireRestart = false, HintText = "While someone else is at the helm, they shoot at the nearest enemy ship.")]
        [SettingPropertyGroup("Cannons", GroupOrder = 1)]
        public bool CrewFires { get; set; } = true;
    }
}

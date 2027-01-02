using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace MKVArsenal
{
    // Our page in Options > Mod Options, with one group per part of the mod.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        private static readonly Settings Defaults = new Settings();
        public static Settings Current => Instance ?? Defaults;

        public override string Id => "MKVArsenal_v1";
        public override string DisplayName => "MK-V Arsenal";
        public override string FolderName => "MKVArsenal";
        public override string FormatType => "json";

        // ---------------- Minigun and other weapons ----------------

        [SettingPropertyButton("Get a minigun", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds a minigun and an ammo drum to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public Action GunButton { get; set; } = GiveBehavior.GunFromMenu;

        [SettingPropertyButton("Get the breaching gear", Content = "Give me one of each", Order = 0, RequireRestart = false,
            HintText = "Adds a breaching hammer and a ballistic shield to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Other weapons", GroupOrder = 1)]
        public Action BreachingButton { get; set; } = GiveBehavior.BreachingFromMenu;

        [SettingPropertyButton("Get the other MK-V weapons", Content = "Give me one of each", Order = 1, RequireRestart = false,
            HintText = "Adds tomahawks, a breaching sword, a combat knife, a pistol and magazines to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Other weapons", GroupOrder = 1)]
        public Action SidearmsButton { get; set; } = GiveBehavior.SidearmsFromMenu;

        [SettingPropertyInteger("Bullets per second", 5, 60, "0", Order = 1, RequireRestart = false,
            HintText = "How fast it fires once the barrels are spinning.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public int FireRate { get; set; } = 25;

        [SettingPropertyFloatingInteger("Damage", 0.1f, 5f, "0.0x", Order = 2, RequireRestart = false,
            HintText = "Multiplies the damage of each rapid-fire bullet (40 before armor).")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public float Damage { get; set; } = 1f;

        [SettingPropertyFloatingInteger("Spread", 0f, 10f, "0.0", Order = 3, RequireRestart = false,
            HintText = "How far bullets stray from the crosshair, in degrees. 0 is a laser.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public float Spread { get; set; } = 1.2f;

        [SettingPropertyFloatingInteger("Spin-up time", 0f, 2f, "0.0 s", Order = 4, RequireRestart = false,
            HintText = "How long the barrels spin before the first bullet.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public float SpinUp { get; set; } = 0.5f;

        [SettingPropertyBool("Unlimited ammo", Order = 5, RequireRestart = false,
            HintText = "Rapid fire doesn't use up the ammo drum. You still need to wear one.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public bool UnlimitedAmmo { get; set; } = false;

        [SettingPropertyBool("Muzzle sparks", Order = 6, RequireRestart = false,
            HintText = "Sparks at the barrel tips while firing.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public bool Sparks { get; set; } = true;

        [SettingPropertyBool("Fix invisible gun (slower)", Order = 7, RequireRestart = false,
            HintText = "Turn this on only if the gun or its bullets are invisible, then start a new battle. Can cause lag.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public bool FreshModels { get; set; } = false;

        // ---------------- MK-IV standard (the banner) ----------------

        [SettingPropertyButton("Get the MK-IV standard", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds the banner to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("MK-IV standard", GroupOrder = 2)]
        public Action BannerButton { get; set; } = GiveBehavior.BannerFromMenu;

        [SettingPropertyInteger("Movement speed bonus", 0, 100, "0'%'", Order = 1, RequireRestart = false,
            HintText = "How much faster troops in the banner's formation move, horses too. Counts from the next battle.")]
        [SettingPropertyGroup("MK-IV standard", GroupOrder = 2)]
        public int BannerSpeed { get; set; } = 30;

        [SettingPropertyInteger("Reload and fire rate bonus", 0, 100, "0'%'", Order = 2, RequireRestart = false,
            HintText = "How much faster troops in the banner's formation reload, draw bows and throw. Speeds up the minigun too. Counts from the next battle.")]
        [SettingPropertyGroup("MK-IV standard", GroupOrder = 2)]
        public int BannerReload { get; set; } = 30;

        // ---------------- Juggernaut armor ----------------

        [SettingPropertyButton("Get the juggernaut armor", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds all five pieces to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Juggernaut Armor", GroupOrder = 3)]
        public Action JuggernautButton { get; set; } = GiveBehavior.JuggernautFromMenu;

        [SettingPropertyInteger("Damage blocked by the suit", 0, 100, "0'%'", Order = 1, RequireRestart = false,
            HintText = "How much of the damage that gets through the armor is removed with all five pieces on. Each piece gives a fifth of it. 100% means nothing hurts you.")]
        [SettingPropertyGroup("Juggernaut Armor", GroupOrder = 3)]
        public int DamageBlockedPercent { get; set; } = 75;

        [SettingPropertyBool("Unstoppable", Order = 2, RequireRestart = false,
            HintText = "With all five pieces on, hits don't interrupt you, push you back or knock you down.")]
        [SettingPropertyGroup("Juggernaut Armor", GroupOrder = 3)]
        public bool Unstoppable { get; set; } = true;

        // ---------------- Quad bike ----------------

        [SettingPropertyButton("Get a quad bike", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds a quad bike and its armor kit to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public Action QuadBikeButton { get; set; } = GiveBehavior.QuadBikeFromMenu;

        [SettingPropertyBool("Engine sound", Order = 1, RequireRestart = false, HintText = "The engine runs while someone rides.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public bool EngineSound { get; set; } = true;

        [SettingPropertyBool("Hands on the handlebars", Order = 2, RequireRestart = false,
            HintText = "Riders hold the handlebars while their weapons are put away. Turn this off if the arms look wrong.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public bool HandsOnBars { get; set; } = true;

        [SettingPropertyFloatingInteger("Seat height", -0.25f, 0.25f, "0.00 m", Order = 3, RequireRestart = false,
            HintText = "Moves the body of the quad up or down if the rider floats above the seat or sinks into it.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public float SeatHeight { get; set; } = 0f;

        [SettingPropertyFloatingInteger("Brakes", 4f, 25f, "0", Order = 2, RequireRestart = false,
            HintText = "How hard the quad brakes while you hold the back key. Higher stops sooner.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public float BrakeStrength { get; set; } = 14f;

        [SettingPropertyBool("Attach to the mount", Order = 5, RequireRestart = false,
            HintText = "Ties the quad to its hidden horse, so that it can't shake or lag behind. Turn this off if the quad disappears. Shows from the next battle.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public bool Attach { get; set; } = true;

        [SettingPropertyFloatingInteger("Paint brightness", 0.3f, 3f, "0.00", Order = 4, RequireRestart = false,
            HintText = "Makes all colors of the quad darker or lighter. Shows from the next battle or screen.")]
        [SettingPropertyGroup("Quad Bike", GroupOrder = 4)]
        public float Brightness { get; set; } = 1f;
    }
}

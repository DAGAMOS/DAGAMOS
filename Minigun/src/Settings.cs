using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using System;

namespace Minigun
{
    // Our page in Options > Mod Options.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "Minigun_v1";
        public override string DisplayName => "Minigun";
        public override string FolderName => "Minigun";
        public override string FormatType => "json";

        [SettingPropertyButton("Get a minigun", Content = "Give me one", Order = 0, RequireRestart = false,
            HintText = "Adds a minigun and an ammo drum to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Minigun", GroupOrder = 0)]
        public Action GiveButton { get; set; } = GiveBehavior.GunFromMenu;

        [SettingPropertyButton("Get the breaching gear", Content = "Give me one of each", Order = 0, RequireRestart = false,
            HintText = "Adds a breaching hammer and a ballistic shield to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Breaching gear", GroupOrder = 1)]
        public Action BreachingButton { get; set; } = GiveBehavior.BreachingFromMenu;

        [SettingPropertyButton("Get the other MK-V weapons", Content = "Give me one of each", Order = 1, RequireRestart = false,
            HintText = "Adds tomahawks, a breaching sword, a combat knife, a pistol and magazines to your inventory. Use it on the campaign map.")]
        [SettingPropertyGroup("Breaching gear", GroupOrder = 1)]
        public Action SidearmsButton { get; set; } = GiveBehavior.SidearmsFromMenu;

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
    }
}

using System.Collections.Generic;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;

namespace HomingProjectiles
{
    // This class *is* our page in the Mod Configuration Menu (Options > Mod Options).
    // MCM reads the [SettingProperty...] tags, draws a slider or checkbox for each one,
    // and saves your choices. Settings.Instance gives our code the current values.
    public class Settings : AttributeGlobalSettings<Settings>
    {
        public override string Id => "HomingProjectiles_v1";
        public override string DisplayName => "Homing Projectiles and Cheats";
        public override string FolderName => "HomingProjectiles";
        public override string FormatType => "json";

        // ----- Campaign cheats -----

        [SettingPropertyBool("Free smithing materials", Order = 0, RequireRestart = false,
            HintText = "Forging, smelting and refining use up no materials. Stamina is still used. Reopen the smithy after changing this.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public bool FreeSmithing { get; set; } = true;

        [SettingPropertyBool("Ctrl+click teleport", Order = 1, RequireRestart = false,
            HintText = "Hold Ctrl and left-click the campaign map to move your party there instantly. While this is on, it replaces Ctrl+click parley on towns and castles.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public bool Teleport { get; set; } = true;

        [SettingPropertyBool("Add items", Order = 2, RequireRestart = false,
            HintText = "In the inventory, click an item and press Ctrl plus the add key to get more of it.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public bool AddItems { get; set; } = true;

        [SettingPropertyBool("Add troops", Order = 3, RequireRestart = false,
            HintText = "In the party screen, click a troop and press Ctrl plus the add key to get more of them.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public bool AddTroops { get; set; } = true;

        [SettingPropertyInteger("Amount to add", 1, 100, "0", Order = 4, RequireRestart = false,
            HintText = "How many items or troops each press adds.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public int AddAmount { get; set; } = 10;

        [SettingPropertyDropdown("Add key (with Ctrl)", Order = 5, RequireRestart = false,
            HintText = "Hold Ctrl and press this key to add the selected item or troop.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public Dropdown<string> AddKey { get; set; } = new Dropdown<string>(AddKeyNames, AddKeyNames.IndexOf("K"));

        [SettingPropertyBool("No death in childbirth", Order = 6, RequireRestart = false,
            HintText = "Mothers never die while giving birth, anywhere in the world. Stillbirths can still happen.")]
        [SettingPropertyGroup("Campaign cheats", GroupOrder = 0)]
        public bool NoChildbirthDeath { get; set; } = true;

        // ----- Battle cheats -----

        [SettingPropertyBool("Unlimited projectiles", Order = 0, RequireRestart = false,
            HintText = "Your arrows, bolts and thrown weapons refill after every shot. Only affects you.")]
        [SettingPropertyGroup("Battle cheats", GroupOrder = 1)]
        public bool UnlimitedAmmo { get; set; } = true;

        // ----- Homing projectiles -----

        [SettingPropertyBool("Homing projectiles", Order = 0, RequireRestart = false,
            HintText = "Turn homing on or off. The toggle key does the same thing during a battle.")]
        [SettingPropertyGroup("Homing projectiles", GroupOrder = 2)]
        public bool Enabled { get; set; } = true;

        [SettingPropertyDropdown("Homing toggle key", Order = 1, RequireRestart = false,
            HintText = "Press this key in a battle to turn homing on or off.")]
        [SettingPropertyGroup("Homing projectiles", GroupOrder = 2)]
        public Dropdown<string> ToggleKey { get; set; } = new Dropdown<string>(KeyNames, KeyNames.IndexOf("J"));

        [SettingPropertyBool("My projectiles", Order = 0, RequireRestart = false,
            HintText = "Your own arrows, bolts and thrown weapons home in on enemies.")]
        [SettingPropertyGroup("Homing projectiles/Whose projectiles", GroupOrder = 3)]
        public bool ForPlayer { get; set; } = true;

        [SettingPropertyBool("My side's projectiles", Order = 1, RequireRestart = false,
            HintText = "Your troops' and allies' projectiles home in too.")]
        [SettingPropertyGroup("Homing projectiles/Whose projectiles", GroupOrder = 3)]
        public bool ForAllies { get; set; } = false;

        [SettingPropertyBool("Enemy projectiles", Order = 2, RequireRestart = false,
            HintText = "Enemy projectiles home in on you and your side. Good luck.")]
        [SettingPropertyGroup("Homing projectiles/Whose projectiles", GroupOrder = 3)]
        public bool ForEnemies { get; set; } = false;

        [SettingPropertyFloatingInteger("Turning strength", 10f, 720f, "0", Order = 0, RequireRestart = false,
            HintText = "How sharply a projectile can turn, in degrees per second. 30 is a gentle nudge, 180 is strong, 720 is ridiculous.")]
        [SettingPropertyGroup("Homing projectiles/Steering", GroupOrder = 4)]
        public float TurnRate { get; set; } = 180f;

        [SettingPropertyFloatingInteger("Targeting angle", 2f, 90f, "0", Order = 1, RequireRestart = false,
            HintText = "How far off your aim an enemy can be, in degrees, and still be picked as the target.")]
        [SettingPropertyGroup("Homing projectiles/Steering", GroupOrder = 4)]
        public float ConeAngle { get; set; } = 25f;

        [SettingPropertyFloatingInteger("Targeting range", 10f, 400f, "0", Order = 2, RequireRestart = false,
            HintText = "How far away an enemy can be, in meters, and still be picked.")]
        [SettingPropertyGroup("Homing projectiles/Steering", GroupOrder = 4)]
        public float Range { get; set; } = 150f;

        [SettingPropertyBool("Aim for the head", Order = 3, RequireRestart = false,
            HintText = "On: projectiles go for the head. Off: the chest.")]
        [SettingPropertyGroup("Homing projectiles/Steering", GroupOrder = 4)]
        public bool AimForHead { get; set; } = false;

        [SettingPropertyBool("Only targets in the open", Order = 4, RequireRestart = false,
            HintText = "On: enemies behind walls or hills aren't picked, so projectiles don't fly into the wall.")]
        [SettingPropertyGroup("Homing projectiles/Steering", GroupOrder = 4)]
        public bool NeedLineOfSight { get; set; } = true;

        private static readonly List<string> AddKeyNames = new List<string>
        {
            "B", "G", "H", "J", "K", "L", "M", "N", "O", "T", "U", "Y",
            "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12", "Insert", "Home", "End",
        };

        // The names match the game's own key names (InputKey). Common fighting keys are left out.
        private static readonly List<string> KeyNames = new List<string>
        {
            "B", "C", "G", "H", "J", "K", "L", "M", "N", "O", "P", "T", "U", "V", "X", "Y", "Z",
            "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
            "CapsLock", "RightControl", "RightShift",
            "Insert", "Delete", "Home", "End", "PageUp", "PageDown",
            "Numpad0", "Numpad1", "Numpad2", "Numpad3", "Numpad4", "Numpad5", "Numpad6", "Numpad7", "Numpad8", "Numpad9",
            "MiddleMouseButton", "X1MouseButton", "X2MouseButton",
        };
    }
}

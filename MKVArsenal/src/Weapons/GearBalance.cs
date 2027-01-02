namespace MKVArsenal.Weapons
{
    // How each melee weapon's weight is spread and how hard it hits. Has no game code in it, so tests/ can check
    // that the damage on the tooltip (from the XML) is what a good hit really does.
    public class GearBalance
    {
        public float Center;  // balance point, meters up from your hand
        public float Inertia; // how hard it is to turn
        public float Swing;   // damage multipliers
        public float Thrust;

        // The class is the game's name for the way you hold it, such as "Mace" or "TwoHandedMace".
        public static GearBalance For(string itemId, string weaponClass)
        {
            switch (itemId)
            {
                // A 3.3 kg head on a 1.2 kg shaft.
                case "dagamos_breaching_hammer":
                    return new GearBalance { Center = 0.54f, Inertia = 0.30f, Swing = weaponClass == "TwoHandedMace" ? 2.20f : 1.45f, Thrust = 1f };
                case "dagamos_breaching_sword":
                    return new GearBalance { Center = 0.38f, Inertia = 0.200f, Swing = 5.20f, Thrust = 2.62f };
                case "dagamos_combat_knife":
                    return new GearBalance { Center = 0.10f, Inertia = 0.015f, Swing = 11.66f, Thrust = 3.24f };
                case "dagamos_tomahawk":
                    return new GearBalance { Center = 0.17f, Inertia = 0.025f, Swing = 10.03f, Thrust = 1.00f };
                default:
                    return null;
            }
        }
    }
}

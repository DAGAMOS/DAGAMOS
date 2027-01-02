namespace Minigun
{
    // How the hammer's weight is spread, for a 3.3 kg head on a 1.2 kg shaft. Has no game code in it, so tests/ can check it.
    public static class HammerBalance
    {
        public const float Center = 0.54f;    // balance point, meters up from your hand
        public const float Inertia = 0.30f;   // how hard it is to turn
        public const float OneHanded = 1.45f; // damage multipliers
        public const float TwoHanded = 2.20f;
    }
}

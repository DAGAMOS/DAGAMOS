using System;
using TaleWorlds.MountAndBlade;

namespace MovementSpeedSettings
{
    // A "mission behavior" is a piece of code that runs inside a 3D scene.
    // Every frame it looks at your character, works out if you are running, walking
    // or crouching, and sets your speed to the game's normal speed times your slider.
    public class PlayerSpeedBehavior : MissionLogic
    {
        // The game's own speed for your character, before our change.
        // The game recalculates it sometimes (new armour, more weight, skill ups),
        // so we keep watching for that and update these.
        private float _baseSpeed = -1f;
        private float _baseCombatSpeed = -1f;

        // What we last wrote, so we can tell our own change apart from the game's.
        private float _appliedSpeed = -1f;
        private float _appliedCombatSpeed = -1f;

        // Which character we are tracking (a new one appears after each scene load or respawn).
        private Agent _trackedAgent;

        public override void OnMissionTick(float dt)
        {
            Agent player = Agent.Main;

            // No player character right now (loading, dead, watching a cutscene): nothing to do.
            if (player == null || !player.IsActive())
            {
                _trackedAgent = null;
                return;
            }

            // On horseback the horse's speed is used, not yours, so we leave it alone.
            if (player.HasMount)
            {
                return;
            }

            var props = player.AgentDrivenProperties;
            if (props == null)
            {
                return;
            }

            // A new character: start fresh from whatever the game gave it.
            if (player != _trackedAgent)
            {
                _trackedAgent = player;
                _baseSpeed = props.MaxSpeedMultiplier;
                _baseCombatSpeed = props.CombatMaxSpeedMultiplier;
                _appliedSpeed = _baseSpeed;
                _appliedCombatSpeed = _baseCombatSpeed;
            }

            // If the value is not what we wrote, the game recalculated it.
            // That new number is the new normal speed.
            if (!Same(props.MaxSpeedMultiplier, _appliedSpeed))
            {
                _baseSpeed = props.MaxSpeedMultiplier;
            }
            if (!Same(props.CombatMaxSpeedMultiplier, _appliedCombatSpeed))
            {
                _baseCombatSpeed = props.CombatMaxSpeedMultiplier;
            }

            float factor = GetFactor(player);
            float wantedSpeed = _baseSpeed * factor;
            float wantedCombatSpeed = _baseCombatSpeed * factor;

            // Only talk to the game engine when something actually changed.
            if (Same(props.MaxSpeedMultiplier, wantedSpeed) && Same(props.CombatMaxSpeedMultiplier, wantedCombatSpeed))
            {
                return;
            }

            props.MaxSpeedMultiplier = wantedSpeed;
            props.CombatMaxSpeedMultiplier = wantedCombatSpeed;
            _appliedSpeed = wantedSpeed;
            _appliedCombatSpeed = wantedCombatSpeed;

            // Sends the new numbers from our C# side to the game engine, which does the actual moving.
            player.UpdateCustomDrivenProperties();
        }

        // Picks the slider that matches what your character is doing right now.
        private static float GetFactor(Agent player)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.Enabled)
            {
                return 1f; // Mod switched off: normal speed.
            }

            if (player.CrouchMode)
            {
                return settings.CrouchSpeed;
            }
            if (player.WalkMode)
            {
                return settings.WalkSpeed;
            }
            return settings.RunSpeed;
        }

        // Decimal numbers are rarely exactly equal, so "close enough" counts as the same.
        private static bool Same(float a, float b) => Math.Abs(a - b) < 0.0001f;
    }
}

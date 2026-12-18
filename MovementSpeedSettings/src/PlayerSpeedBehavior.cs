using System;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace MovementSpeedSettings
{
    // A "mission behavior" is a piece of code that runs inside a 3D scene.
    // Every frame it looks at your character, works out if you are running, crouching
    // or super sprinting, and sets your speed to the game's normal speed times your slider.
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

        // Is super sprint switched on? Starts off in every new scene.
        private bool _superSprint;

        public override void OnMissionTick(float dt)
        {
            CheckSprintKey();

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

        // Turns super sprint on or off when you press the chosen key.
        private void CheckSprintKey()
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.Enabled || settings.SprintKey == null)
            {
                return;
            }

            // Turn the key's name from the menu ("N") into the game's key value (InputKey.N).
            if (!Enum.TryParse(settings.SprintKey.SelectedValue, out InputKey key) || !Input.IsKeyPressed(key))
            {
                return;
            }

            // Don't react while you're typing (for example in AI Influence's chat box).
            if (IsTyping())
            {
                return;
            }

            _superSprint = !_superSprint;
            InformationManager.DisplayMessage(new InformationMessage(
                _superSprint ? "Super sprint: ON" : "Super sprint: OFF",
                _superSprint ? Colors.Green : Colors.Gray));
        }

        // True when a text box on screen has the keyboard focus.
        private static bool IsTyping()
        {
            var layer = ScreenManager.FocusedLayer as GauntletLayer;
            return layer?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
        }

        // Picks the slider that matches what your character is doing right now.
        private float GetFactor(Agent player)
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
            if (_superSprint)
            {
                return settings.SprintSpeed;
            }
            return settings.RunSpeed;
        }

        // Decimal numbers are rarely exactly equal, so "close enough" counts as the same.
        private static bool Same(float a, float b) => Math.Abs(a - b) < 0.0001f;
    }
}

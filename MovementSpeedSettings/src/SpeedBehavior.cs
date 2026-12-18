using System;
using System.Collections.Generic;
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
    // Every frame it goes through everyone in the scene (you, NPCs and horses),
    // picks the right slider for each one, and sets their speed to
    // the game's normal speed times that slider.
    public class SpeedBehavior : MissionLogic
    {
        // The speed numbers we change. People have two: one for normal movement and one for
        // when a weapon is out. Horses have one: their top speed.
        private static readonly DrivenProperty[] HumanSpeedStats =
            { DrivenProperty.MaxSpeedMultiplier, DrivenProperty.CombatMaxSpeedMultiplier };
        private static readonly DrivenProperty[] HorseSpeedStats =
            { DrivenProperty.MountSpeed };

        // What we remember about each character or horse.
        private class Tracked
        {
            public float[] Base;    // The game's own speed values, before our change.
            public float[] Applied; // What we last wrote, so we can tell our change apart from the game's.
        }

        private readonly Dictionary<Agent, Tracked> _tracked = new Dictionary<Agent, Tracked>();

        // Is super sprint switched on? Starts off in every new scene.
        private bool _superSprint;

        public override void OnMissionTick(float dt)
        {
            CheckSprintKey();

            var agents = Mission.Agents;
            for (int i = 0; i < agents.Count; i++)
            {
                Agent agent = agents[i];
                if (agent == null || !agent.IsActive() || agent.AgentDrivenProperties == null)
                {
                    continue;
                }

                if (agent.IsHuman)
                {
                    Apply(agent, HumanSpeedStats, GetHumanFactor(agent));
                }
                else if (agent.IsMount)
                {
                    Apply(agent, HorseSpeedStats, GetHorseFactor(agent));
                }
            }
        }

        // When someone dies or leaves the scene, forget about them.
        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            _tracked.Remove(affectedAgent);
        }

        // Sets one character's (or horse's) speed values to "game's normal value x factor".
        private void Apply(Agent agent, DrivenProperty[] stats, float factor)
        {
            AgentDrivenProperties props = agent.AgentDrivenProperties;

            // First time we see this one: remember the game's values as the normal speed.
            if (!_tracked.TryGetValue(agent, out Tracked t))
            {
                t = new Tracked { Base = new float[stats.Length], Applied = new float[stats.Length] };
                for (int i = 0; i < stats.Length; i++)
                {
                    t.Base[i] = t.Applied[i] = props.GetStat(stats[i]);
                }
                _tracked[agent] = t;
            }

            bool changed = false;
            for (int i = 0; i < stats.Length; i++)
            {
                float current = props.GetStat(stats[i]);

                // If the value isn't what we wrote, the game recalculated it
                // (new armour, more weight, skill up). That's the new normal speed.
                if (!Same(current, t.Applied[i]))
                {
                    t.Base[i] = current;
                }

                float wanted = t.Base[i] * factor;
                if (!Same(current, wanted))
                {
                    props.SetStat(stats[i], wanted);
                    changed = true;
                }
                t.Applied[i] = wanted;
            }

            // Only talk to the game engine when something actually changed.
            // This sends the new numbers from our C# side to the engine, which does the moving.
            if (changed)
            {
                agent.UpdateCustomDrivenProperties();
            }
        }

        // Picks the slider for a person: you (crouching / super sprint / running) or an NPC.
        private float GetHumanFactor(Agent agent)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.Enabled)
            {
                return 1f; // Mod switched off: normal speed.
            }

            if (agent != Agent.Main)
            {
                return settings.NpcSpeed;
            }
            if (agent.CrouchMode)
            {
                return settings.CrouchSpeed;
            }
            if (_superSprint)
            {
                return settings.SprintSpeed;
            }
            return settings.RunSpeed;
        }

        // Picks the slider for a horse: yours, an NPC's, or a horse with nobody on it.
        private float GetHorseFactor(Agent horse)
        {
            Settings settings = Settings.Instance;
            if (settings == null || !settings.Enabled)
            {
                return 1f;
            }

            Agent rider = horse.RiderAgent;
            if (rider == null)
            {
                return 1f; // Nobody riding: leave it alone.
            }
            if (rider == Agent.Main)
            {
                return _superSprint && settings.SprintOnHorse ? settings.SprintSpeed : settings.PlayerHorseSpeed;
            }
            return settings.NpcHorseSpeed;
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

        // Decimal numbers are rarely exactly equal, so "close enough" counts as the same.
        private static bool Same(float a, float b) => Math.Abs(a - b) < 0.0001f;
    }
}

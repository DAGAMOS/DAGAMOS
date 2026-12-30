using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.ScreenSystem;

namespace ArmorMenu
{
    // The menu in 3D scenes ("missions"): walking around, fighting, and talking to someone there.
    // [DefaultView] tells the game to add it to every scene by itself.
    [DefaultView]
    public class ArmorMenuView : MissionView, IMenuPlace<Agent>
    {
        private MenuController<Agent> _menu;

        private bool InDialogue => Mission.Mode == MissionMode.Conversation;

        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            if (MissionScreen != null && !GameNetwork.IsSessionActive)   // Single player only.
                _menu = new MenuController<Agent>(this);
        }

        public override void OnMissionScreenFinalize()
        {
            _menu?.Shutdown();
            _menu = null;
            base.OnMissionScreenFinalize();
        }

        // Escape closes our menu first, instead of opening the game's pause menu.
        public override bool OnEscape()
        {
            if (_menu == null || !_menu.IsOpen) return false;
            _menu.Close();
            return true;
        }

        public override void OnMissionScreenTick(float dt)
        {
            base.OnMissionScreenTick(dt);
            _menu?.Tick();
            // The scene itself may stand still during dialogue, so don't wait for its next step there.
            if (_menu != null && InDialogue) _menu.ApplyClicks();
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            _menu?.ApplyClicks();
        }

        // ---------- What the menu asks about this place ----------

        ScreenBase IMenuPlace<Agent>.Screen => MissionScreen;

        bool IMenuPlace<Agent>.CanUse
        {
            get
            {
                Agent player = Agent.Main;
                if (Mission == null || player == null || !People.IsSuitable(player, player)
                    || MissionScreen.IsPhotoModeEnabled || Mission.IsOrderMenuOpen) return false;
                switch (Mission.Mode)
                {
                    case MissionMode.StartUp:      // Walking around towns, castles, villages.
                    case MissionMode.Conversation:
                        return true;
                    case MissionMode.Battle:
                    case MissionMode.Duel:
                    case MissionMode.Stealth:
                    case MissionMode.Tournament:
                        return SubModule.CurrentSettings.AllowInBattles;
                    default:                       // Trading, cutscenes, deployment...
                        return false;
                }
            }
        }

        bool IMenuPlace<Agent>.KeyPressed(InputKey key, bool menuIsOpen)
        {
            if (InDialogue) return ScreenManager.TopScreen == MissionScreen && Keys.PressedInDialogue(key);
            if (Keys.IsTyping()) return false;
            // Opening listens to the scene's keys, which go quiet while another window (inventory, pause menu) is up.
            // Closing listens to the keyboard directly, so it works whatever our menu has taken over.
            return menuIsOpen ? TaleWorlds.InputSystem.Input.IsKeyPressed(key) : Input.IsKeyPressed(key);
        }

        string IMenuPlace<Agent>.CloseHint => " or Esc to close";

        List<Agent> IMenuPlace<Agent>.People() => People.Around(Agent.Main, SubModule.CurrentSettings.NearbyDistance);

        // The person you are talking to, else the one you are facing, else you.
        Agent IMenuPlace<Agent>.StartWith(List<Agent> people)
        {
            if (InDialogue && Campaign.Current?.ConversationManager?.OneToOneConversationAgent is Agent partner
                && people.Contains(partner)) return partner;
            return People.LookedAt(Agent.Main, people);
        }

        bool IMenuPlace<Agent>.IsSuitable(Agent person) => People.IsSuitable(person, Agent.Main);
        string IMenuPlace<Agent>.NameOf(Agent person) => person == Agent.Main ? "You" : person.Name;
        Equipment IMenuPlace<Agent>.OutfitOf(Agent person) => person.SpawnEquipment;
        void IMenuPlace<Agent>.Dress(Agent person, Equipment outfit) => OutfitChanger.Apply(person, outfit);

        // A gold outline shows which "Townsman" you picked. Not on yourself, and not in dialogue close-ups.
        void IMenuPlace<Agent>.Outline(Agent person, bool on)
        {
            if (!person.IsActive() || person.AgentVisuals == null) return;
            bool show = on && person != Agent.Main && !InDialogue;
            person.AgentVisuals.SetContourColor(show ? 0xFFE4C59B : (uint?)null);
        }
    }
}

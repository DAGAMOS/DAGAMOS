using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.ScreenSystem;

namespace ArmorMenu
{
    // Lives inside each 3D scene ("mission"): listens for the key, shows the menu, and changes the outfit.
    // [DefaultView] tells the game to add it to every scene by itself.
    [DefaultView]
    public class ArmorMenuView : MissionView
    {
        // One wardrobe per person, so everyone's own pieces can be put back on.
        private readonly Dictionary<Agent, Wardrobe> _wardrobes = new Dictionary<Agent, Wardrobe>();
        private Agent _person;        // Whose armor the menu shows.
        private Agent _outlined;      // Who has the gold outline.
        private GauntletLayer _layer;
        private ArmorMenuVM _vm;

        // What the player clicked. Buttons only write it down; the change happens in OnMissionTick,
        // because rebuilding a character in the middle of a UI click is asking for trouble.
        private EquipmentIndex[] _pendingSlots;
        private bool? _pendingTakeOff;   // null = flip the slot

        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            if (MissionScreen == null || GameNetwork.IsSessionActive) return;   // Single player only.
            try
            {
                _vm = new ArmorMenuVM(
                    slot => { _pendingSlots = new[] { slot }; _pendingTakeOff = null; },
                    takeOff => { _pendingSlots = Wardrobe.Slots; _pendingTakeOff = takeOff; },
                    Step,
                    Close);
                _layer = new GauntletLayer("ArmorMenu", 110);
                _layer.LoadMovie("ArmorMenuPanel", _vm);
                MissionScreen.AddLayer(_layer);
            }
            catch (Exception e)
            {
                _layer = null;
                Report("could not start", e);
            }
        }

        public override void OnMissionScreenFinalize()
        {
            if (_layer != null)
            {
                _outlined = null;   // The scene is going away: don't touch its people any more.
                Close();
                MissionScreen?.RemoveLayer(_layer);
                _layer = null;
            }
            _vm?.OnFinalize();
            _vm = null;
            base.OnMissionScreenFinalize();
        }

        // Escape closes our menu first, instead of opening the game's pause menu.
        public override bool OnEscape()
        {
            if (_vm == null || !_vm.IsVisible) return false;
            Close();
            return true;
        }

        public override void OnMissionScreenTick(float dt)
        {
            base.OnMissionScreenTick(dt);
            if (_layer == null) return;

            bool allowed = CanUse(Agent.Main);
            if (_vm.IsVisible && !allowed) Close();   // For example: you were knocked out, or a conversation began.
            else if (_vm.IsVisible && !People.IsSuitable(_person, Agent.Main)) Show(Agent.Main);   // They left or fell.

            string keyName = SubModule.CurrentSettings.MenuKey?.SelectedValue;
            if (!Enum.TryParse(keyName, out InputKey key) || IsTyping()) return;
            // Opening listens to the scene's keys, which go quiet while another window (inventory, pause menu) is up.
            // Closing listens to the keyboard directly, so it works whatever our menu has taken over.
            bool pressed = _vm.IsVisible ? TaleWorlds.InputSystem.Input.IsKeyPressed(key) : Input.IsKeyPressed(key);
            if (!pressed) return;
            if (_vm.IsVisible) Close();
            else if (allowed) Open(keyName);
        }

        public override void OnMissionTick(float dt)
        {
            base.OnMissionTick(dt);
            if (_pendingSlots == null) return;
            EquipmentIndex[] slots = _pendingSlots;
            _pendingSlots = null;

            Agent player = Agent.Main;
            if (_layer == null || !CanUse(player)) return;
            try
            {
                if (!People.IsSuitable(_person, player)) return;
                Wardrobe wardrobe = WardrobeOf(_person);
                bool takeOff = _pendingTakeOff ?? !wardrobe.IsTakenOff(slots[0]);
                Equipment outfit = wardrobe.Change(slots, takeOff);
                if (outfit != null) OutfitChanger.Apply(_person, outfit);
                Show(_person);
            }
            catch (Exception e)
            {
                Close();
                Report("could not change the armor", e);
            }
        }

        private void Open(string keyName)
        {
            // Starts with the person you are facing, or with you.
            Show(People.LookedAt(Agent.Main, Nearby()));
            _vm.Hint = keyName + " or Esc to close";
            _vm.IsVisible = true;
            // Take the mouse only. The keyboard stays with the game, so you can still walk.
            _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
        }

        private List<Agent> Nearby() => People.Around(Agent.Main, SubModule.CurrentSettings.NearbyDistance);

        private Wardrobe WardrobeOf(Agent person)
        {
            if (!_wardrobes.TryGetValue(person, out Wardrobe wardrobe))
                _wardrobes[person] = wardrobe = new Wardrobe();
            wardrobe.Sync(person.SpawnEquipment);
            return wardrobe;
        }

        // The < and > buttons.
        private void Step(int direction)
        {
            if (!CanUse(Agent.Main)) return;
            List<Agent> people = Nearby();
            int index = people.IndexOf(_person);
            // If the shown person has walked out of range, start again from you.
            Show(index < 0 ? people[0] : people[(index + direction + people.Count) % people.Count]);
        }

        private void Show(Agent person)
        {
            _person = person;
            // Drop clicks meant for the previous person.
            _pendingSlots = null;
            List<Agent> people = Nearby();
            int index = people.IndexOf(person);
            _vm.PersonName = person == Agent.Main ? "You" : person.Name;
            _vm.PersonCount = index < 0 ? "Out of range" : (index + 1) + " of " + people.Count;
            _vm.Update(WardrobeOf(person));
            Outline(person == Agent.Main ? null : person);
        }

        // A gold outline shows which "Townsman" you picked.
        private void Outline(Agent person)
        {
            if (_outlined != null && _outlined != person && _outlined.IsActive())
                _outlined.AgentVisuals?.SetContourColor(null);
            _outlined = person;
            person?.AgentVisuals.SetContourColor(0xFFE4C59B);
        }

        private void Close()
        {
            Outline(null);
            if (_vm != null) _vm.IsVisible = false;
            _layer?.InputRestrictions.ResetInputRestrictions();
        }

        private bool CanUse(Agent player)
        {
            if (Mission == null || player == null || !People.IsSuitable(player, player)
                || MissionScreen.IsPhotoModeEnabled || Mission.IsOrderMenuOpen) return false;
            switch (Mission.Mode)
            {
                case MissionMode.StartUp:      // Walking around towns, castles, villages.
                    return true;
                case MissionMode.Battle:
                case MissionMode.Duel:
                case MissionMode.Stealth:
                case MissionMode.Tournament:
                    return SubModule.CurrentSettings.AllowInBattles;
                default:                       // Conversations, cutscenes, deployment...
                    return false;
            }
        }

        // True while a text box has the keyboard, so typing the letter doesn't open the menu.
        private static bool IsTyping()
        {
            var layer = ScreenManager.FocusedLayer as GauntletLayer;
            return layer?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
        }

        private static void Report(string what, Exception e)
        {
            Debug.Print("[ArmorMenu] " + what + ": " + e);   // Full details go to the game's log file.
            InformationManager.DisplayMessage(new InformationMessage("Armor Menu " + what + ": " + e.Message, Colors.Red));
        }
    }
}

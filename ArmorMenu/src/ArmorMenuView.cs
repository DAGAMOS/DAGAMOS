using System;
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
        private readonly Wardrobe _wardrobe = new Wardrobe();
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
                _wardrobe.Sync(player.SpawnEquipment);
                bool takeOff = _pendingTakeOff ?? !_wardrobe.IsTakenOff(slots[0]);
                Equipment outfit = _wardrobe.Change(slots, takeOff);
                if (outfit != null) OutfitChanger.Apply(player, outfit);
                _vm.Update(_wardrobe);
            }
            catch (Exception e)
            {
                Close();
                Report("could not change your armor", e);
            }
        }

        private void Open(string keyName)
        {
            _wardrobe.Sync(Agent.Main.SpawnEquipment);
            _vm.Update(_wardrobe);
            _vm.Hint = keyName + " or Esc to close";
            _vm.IsVisible = true;
            // Take the mouse only. The keyboard stays with the game, so you can still walk.
            _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
        }

        private void Close()
        {
            if (_vm != null) _vm.IsVisible = false;
            _layer?.InputRestrictions.ResetInputRestrictions();
        }

        private bool CanUse(Agent player)
        {
            if (Mission == null || player == null || !player.IsActive() || !player.IsHuman || player.AgentVisuals == null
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

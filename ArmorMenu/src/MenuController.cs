using System;
using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ArmorMenu
{
    // What the menu needs to know about the place it is used in. There are two such places:
    // 3D scenes (ArmorMenuView) and dialogue on the world map (MapDialogueMenu).
    // "T" is how that place represents a person.
    public interface IMenuPlace<T> where T : class
    {
        ScreenBase Screen { get; }
        bool CanUse { get; }
        bool KeyPressed(InputKey key, bool menuIsOpen);
        string CloseHint { get; }
        List<T> People();
        T StartWith(List<T> people);
        bool IsSuitable(T person);
        string NameOf(T person);
        Equipment OutfitOf(T person);
        void Dress(T person, Equipment outfit);
        void Outline(T person, bool on);
    }

    // The menu's behavior, the same in both places: open, close, pick a person, take pieces off, put them on.
    public class MenuController<T> where T : class
    {
        private readonly IMenuPlace<T> _place;
        // One wardrobe per person, so everyone's own pieces can be put back on.
        private readonly Dictionary<T, Wardrobe> _wardrobes = new Dictionary<T, Wardrobe>();
        private GauntletLayer _layer;   // Exists only while the menu is open.
        private ScreenBase _screen;
        private ArmorMenuVM _vm;
        private T _person;
        private T _outlined;

        // What the player clicked. Buttons only write it down and the change happens a moment later,
        // because rebuilding a character (or removing the menu) in the middle of a click is asking for trouble.
        private EquipmentIndex[] _pendingSlots;
        private bool? _pendingTakeOff;   // null = flip the slot
        private bool _closeRequested;
        private bool _broken;   // After an unexpected error, stay off until the next scene or dialogue.

        public MenuController(IMenuPlace<T> place) => _place = place;

        public bool IsOpen => _layer != null;

        // Call every frame.
        public void Tick()
        {
            if (_broken) return;
            try
            {
                bool allowed = _place.CanUse;
                // !IsActive: the game hides other windows when a dialogue starts or ends. Close properly then.
                if (IsOpen && (_closeRequested || !allowed || !_layer.IsActive)) Close();
                if (IsOpen && !_place.IsSuitable(_person)) ShowFirst();   // They left or fell.

                string keyName = SubModule.CurrentSettings.MenuKey?.SelectedValue;
                if (!Enum.TryParse(keyName, out InputKey key) || !_place.KeyPressed(key, IsOpen)) return;
                if (IsOpen) Close();
                else if (allowed) Open(keyName);
            }
            catch (Exception e)
            {
                Fail("hit a problem", e);
            }
        }

        // Carries out the last click.
        public void ApplyClicks()
        {
            if (_pendingSlots == null) return;
            EquipmentIndex[] slots = _pendingSlots;
            _pendingSlots = null;
            if (!IsOpen || !_place.CanUse || !_place.IsSuitable(_person)) return;
            try
            {
                Wardrobe wardrobe = WardrobeOf(_person);
                bool takeOff = _pendingTakeOff ?? !wardrobe.IsTakenOff(slots[0]);
                Equipment outfit = wardrobe.Change(slots, takeOff);
                if (outfit != null) _place.Dress(_person, outfit);
                Show(_person, _place.People());
            }
            catch (Exception e)
            {
                Fail("could not change the armor", e);
            }
        }

        public void Close()
        {
            Outline(null);
            _pendingSlots = null;
            _closeRequested = false;
            if (_layer != null)
            {
                _layer.InputRestrictions.ResetInputRestrictions();
                _screen.RemoveLayer(_layer);
                _layer = null;
            }
            _screen = null;
            _vm?.OnFinalize();
            _vm = null;
            _person = null;
        }

        // The scene is going away: forget its people without touching them any more.
        public void Shutdown()
        {
            _outlined = null;
            _broken = false;
            Close();
            _wardrobes.Clear();
        }

        private void Open(string keyName)
        {
            List<T> people = _place.People();
            if (people.Count == 0) return;
            _vm = new ArmorMenuVM(
                slot => { _pendingSlots = new[] { slot }; _pendingTakeOff = null; },
                takeOff => { _pendingSlots = Wardrobe.Slots; _pendingTakeOff = takeOff; },
                Step,
                () => _closeRequested = true)
            {
                Hint = keyName + _place.CloseHint,
            };
            Show(_place.StartWith(people), people);

            // The window is added when you open it, not when the scene starts: a dialogue switches off
            // every window that already exists. 250 puts it above the dialogue windows.
            _layer = new GauntletLayer("ArmorMenu", 250);
            _layer.LoadMovie("ArmorMenuPanel", _vm);
            // Take the mouse only. The keyboard stays with the game, so you can still walk.
            _layer.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
            _screen = _place.Screen;
            _screen.AddLayer(_layer);
        }

        // The < and > buttons.
        private void Step(int direction)
        {
            if (!_place.CanUse) return;
            List<T> people = _place.People();
            if (people.Count == 0) return;
            int index = people.IndexOf(_person);
            // If the shown person has walked out of range, start again from the first.
            Show(index < 0 ? people[0] : people[(index + direction + people.Count) % people.Count], people);
        }

        private void ShowFirst()
        {
            List<T> people = _place.People();
            if (people.Count == 0) Close();
            else Show(people[0], people);
        }

        private void Show(T person, List<T> people)
        {
            _person = person;
            _pendingSlots = null;   // Drop clicks meant for the previous person.
            int index = people.IndexOf(person);
            _vm.PersonName = _place.NameOf(person);
            _vm.PersonCount = index < 0 ? "Out of range" : (index + 1) + " of " + people.Count;
            _vm.Update(WardrobeOf(person));
            Outline(person);
        }

        private Wardrobe WardrobeOf(T person)
        {
            if (!_wardrobes.TryGetValue(person, out Wardrobe wardrobe))
                _wardrobes[person] = wardrobe = new Wardrobe();
            wardrobe.Sync(_place.OutfitOf(person));
            return wardrobe;
        }

        private void Outline(T person)
        {
            if (_outlined != null && _outlined != person) _place.Outline(_outlined, false);
            _outlined = person;
            if (person != null) _place.Outline(person, true);
        }

        private void Fail(string what, Exception e)
        {
            _broken = true;
            Debug.Print("[ArmorMenu] " + what + ": " + e);   // Full details go to the game's log file.
            InformationManager.DisplayMessage(new InformationMessage("Armor Menu " + what + ": " + e.Message, Colors.Red));
            try { Close(); }
            catch (Exception second) { _layer = null; _vm = null; Debug.Print("[ArmorMenu] closing: " + second); }
        }
    }

    public static class Keys
    {
        // For dialogue, where the game's normal key handling is switched off. While you are writing in a
        // text box, the plain key is just a letter, so it needs Ctrl. Ctrl + key always works.
        public static bool PressedInDialogue(InputKey key) =>
            Input.IsKeyPressed(key) &&
            (Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl) || !IsTypingAnywhere());

        public static bool IsTyping() => HasTextBoxFocus(ScreenManager.FocusedLayer);

        private static bool IsTypingAnywhere()
        {
            foreach (ScreenLayer layer in ScreenManager.SortedLayers)
                if (layer != null && layer.IsActive && HasTextBoxFocus(layer)) return true;
            return false;
        }

        private static bool HasTextBoxFocus(ScreenLayer layer) =>
            (layer as GauntletLayer)?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
    }
}

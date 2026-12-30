using System;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace ArmorMenu
{
    // The data behind the menu. The layout file (GUI/Prefabs/ArmorMenuPanel.xml) reads the
    // [DataSourceProperty] values, and its buttons call the Execute... methods.
    public class ArmorRowVM : ViewModel
    {
        private readonly Action<EquipmentIndex> _onToggle;
        private string _itemName = "";
        private string _buttonText = "";
        private bool _hasPiece;
        private bool _isWorn;

        public EquipmentIndex Slot { get; }

        public ArmorRowVM(EquipmentIndex slot, string slotName, Action<EquipmentIndex> onToggle)
        {
            Slot = slot;
            SlotName = slotName;
            _onToggle = onToggle;
        }

        public void Update(EquipmentElement piece, bool takenOff)
        {
            HasPiece = !piece.IsEmpty;
            IsWorn = HasPiece && !takenOff;
            ItemName = HasPiece ? piece.GetModifiedItemName().ToString() : "Nothing here";
            ButtonText = takenOff ? "Put on" : "Take off";
        }

        [DataSourceProperty] public string SlotName { get; }
        [DataSourceProperty] public string ItemName { get => _itemName; set { if (value != _itemName) { _itemName = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public string ButtonText { get => _buttonText; set { if (value != _buttonText) { _buttonText = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public bool HasPiece { get => _hasPiece; set { if (value != _hasPiece) { _hasPiece = value; OnPropertyChangedWithValue(value); } } }
        // Lights up the small marker next to pieces you are wearing.
        [DataSourceProperty] public bool IsWorn { get => _isWorn; set { if (value != _isWorn) { _isWorn = value; OnPropertyChangedWithValue(value); } } }

        public void ExecuteToggle() => _onToggle(Slot);
    }

    public class ArmorMenuVM : ViewModel
    {
        private readonly Action<bool> _onAll;
        private readonly Action _onClose;
        private bool _isVisible;
        private readonly Action<int> _onStep;
        private string _hint = "";
        private string _personName = "";
        private string _personCount = "";

        public ArmorMenuVM(Action<EquipmentIndex> onToggle, Action<bool> onAll, Action<int> onStep, Action onClose)
        {
            _onAll = onAll;
            _onStep = onStep;
            _onClose = onClose;
            foreach (EquipmentIndex slot in Wardrobe.Slots)
                Rows.Add(new ArmorRowVM(slot, NameOf(slot), onToggle));
        }

        public void Update(Wardrobe wardrobe)
        {
            foreach (ArmorRowVM row in Rows)
                row.Update(wardrobe.PieceIn(row.Slot), wardrobe.IsTakenOff(row.Slot));
        }

        [DataSourceProperty] public MBBindingList<ArmorRowVM> Rows { get; } = new MBBindingList<ArmorRowVM>();
        [DataSourceProperty] public bool IsVisible { get => _isVisible; set { if (value != _isVisible) { _isVisible = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public string Hint { get => _hint; set { if (value != _hint) { _hint = value; OnPropertyChangedWithValue(value); } } }

        // Whose armor is shown, and "2 of 7" under it.
        [DataSourceProperty] public string PersonName { get => _personName; set { if (value != _personName) { _personName = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public string PersonCount { get => _personCount; set { if (value != _personCount) { _personCount = value; OnPropertyChangedWithValue(value); } } }

        public void ExecutePreviousPerson() => _onStep(-1);
        public void ExecuteNextPerson() => _onStep(1);
        public void ExecuteTakeOffAll() => _onAll(true);
        public void ExecutePutOnAll() => _onAll(false);
        public void ExecuteClose() => _onClose();

        private static string NameOf(EquipmentIndex slot)
        {
            switch (slot)
            {
                case EquipmentIndex.NumAllWeaponSlots: return "HEAD";
                case EquipmentIndex.Cape: return "SHOULDERS";
                case EquipmentIndex.Body: return "BODY";
                case EquipmentIndex.Gloves: return "HANDS";
                default: return "FEET";
            }
        }
    }
}

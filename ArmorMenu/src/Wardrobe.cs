using System.Collections.Generic;
using TaleWorlds.Core;

namespace ArmorMenu
{
    // Remembers which pieces were taken off, and works out the outfit with or without them.
    // It never edits the outfit it is given: that object can be your hero's real, saved equipment.
    // It always returns a changed copy, so your inventory and saves are untouched.
    public class Wardrobe
    {
        // The armor slots, top to bottom. "NumAllWeaponSlots" is the game's odd name for the head slot.
        public static readonly EquipmentIndex[] Slots =
        {
            EquipmentIndex.NumAllWeaponSlots, EquipmentIndex.Cape, EquipmentIndex.Body,
            EquipmentIndex.Gloves, EquipmentIndex.Leg,
        };

        private readonly Dictionary<EquipmentIndex, EquipmentElement> _takenOff = new Dictionary<EquipmentIndex, EquipmentElement>();
        private Equipment _lastOutfit;

        // Call before anything else. If the game gave the character a different outfit
        // (new scene, stealth clothes...), what we remembered no longer applies.
        public void Sync(Equipment current)
        {
            if (ReferenceEquals(current, _lastOutfit)) return;
            _takenOff.Clear();
            _lastOutfit = current;
        }

        public bool IsTakenOff(EquipmentIndex slot) => _takenOff.ContainsKey(slot);

        // The piece that belongs in this slot, worn or not.
        public EquipmentElement PieceIn(EquipmentIndex slot) =>
            _takenOff.TryGetValue(slot, out EquipmentElement piece) ? piece : _lastOutfit[slot];

        // Takes the given slots off (or puts them back on). Returns the new outfit, or null if nothing changes.
        public Equipment Change(IEnumerable<EquipmentIndex> slots, bool takeOff)
        {
            Equipment next = null;
            foreach (EquipmentIndex slot in slots)
            {
                if (takeOff == IsTakenOff(slot)) continue;
                EquipmentElement piece = PieceIn(slot);
                if (piece.IsEmpty) continue;

                next = next ?? _lastOutfit.Clone();
                if (takeOff)
                {
                    _takenOff[slot] = piece;
                    next[slot] = default(EquipmentElement);
                }
                else
                {
                    _takenOff.Remove(slot);
                    next[slot] = piece;
                }
            }
            if (next != null) _lastOutfit = next;
            return next;
        }
    }
}

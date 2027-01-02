using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace MKVArsenal.Armor
{
    // Knows which items belong to the suit, and how much of it someone is wearing.
    public static class Suit
    {
        // These match the ids in ModuleData/juggernaut_items.xml.
        public static readonly string[] Ids =
        {
            "dagamos_juggernaut_helmet", "dagamos_juggernaut_shoulders", "dagamos_juggernaut_body",
            "dagamos_juggernaut_gloves", "dagamos_juggernaut_boots",
        };

        // 0 = none of the suit, 1 = all five pieces.
        public static float PartWorn(Agent agent)
        {
            if (agent == null || !agent.IsHuman || agent.SpawnEquipment == null)
            {
                return 0f;
            }
            int worn = 0;
            for (EquipmentIndex slot = EquipmentIndex.ArmorItemBeginSlot; slot < EquipmentIndex.ArmorItemEndSlot; slot++)
            {
                string id = agent.SpawnEquipment[slot].Item?.StringId;
                if (id != null && System.Array.IndexOf(Ids, id) >= 0)
                {
                    worn++;
                }
            }
            return worn / (float)Ids.Length;
        }

        public static bool IsComplete(Agent agent) => PartWorn(agent) >= 1f;
    }
}

using System.Reflection;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace HomingProjectiles
{
    // Not a cheat: a safety check for the character models in the inventory and party screens.
    //
    // The game keeps a list (ActionIndexCache) that turns each animation's name into a number.
    // It fills the list once. If that happens before the animations are loaded, every number is -1,
    // meaning "no animation", and characters lose their standing pose until the game restarts.
    // So when a campaign loads, we look the names up again and correct any number that is wrong.
    public static class PoseCheck
    {
        public static void Run()
        {
            int wrong = 0;
            int total = 0;
            foreach (FieldInfo field in typeof(ActionIndexCache).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType != typeof(ActionIndexCache) || field.Name == nameof(ActionIndexCache.act_none))
                {
                    continue;
                }
                total++;
                var stored = (ActionIndexCache)field.GetValue(null);
                ActionIndexCache correct = ActionIndexCache.Create(AnimationName(field.Name));
                if (correct.Index >= 0 && stored.Index != correct.Index)
                {
                    field.SetValue(null, correct);
                    wrong++;
                }
            }

            // One line in the game's log, so a pose problem can be traced later.
            int idle = ActionIndexCache.Create("act_inventory_idle_start").Index;
            Debug.Print($"[HomingProjectiles] Pose check: {wrong} of {total} animation numbers were wrong and got corrected. Idle pose is number {idle}.");
        }

        // Each entry is named after its animation, apart from these three.
        private static string AnimationName(string entry)
        {
            switch (entry)
            {
                case "act_raid_jump": return "act_raid_jump_1";
                case "act_wreckage_death_01": return "act_cutscene_main_hero_battle_death_01";
                case "act_wreckage_death_02": return "act_cutscene_main_hero_battle_death_02";
                default: return entry;
            }
        }
    }
}

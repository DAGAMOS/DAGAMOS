using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace MKVArsenal.Weapons
{
    // What the MK-IV standard does for the troops around it. The game decides which formation has a banner: someone in it
    // must be carrying the banner, and the bonus ends when nobody does. This only adds what our banner gives.
    public static class BannerBonus
    {
        private static BannerEffect _effect;

        public static void Apply(Harmony harmony)
        {
            // The game works out each fighter's speed, reload time and so on here. Ours runs right after ("postfix").
            var ours = new HarmonyMethod(typeof(BannerBonus), nameof(StatsPostfix));
            foreach (string name in new[] { "UpdateDrivenProperties", "InitializeDrivenProperties" })
            {
                harmony.Patch(AccessTools.Method(typeof(AgentDrivenProperties), name) ?? throw new MissingMethodException(name), postfix: ours);
            }
            // The banners that lords own and that you can win in battle. Ours isn't one of them.
            harmony.Patch(AccessTools.Method(typeof(DefaultBannerItemModel), "GetPossibleRewardBannerItems") ?? throw new MissingMethodException("rewards"),
                postfix: new HarmonyMethod(typeof(BannerBonus), nameof(RewardsPostfix)));
        }

        // Gives the item its own effect, so its tooltip tells the truth. The game has no effect for reloading.
        public static void Describe()
        {
            BannerComponent banner = MBObjectManager.Instance?.GetObject<ItemObject>(Ids.Banner)?.BannerComponent;
            if (banner == null)
            {
                return;
            }
            int speed = Settings.Instance?.BannerSpeed ?? 30, reload = Settings.Instance?.BannerReload ?? 30;
            _effect = new BannerEffect("dagamos_mkiv_effect");
            _effect.Initialize("{=!}Faster Reload and Movement",
                $"{{=!}}+{reload}% reload speed and rate of fire, +{speed}% movement speed to troops in your formation.",
                speed / 100f, speed / 100f, speed / 100f, EffectIncrementType.AddFactor);
            AccessTools.PropertySetter(typeof(BannerComponent), nameof(BannerComponent.BannerEffect)).Invoke(banner, new object[] { _effect });
        }

        private static bool Active(Formation formation, out BannerComponent banner)
        {
            banner = formation == null ? null : MissionGameModels.Current?.BattleBannerBearersModel?.GetActiveBanner(formation);
            return banner?.Item?.StringId == Ids.Banner;
        }

        // How many times faster this fighter shoots: 1 without the banner.
        public static float FireRate(Agent agent) => Active(agent.Formation, out _) ? 1f + (Settings.Instance?.BannerReload ?? 30) / 100f : 1f;

        public static void StatsPostfix(AgentDrivenProperties __instance, Agent __0)
        {
            try
            {
                Agent fighter = __0.IsMount ? __0.RiderAgent : __0;
                if (fighter == null || !Active(fighter.Formation, out BannerComponent banner))
                {
                    return;
                }
                float speed = 1f + (Settings.Instance?.BannerSpeed ?? 30) / 100f;
                if (__0.IsMount)
                {
                    __instance.MountSpeed *= speed;
                    return;
                }
                if (banner.BannerEffect == _effect) // otherwise the game has already added its own +30%
                {
                    __instance.MaxSpeedMultiplier *= speed;
                }
                float rate = FireRate(fighter);
                __instance.ReloadSpeed *= rate;
                EquipmentIndex held = fighter.GetPrimaryWieldedItemIndex();
                if (held != EquipmentIndex.None && fighter.Equipment != null && fighter.Equipment[held].CurrentUsageItem?.IsRangedWeapon == true)
                {
                    __instance.ThrustOrRangedReadySpeedMultiplier *= rate; // drawing a bow, aiming, pulling back to throw
                }
            }
            catch (Exception e)
            {
                SubModule.Report("MK-IV standard", e);
            }
        }

        public static void RewardsPostfix(ref IEnumerable<ItemObject> __result) => __result = __result.Where(item => item.StringId != Ids.Banner);
    }
}

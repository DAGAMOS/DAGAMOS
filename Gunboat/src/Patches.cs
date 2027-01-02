using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NavalDLC.Missions.Objects;
using NavalDLC.View;
using NavalDLC;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using Debug = TaleWorlds.Library.Debug;

namespace Gunboat
{
    // Harmony lets a mod run its own code before ("Prefix") or after ("Postfix") one of the game's methods.
    public static class Patches
    {
        public static void Battle(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(MissionShip), "InitForMission"), new HarmonyMethod(typeof(Patches), nameof(BeforeInit)), new HarmonyMethod(typeof(Patches), nameof(AfterInit)));
            harmony.Patch(AccessTools.Method(typeof(MissionShip), "OnFixedTick"), postfix: new HarmonyMethod(typeof(Patches), nameof(AfterFixedTick)));
        }

        // Ports, the shipyard and the campaign map.
        public static void Pictures(Harmony harmony)
        {
            var after = new HarmonyMethod(typeof(Patches), nameof(AfterShipPicture));
            harmony.Patch(AccessTools.Method(typeof(NavalDLCViewHelpers.ShipVisualHelper), "GetShipEntity"), postfix: after);
            harmony.Patch(AccessTools.Method(typeof(NavalDLCViewHelpers.ShipVisualHelper), "GetShipEntityForCampaign"), postfix: after);
        }

        // The list of ships in the naval custom battle.
        public static void CustomBattle(Harmony harmony)
        {
            Type data = AccessTools.TypeByName("NavalDLC.CustomBattle.CustomBattle.NavalCustomBattleData");
            MethodInfo list = data == null ? null : AccessTools.PropertyGetter(data, "ShipHulls");
            if (list == null)
            {
                Debug.Print("[Gunboat] no naval custom battle found"); // that only means one menu doesn't list the gunboat
                return;
            }
            harmony.Patch(list, postfix: new HarmonyMethod(typeof(Patches), nameof(AfterShipList)));
        }

        private static void BeforeInit(MissionShip __instance, object shipAssignment)
        {
            SubModule.Try("Gunboat helm", () =>
            {
                // The ship doesn't know its own kind yet, but its assignment does.
                if (shipAssignment is ShipAssignment assignment && assignment.ShipOrigin?.Hull?.StringId == Ids.Ship)
                {
                    Boat.ClearSpawnPoints(__instance);
                    Boat.MoveHelm(__instance);
                }
            });
        }

        private static void AfterInit(MissionShip __instance)
        {
            if (Boat.IsGunboat(__instance))
            {
                GunboatBehavior.Current?.Add(__instance);
            }
        }

        private static void AfterFixedTick(MissionShip __instance)
        {
            if (Boat.IsGunboat(__instance))
            {
                GunboatBehavior.Current?.Drive(__instance);
            }
        }

        private static void AfterShipPicture(Ship ship, GameEntity __result)
        {
            if (__result != null && ship?.ShipHull?.StringId == Ids.Ship)
            {
                SubModule.Try("Gunboat picture", () => Dress.Put(__result.WeakEntity));
            }
        }

        private static void AfterShipList(ref IEnumerable<ShipHull> __result)
        {
            ShipHull ours = Game.Current?.ObjectManager?.GetObject<ShipHull>(Ids.Ship);
            if (ours != null)
            {
                __result = __result.Concat(new[] { ours });
            }
        }
    }
}

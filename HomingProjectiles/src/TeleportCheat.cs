using System;
using System.Linq;
using HarmonyLib;
using Helpers;
using SandBox.View.Map;
using SandBox.View.Map.Visuals;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;

namespace HomingProjectiles
{
    // Ctrl + left click on the campaign map moves your party there instantly.
    // The game has a hidden version of this for its developers; this follows the same steps,
    // plus checks so you can't land somewhere your party would be stuck.
    public static class TeleportCheat
    {
        public static void Apply(Harmony harmony)
        {
            var method = AccessTools.Method(typeof(MapScreen), "HandleLeftMouseButtonClick")
                         ?? throw new MissingMemberException("This game version has no HandleLeftMouseButtonClick");
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(TeleportCheat), nameof(BeforeMapClick)));

            // The game already uses Left Ctrl + click on a town or party to ask for a parley (a talk),
            // so those clicks arrive at a different method. We take over the ones on towns.
            var parley = AccessTools.Method(typeof(MapScreen), "HandleParleyClick")
                         ?? throw new MissingMemberException("This game version has no HandleParleyClick");
            harmony.Patch(parley, prefix: new HarmonyMethod(typeof(TeleportCheat), nameof(BeforeParleyClick)));
        }

        // Harmony runs this just before the game handles a map click.
        // Returning true lets the normal click happen; false means we dealt with it.
        private static bool BeforeMapClick(MapScreen __instance, MapEntityVisual visualOfSelectedEntity, CampaignVec2 intersectionPoint)
        {
            return !TryTeleport(__instance, visualOfSelectedEntity, intersectionPoint);
        }

        // Towns, castles and villages: teleport. Other parties: let the game's parley happen as usual.
        private static bool BeforeParleyClick(MapScreen __instance, MapEntityVisual visualOfSelectedEntity) =>
            !(visualOfSelectedEntity is SettlementVisual)
            || !TryTeleport(__instance, visualOfSelectedEntity, visualOfSelectedEntity.InteractionPositionForPlayer);

        // Returns true if this was a teleport click, so the game should do nothing more with it.
        private static bool TryTeleport(MapScreen map, MapEntityVisual clicked, CampaignVec2 ground)
        {
            if (Settings.Instance?.Teleport != true || !Keys.IsControlDown())
            {
                return false;
            }
            try
            {
                Teleport(map, clicked, ground);
            }
            catch (Exception e)
            {
                SubModule.Report("Teleport", e);
            }
            return true;
        }

        private static void Teleport(MapScreen map, MapEntityVisual clicked, CampaignVec2 ground)
        {
            MobileParty party = MobileParty.MainParty;
            string problem = WhyNot(map, party);
            if (problem != null)
            {
                Say(problem);
                return;
            }

            // Clicked a town, castle or village? Go to its entrance. Otherwise, to the spot itself.
            Vec2 spot = (clicked is SettlementVisual ? clicked.InteractionPositionForPlayer : ground).ToVec2();
            bool land = NavigationHelper.IsPositionValidForNavigationType(new CampaignVec2(spot, true), MobileParty.NavigationType.Default);
            bool sea = NavigationHelper.IsPositionValidForNavigationType(new CampaignVec2(spot, false), MobileParty.NavigationType.Naval);
            if (!land && !sea)
            {
                Say("Your party can't stand there.");
                return;
            }

            // Where both work (a harbor, say), stay on land or at sea as you are now.
            bool goToSea = sea && (!land || party.IsCurrentlyAtSea);
            if (goToSea && !party.Ships.Any())
            {
                Say("You need a ship to teleport onto water.");
                return;
            }

            var destination = new CampaignVec2(spot, !goToSea);
            party.Position = destination;
            if (party.IsCurrentlyAtSea != goToSea)
            {
                party.ChangeIsCurrentlyAtSeaCheat(); // Switches between marching and sailing.
            }
            party.SetMoveModeHold(); // Forget the old destination, so you don't walk straight back.
            foreach (MobileParty follower in party.AttachedParties) // If you lead an army, bring it along.
            {
                follower.Position = destination;
            }
            map.TeleportCameraToMainParty();
        }

        // Moving your party in the middle of these would break them, so we refuse.
        private static string WhyNot(MapScreen map, MobileParty party)
        {
            if (Hero.MainHero.IsPrisoner)
            {
                return "You can't teleport while you're a prisoner.";
            }
            if (party.MapEvent != null || party.BesiegerCamp != null)
            {
                return "You can't teleport during a battle or siege.";
            }
            if (map.MapState.AtMenu || party.CurrentSettlement != null)
            {
                return "Leave this place first, then teleport.";
            }
            if (party.AttachedTo != null)
            {
                return "Leave the army you're following first, then teleport.";
            }
            if (party.IsInRaftState || party.IsTransitionInProgress || party.IsInNavalAutoTravel)
            {
                return "Wait until your party finishes boarding or sailing.";
            }
            return null;
        }

        private static void Say(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(text, Colors.Yellow));
    }
}

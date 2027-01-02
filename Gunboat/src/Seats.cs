using System.Collections.Generic;
using HarmonyLib;
using NavalDLC.Missions.Objects;
using NavalDLC.Missions.Objects.UsableMachines;
using NavalDLC.Missions.ShipActuators;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Gunboat
{
    // The crew's seats. The game already lets rowers walk to an oar and sit down, so the fishing ship's rowing places move to
    // our seats on the aft deck. Their oars are hidden and always pulled in, so the crew just sits there.
    public static class Seats
    {
        // Same numbers as in tools/gunboat.py. X is the distance from the middle, and the rows go from front to back.
        public const float X = 1.33f;
        public static readonly float[] Rows = { -3.95f, -4.80f, -5.65f, -6.50f };

        // A rower sits down 0.63 m to the side of where they stood, next to the oar's own point.
        private const float Aside = 0.63f, FromOarX = 1.472f, FromOarY = 0.51f;

        private static readonly AccessTools.FieldRef<ShipOarMachine, MissionOar> Oar = AccessTools.FieldRefAccess<ShipOarMachine, MissionOar>("_oar");

        // Runs before the game sets the ship up for battle.
        public static void Place(MissionShip ship)
        {
            // Rowers look back and sit down toward their side. Turned around to look ahead, those from the left fit on the right.
            Place(ship.LeftSideShipOarMachines, 1);
            Place(ship.RightSideShipOarMachines, -1);
        }

        private static void Place(IReadOnlyList<ShipOarMachine> places, int side)
        {
            for (int i = 0; i < places.Count; i++)
            {
                ShipOarMachine place = places[i];
                if (i >= Rows.Length)
                {
                    // More rowing places than seats: nobody may use these.
                    place.SetIsDisabledForAI(true);
                    foreach (StandingPoint point in place.StandingPoints)
                    {
                        point.SetIsDeactivatedSynched(true);
                    }
                    continue;
                }
                float y = Rows[i];
                var frame = new MatrixFrame(new Mat3(new Vec3(-1f, 0f, 0f), new Vec3(0f, -1f, 0f), new Vec3(0f, 0f, 1f)),
                    new Vec3(side * (X - Aside + FromOarX), y + FromOarY, ModelFile.DeckHeight(y)));
                place.GameEntity.SetLocalFrame(ref frame, true);
            }
        }

        // Runs after the setup: starts with the oars already pulled in, so nobody rows in the air for the first seconds.
        public static void PullIn(MissionShip ship)
        {
            var extraction = AccessTools.PropertySetter(typeof(MissionOar), "Extraction");
            foreach (ShipOarMachine place in ship.ShipOarMachines)
            {
                MissionOar oar = Oar(place);
                if (oar != null)
                {
                    oar.SetRetractOars(true);
                    extraction.Invoke(oar, new object[] { 0f });
                }
            }
        }
    }
}

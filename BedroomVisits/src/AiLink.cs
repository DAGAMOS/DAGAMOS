using System;
using System.Linq;
using System.Runtime.CompilerServices;
using AIInfluence.Modding;

namespace BedroomVisits
{
    // The mod also works without AI Influence, so its code is only touched when it is loaded.
    internal static class AiLink
    {
        private static bool _connected;

        public static void Connect()
        {
            if (_connected || !AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "AIInfluence.Modding")) return;
            _connected = Log.Guard("connecting to AI Influence", AiBridge.Register);
        }

        public static void Remember(Visit visit)
        {
            if (_connected) Log.Guard("writing the visit to AI Influence", () => AiBridge.Remember(visit));
        }
    }

    // Everything that talks to AI Influence, using only its official Submod API.
    internal static class AiBridge
    {
        private const string ModId = "BedroomVisits";

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Register()
        {
            AIInfluenceApi.Prompt.RegisterTurnContext(ModId, TurnContext);
            Log.Info("registered with AI Influence " + AIInfluenceApi.ModVersion);
        }

        // What the host is told before each answer. It can run outside the game's main thread, so it only reads.
        private static string TurnContext(PromptTurn turn)
        {
            try
            {
                var visit = Visit.Current;
                if (visit == null || turn == null || !turn.PlayerPresent || turn.Speaker == null
                    || !turn.Speaker.IsHero || turn.Speaker.Id != visit.HostId)
                    return null;
                return "Where you are now: in your own private bedroom in " + visit.Place + ", not in a hall, street or camp. "
                     + "It is " + visit.TimeOfDay + ". The player has come to visit you here, and you let them in. "
                     + "The door is closed and nobody else is in the room, so nobody can overhear you. "
                     + "Around you: " + visit.Room.Look + ". "
                     + "Take the place, the hour and the privacy into account, and react to this visit by your own character and your relationship with the player.";
            }
            catch { return null; }
        }

        // Afterwards the host remembers the visit. Main thread.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Remember(Visit visit)
        {
            if (!AIInfluenceApi.IsReady || AIInfluenceApi.Npcs.Get(visit.HostId) == null) return;
            AIInfluenceApi.Npcs.AddHistoryNote(ModId, visit.HostId,
                "The player visited you in your private bedroom in " + visit.Place + " " + visit.TimeOfDay + ", and has now left.");
        }
    }
}

using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace GiantsOfCalradia
{
    // Small helpers for "is this character a giant?".
    //
    // The game gives every race a number (0 = human, then one per extra race in load order).
    // That number can change when you add or remove other race mods, so we always look it
    // up by our race's name, "giant", instead of saving the number.
    public static class GiantRace
    {
        public const string RaceId = "giant";

        private static int _index = -2; // -2 = not looked up yet, -1 = race not found

        // The giant race number, or -1 if the game didn't load our race file.
        public static int Index
        {
            get
            {
                if (_index == -2)
                {
                    string[] names = FaceGen.GetRaceNames();
                    if (names == null)
                        return -1; // the engine isn't ready yet; try again later
                    _index = Array.IndexOf(names, RaceId);
                }
                return _index;
            }
        }

        public static bool IsAvailable => Index >= 0;

        public static bool IsGiant(BasicCharacterObject character)
            => character != null && IsAvailable && character.Race == Index;

        public static bool IsGiant(Hero hero) => hero != null && IsGiant(hero.CharacterObject);

        public static void MakeGiant(Hero hero)
        {
            if (hero?.CharacterObject != null && IsAvailable)
                hero.CharacterObject.Race = Index;
        }
    }

    // A thread-safe list of which heroes are giants, for other mods (like our AI Influence
    // add-on) that may ask from a background thread, where touching game objects isn't safe.
    // The campaign behavior refreshes it on the main thread whenever something changes.
    public static class GiantRegistry
    {
        private static volatile HashSet<string> _giantIds = new HashSet<string>();
        private static volatile Dictionary<string, string> _names = new Dictionary<string, string>();
        private static volatile string _playerId = "main_hero";

        public static bool IsGiant(string heroId) => heroId != null && _giantIds.Contains(heroId);

        public static bool IsPlayerGiant => _giantIds.Contains(_playerId);

        public static string PlayerId => _playerId;

        public static IReadOnlyCollection<string> GiantIds => _giantIds;

        // The giant's name as the game shows it, or null.
        public static string NameOf(string heroId)
            => heroId != null && _names.TryGetValue(heroId, out string name) ? name : null;

        // Fired on the main thread after the list changes.
        public static event Action Changed;

        internal static void Publish(IDictionary<string, string> idsAndNames, string playerId)
        {
            _names = new Dictionary<string, string>(idsAndNames);
            _giantIds = new HashSet<string>(idsAndNames.Keys);
            if (!string.IsNullOrEmpty(playerId))
                _playerId = playerId;
            Changed?.Invoke();
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace GiantsOfCalradia
{
    // Runs during a campaign and remembers who is a giant.
    //
    // Why this is needed: the game does NOT store a hero's race in the save file. When you load
    // a save, every hero comes back as a plain human. (This is the "lost my race after loading"
    // bug that race mods have to work around.) So we keep our own list of giant heroes in the
    // save, and put the giant race back on them as soon as the save finishes loading.
    //
    // A nice side effect: if you ever remove this mod, nothing is left behind in your save.
    // Your giants simply load as humans.
    public class GiantsCampaignBehavior : CampaignBehaviorBase
    {
        // Saved with the game: the string ids of every giant hero (alive or dead).
        private List<string> _giantHeroIds = new List<string>();

        // False between "save data read" and "giant race put back", so a half-loaded
        // campaign (where everyone still looks human) can't wipe our list.
        private bool _restored = true;

        public override void RegisterEvents()
        {
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, _ => Restore());
            CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, _ => Refresh());
            // Fires when you finish the face/body editor (character creation or the barber),
            // which is where you pick the giant race.
            CampaignEvents.OnPlayerBodyPropertiesChangedEvent.AddNonSerializedListener(this, Refresh);
            CampaignEvents.HeroCreated.AddNonSerializedListener(this, OnHeroCreated);
            CampaignEvents.OnBeforeSaveEvent.AddNonSerializedListener(this, Refresh);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, Refresh);
        }

        public override void SyncData(IDataStore dataStore)
        {
            if (dataStore.IsLoading)
                _restored = false;
            dataStore.SyncData("GiantsOfCalradia_GiantHeroIds", ref _giantHeroIds);
            if (_giantHeroIds == null)
                _giantHeroIds = new List<string>();
        }

        // After loading: turn every hero on our list back into a giant.
        private void Restore()
        {
            if (!GiantRace.IsAvailable)
            {
                Log("the giant race is not loaded; giants will look human this session.");
                _restored = true;
                return;
            }

            int restored = 0;
            foreach (string id in _giantHeroIds)
            {
                Hero hero = Hero.Find(id);
                if (hero == null)
                    continue;
                GiantRace.MakeGiant(hero);
                restored++;
            }
            _restored = true;
            Refresh();
            if (restored > 0)
                Log($"restored {restored} giant(s) from the save.");
        }

        // Rebuild the list from the heroes who are giants right now.
        private void Refresh()
        {
            if (!_restored || !GiantRace.IsAvailable || Campaign.Current == null)
                return;

            var giants = new Dictionary<string, string>();
            foreach (Hero hero in Hero.AllAliveHeroes.Concat(Hero.DeadOrDisabledHeroes))
            {
                if (GiantRace.IsGiant(hero))
                    giants[hero.StringId] = hero.Name?.ToString() ?? hero.StringId;
            }
            _giantHeroIds = giants.Keys.ToList();
            GiantRegistry.Publish(giants, Hero.MainHero?.StringId);
        }

        // A new hero appeared. If it's a newborn with a giant parent, make it a giant too.
        private void OnHeroCreated(Hero hero, bool isBornNaturally)
        {
            if (!isBornNaturally || !Settings.Current.ChildrenInheritGiantBlood)
                return;
            if (GiantRace.IsGiant(hero.Mother) || GiantRace.IsGiant(hero.Father))
            {
                GiantRace.MakeGiant(hero);
                Refresh();
            }
        }

        private static void Log(string text)
            => Debug.Print("[GiantsOfCalradia] " + text);
    }
}

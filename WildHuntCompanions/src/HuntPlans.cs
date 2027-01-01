using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace WildHuntCompanions
{
    // Remembers who agreed to hunt with you, starts the hunt, and lets characters propose one.
    internal sealed class HuntPlans : CampaignBehaviorBase
    {
        private const float PartyDays = 5f;     // how long someone in your party keeps the promise
        private const float OthersDays = 1f;    // others have things to do
        private const float ProposalLasts = 4f; // a proposer who never got to talk gives up

        // Saved with your campaign.
        private string _guestId = "";
        private float _guestUntil;
        private string _proposerId = "";
        private float _proposerUntil;
        private float _nextProposal;
        private float _nextHuntHere;

        // Not saved.
        private sealed class Talk { public bool Player, Npc, Replied; }
        private readonly ConcurrentDictionary<string, Talk> _talks = new ConcurrentDictionary<string, Talk>();
        private string _lastTalk;
        private bool _askAboutGuest;
        private string _startWith;
        private HuntReport _report;
        private bool _asking;

        public static HuntPlans Current => Campaign.Current?.GetCampaignBehavior<HuntPlans>();

        public string GuestId => _guestId;
        public string ProposerId => _proposerId;
        public bool HasGuest => !string.IsNullOrEmpty(_guestId);

        private static float Now => (float)CampaignTime.Now.ToDays;

        public override void RegisterEvents() =>
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, () => Log.Guard("daily plans", DailyTick));

        public override void SyncData(IDataStore store)
        {
            store.SyncData("whc_guest", ref _guestId);
            store.SyncData("whc_guest_until", ref _guestUntil);
            store.SyncData("whc_proposer", ref _proposerId);
            store.SyncData("whc_proposer_until", ref _proposerUntil);
            store.SyncData("whc_next_proposal", ref _nextProposal);
            store.SyncData("whc_next_here", ref _nextHuntHere);
            _guestId = _guestId ?? "";
            _proposerId = _proposerId ?? "";
        }

        // ===== Conversations =====

        public bool TalkedAboutHunt(string id) => _talks.TryGetValue(id, out Talk t) && (t.Player || t.Npc);

        public void NotePlayerLine(string id, bool hunt)
        {
            if (Guests.Find(id) == null) return;
            Talk t = _talks.GetOrAdd(id, _ => new Talk());
            t.Replied = true;
            t.Player |= hunt;
            _lastTalk = id;
        }

        public void NoteNpcLine(string id, bool hunt)
        {
            if (!hunt || Guests.Find(id) == null) return;
            _talks.GetOrAdd(id, _ => new Talk()).Npc = true;
        }

        // The AI decided to come along.
        public void Accept(string id)
        {
            Hero hero = Guests.Find(id);
            if (HasGuest || Guests.WhyNot(hero) != null) return;
            SetGuest(hero);
            _askAboutGuest = true;
            Log.Show(hero.Name + " agrees to go hunting with you. You can set out once you are back on the map.");
        }

        public void Decline(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            _talks.TryRemove(id, out _);
            if (_proposerId == id) _proposerId = "";
        }

        private void SetGuest(Hero hero)
        {
            _guestId = hero.StringId;
            _guestUntil = Now + (Guests.InPlayerParty(hero) ? PartyDays : OthersDays);
            if (_proposerId == hero.StringId) _proposerId = "";
            _talks.Clear();
        }

        private void ClearGuest()
        {
            _guestId = "";
            _askAboutGuest = false;
        }

        // ===== On the campaign map =====

        public void MapTick() => Log.Guard("planning a hunt", Tick);

        private void Tick()
        {
            if (_report != null)
            {
                HuntReport report = _report;
                _report = null;
                Hero guest = Guests.Find(report.GuestId);
                if (guest != null && guest.IsAlive) AiBridge.Remember(guest, report);
            }

            if (_asking || Mission.Current != null || PlayerEncounter.Current != null
                || MobileParty.MainParty == null || MobileParty.MainParty.CurrentSettlement != null
                || Campaign.Current.ConversationManager.IsConversationInProgress
                || InformationManager.IsAnyInquiryActive())
                return;

            if (_startWith != null)
            {
                string animal = _startWith;
                _startWith = null;
                StartHere(animal);
                return;
            }

            if (HasGuest)
            {
                _talks.Clear();
                if (_askAboutGuest)
                {
                    _askAboutGuest = false;
                    Ask(Guests.Find(_guestId), agreed: true);
                }
                return;
            }

            if (_talks.IsEmpty) return;
            string id = _lastTalk;
            Talk talk = null;
            if (id != null) _talks.TryGetValue(id, out talk);
            _talks.Clear();
            bool unclear = talk != null && ((talk.Player && talk.Npc) || (talk.Replied && id == _proposerId));
            Hero hero = Guests.Find(id);
            if (unclear && Settings.Current.InvitesEnabled && Settings.Current.AskWhenUnclear && Guests.WhyNot(hero) == null)
                Ask(hero, agreed: false);
        }

        private void Ask(Hero hero, bool agreed)
        {
            if (Guests.WhyNot(hero) != null) { ClearGuest(); return; }

            string why = null;
            LocalGame.Animal game = null;
            if (!Guests.IsNear(hero)) why = hero.Name + " is too far away.";
            else if (Hero.MainHero.IsWounded) why = "You are wounded.";
            else if (MobileParty.MainParty.IsCurrentlyAtSea) why = "You are at sea.";
            else if (Now < _nextHuntHere) why = "The animals here have been scared off. Try again tomorrow, or find a hunting ground.";
            else if ((game = LocalGame.Here()) == null) why = "No game lives here. Try a plain, a forest, a steppe or a desert.";

            int days = (int)(Guests.InPlayerParty(hero) ? PartyDays : OthersDays);
            var options = new List<InquiryElement>
            {
                new InquiryElement("now", game == null ? "Hunt here now" : "Hunt here now (" + game.Plural + ")", null, why == null, why ?? ""),
                new InquiryElement("later", "Ride together to a hunting ground", null, true,
                    hero.Name + " joins the next hunt you start within " + days + (days == 1 ? " day." : " days.")),
                new InquiryElement("no", agreed ? "Call it off" : "No hunt", null, true, "")
            };
            string text = agreed
                ? hero.Name + " is ready to hunt with you. Where do you want to go?"
                : "You talked about hunting with " + hero.Name + ". Did you agree to go together?";

            _asking = true;
            Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
            MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
                "Hunting with " + hero.Name, text, options, false, 1, 1, "Done", "",
                chosen => Chosen(hero, chosen?.FirstOrDefault()?.Identifier as string, game?.ItemId), null), true);
        }

        private void Chosen(Hero hero, string choice, string animal)
        {
            _asking = false;
            if (choice == "now" || choice == "later")
            {
                SetGuest(hero);
                if (choice == "now") _startWith = animal;
                else Log.Show(hero.Name + " will join the next hunt you start.");
                return;
            }
            ClearGuest();
            if (_proposerId == hero.StringId) _proposerId = "";
        }

        private void StartHere(string animal)
        {
            // Wild Hunt's own public command: the same hunt as at a hunting ground, where the party stands.
            string message = WildHunt.HuntCommands.Start(new List<string> { animal });
            Log.Info(message);
            // On success the command answers like "Wild Hunt: 1x4 wildhunt_hare in battle_terrain_x".
            bool started = Mission.Current != null || System.Text.RegularExpressions.Regex.IsMatch(message ?? "", @" \d+x\d+ ");
            if (started) _nextHuntHere = Now + 1f;
            else Log.Show("The hunt could not start here. " + message);
        }

        // ===== Called from the hunt =====

        // The guest for the hunt that is starting, or null. The promise is used up.
        public Hero TakeGuest()
        {
            if (!HasGuest) return null;
            Hero hero = Guests.Find(_guestId);
            if (Guests.WhyNot(hero) != null || !Guests.IsNear(hero))
            {
                if (hero != null) Log.Show(hero.Name + " could not make it to the hunt.");
                hero = null;
            }
            ClearGuest();
            return hero;
        }

        public void Finished(HuntReport report) => _report = report;

        // ===== Once a day =====

        private void DailyTick()
        {
            if (HasGuest && Now > _guestUntil)
            {
                Hero guest = Guests.Find(_guestId);
                if (guest != null) Log.Show(guest.Name + " could not wait any longer for the hunt.");
                ClearGuest();
            }
            if (_proposerId != "" && Now > _proposerUntil)
            {
                AiBridge.CancelProposal(_proposerId);
                _proposerId = "";
            }

            Settings settings = Settings.Current;
            if (!settings.InvitesEnabled || !settings.ProposalsEnabled) return;
            if (_nextProposal <= 0f) { _nextProposal = NextProposal(settings); return; }
            if (Now < _nextProposal || HasGuest || _proposerId != "" || Hero.MainHero.IsPrisoner
                || Hero.MainHero.IsWounded || MobileParty.MainParty.IsCurrentlyAtSea || MobileParty.MainParty.Army != null)
                return;

            LocalGame.Animal game = LocalGame.Here();
            if (game == null) return; // nothing to hunt here: wait for a better day
            foreach (Hero hero in Guests.Proposers())
            {
                if (AiBridge.RequestProposal(hero, game.Plural, out bool busy))
                {
                    _proposerId = hero.StringId;
                    _proposerUntil = Now + ProposalLasts;
                    _nextProposal = NextProposal(settings);
                    return;
                }
                if (busy) return; // someone else is on the way to the player: try tomorrow
            }
        }

        private static float NextProposal(Settings settings) =>
            Now + settings.ProposalDays * MBRandom.RandomFloatRanged(0.6f, 1.4f);
    }
}

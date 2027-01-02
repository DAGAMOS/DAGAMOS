// SubModule.cs: the "front door" of our mod.
// Bannerlord creates one SubModule object when the game starts and calls its methods
// at key moments (game loading, every frame, campaign starting...). We override the ones we need.
//
// The flow for one NPC line:
//   AI Influence says "NPC spoke"  ->  OnNpcSpoke opens the panel with a "Generate replies" button
//   -> you press it  ->  Generate copies the context and shows "Thinking..."
//   -> a background task asks Player2 for options  ->  the answer is queued
//   -> OnApplicationTick (next frame, main thread) puts the options on screen
//   -> you click one  ->  OnOptionSelected sends it (scene) or copies it (dialogue window).
//
// Conversation starters: press Ctrl+G to get openers for whoever
// you're facing: a greeting for someone new, or a way to pick a past conversation back up.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using AIInfluence.Modding;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ScreenSystem;

namespace PlayerReplyOptions
{
    public class SubModule : MBSubModuleBase
    {
        // Our id for every AI Influence API call. Must stay the same forever.
        public const string ModId = "player_reply_options";

        // How many options to ask for (MCM setting, at least 4).
        private static int OptionCount => Settings.Current.OptionCount;

        private static ReplyOptionsLayer _layer;

        // Work finished in the background, waiting to be applied on the main thread.
        private static readonly ConcurrentQueue<Action> MainThreadQueue = new ConcurrentQueue<Action>();

        // Our own short log of each conversation (one per person), used when AI Influence has no history for them.
        // Key: hero id for heroes, name for town residents.
        private static readonly Dictionary<string, List<string>> OwnLogs = new Dictionary<string, List<string>>();
        private static string _currentLogKey;

        // Each request gets a number; if a newer NPC line arrives, older answers are ignored.
        private static int _requestId;

        // Where the current conversation happens, and with whom.
        private static TalkPlace _place;
        private static string _speakerName;

        // What the Generate button will do: answer this NPC line, or open a conversation with this person.
        private static NpcLine _pendingLine;
        private static TalkTarget _pendingStarter;

        // The last NPC who spoke to us, for conversation starters.
        private static TalkTarget _lastSpeaker;

        private float _heartbeatTimer;
        private bool _wasInConversation;

        // Where the panel was opened, so we can close it when you leave.
        private static Mission _openedInMission;
        private static bool _openedInConversation;

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            // Subscribe once, here, as the API docs ask.
            AIInfluenceApi.Events.NpcSpoke += OnNpcSpoke;
            AIInfluenceApi.Events.PlayerSpoke += OnPlayerSpoke;
        }

        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            base.OnGameStart(game, starter);
            OwnLogs.Clear();
            if (_layer == null)
            {
                _layer = new ReplyOptionsLayer();
                _layer.ViewModel.OnGenerateRequested = Generate;
                ScreenManager.AddGlobalLayer(_layer, true);   // focusable, so you can type in the direction box
                ScreenManager.TryLoseFocus(_layer.Layer);       // ...but only when you click it
            }
            _layer.ViewModel.IsVisible = false;
            Settings c = Settings.Current;
            Say($"Player Reply Options loaded (AI Influence API v{AIInfluenceApi.Version}). " +
                $"{Settings.Describe(c.StarterMod, c.StarterKey)}: conversation starters, {Settings.Describe(c.HideMod, c.HideKey)}: hide panel. Settings in Mod Options.");
        }

        public override void OnGameEnd(Game game)
        {
            base.OnGameEnd(game);
            if (_layer != null) _layer.ViewModel.IsVisible = false;
        }

        // Runs every frame on the main thread.
        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);
            while (MainThreadQueue.TryDequeue(out Action work))
            {
                try { work(); }
                catch (Exception e) { Say("[Reply Options] Error: " + e.Message); }
            }

            Settings cfg = Settings.Current;
            bool typing = _layer != null && _layer.ViewModel.IsTyping;   // don't fire hotkeys while typing a direction

            // Hide hotkey (Ctrl+H by default).
            if (!typing && _layer != null && _layer.ViewModel.IsVisible && Settings.Pressed(cfg.HideMod, cfg.HideKey))
                HidePanel();

            // Generate hotkey (Ctrl+R by default): same as the Generate button. If the panel is closed
            // (for example "Show panel when an NPC speaks" is off), it opens it for the last NPC line first.
            if (!typing && _layer != null && Settings.Pressed(cfg.GenerateMod, cfg.GenerateKey))
            {
                if (!_layer.ViewModel.IsVisible && _pendingLine != null)
                    OpenWaiting($"Reply to {_pendingLine.SpeakerName}", $"{_pendingLine.SpeakerName} is waiting for your answer.", "Generate replies", clearGuidance: true);
                if (_layer.ViewModel.IsVisible && _layer.ViewModel.CanGenerate)
                    Generate();
            }

            // When a conversation window opens, note when you last talked to this person, before
            // AI Influence counts the new talk (used for "last time they talked: 12 days ago").
            bool inConv = Campaign.Current?.ConversationManager?.IsConversationInProgress ?? false;
            if (inConv && !_wasInConversation)
            {
                try { ContextBuilder.DescribeLastTalk(Campaign.Current.ConversationManager.OneToOneConversationHero, null, isNewConversation: true); }
                catch (Exception) { }
            }
            _wasInConversation = inConv;

            // Close the panel by itself when the conversation or scene it belongs to is over.
            if (_layer != null && _layer.ViewModel.IsVisible && ContextEnded())
                HidePanel();

            // Conversation starters hotkey (Ctrl+G by default).
            if (!typing && Campaign.Current != null && _layer != null && Settings.Pressed(cfg.StarterMod, cfg.StarterKey))
                RequestStarters();

            // Player2 heartbeat, about once a minute, in the background.
            _heartbeatTimer += dt;
            if (_heartbeatTimer >= 60f)
            {
                _heartbeatTimer = 0f;
                Task.Run(() => Player2Client.Health());
            }
        }

        // AI Influence: an NPC line was delivered.
        private static void OnNpcSpoke(NpcLine line)
        {
            if (!line.PlayerPresent) return;
            string key = line.SpeakerIsHero ? line.SpeakerId : line.SpeakerName;
            Remember(key, $"{line.SpeakerName}: {line.Text}");
            if (line.AddressedId == "main_hero") _currentLogKey = key;

            // Only offer replies when the NPC is talking to us.
            if (line.AddressedId != "main_hero" || _layer == null) return;

            _place = line.Place;
            _speakerName = line.SpeakerName;
            _lastSpeaker = new TalkTarget
            {
                Name = line.SpeakerName,
                Hero = line.SpeakerIsHero ? Hero.Find(line.SpeakerId) : null,
                Place = line.Place,
            };

            _pendingLine = line;
            _pendingStarter = null;
            Settings cfg = Settings.Current;
            if (!cfg.AutoShowPanel)
            {
                // Panel stays closed; if it was open, just reset it for the new line.
                if (_layer.ViewModel.IsVisible)
                    OpenWaiting($"Reply to {line.SpeakerName}", $"{line.SpeakerName} is waiting for your answer.", "Generate replies", clearGuidance: true);
                return;
            }

            // Open the panel with a "Generate replies" button and wait for you (or generate right away if set in MCM).
            OpenWaiting($"Reply to {line.SpeakerName}", $"{line.SpeakerName} is waiting for your answer.", "Generate replies", clearGuidance: true);
            if (cfg.AutoGenerate) Generate();
        }

        // Ctrl+G: open the panel for openers, again waiting for the button.
        private static void RequestStarters()
        {
            TalkTarget target = StarterTarget.Find(_lastSpeaker);
            if (target == null)
            {
                Say("[Reply Options] Nobody to talk to. Stand near someone or open a conversation first.");
                return;
            }
            _place = target.Place;
            _speakerName = target.Name;
            _pendingStarter = target;
            _pendingLine = null;
            OpenWaiting($"Talk to {target.Name}", "Start a conversation or pick one back up.", "Generate openers", clearGuidance: false);
        }

        // Shows the panel with the Generate button and no options yet.
        private static void OpenWaiting(string title, string subtitle, string buttonLabel, bool clearGuidance)
        {
            _requestId++;   // drop any older answer still on its way
            ReplyOptionsVM vm = _layer.ViewModel;
            vm.Options.Clear();
            vm.Title = title;
            vm.Subtitle = subtitle;
            vm.Status = "";
            vm.GenerateLabel = buttonLabel;
            vm.CanGenerate = true;
            if (clearGuidance) vm.Guidance = "";
            vm.ApplySettings(Settings.Current);
            vm.IsVisible = true;
            RememberWhereOpened();
        }

        // The Generate button: replies or openers, depending on how the panel was opened.
        private static void Generate()
        {
            _layer.StopTyping();
            string guidance = _layer.ViewModel.Guidance?.Trim();
            ConversationSnapshot snapshot;
            string thinking;
            if (_pendingStarter != null)
            {
                snapshot = ReplyGenerator.TakeStarterSnapshot(_pendingStarter, LogFor(_pendingStarter.Hero?.StringId ?? _pendingStarter.Name), OptionCount);
                thinking = "Thinking of conversation starters...";
            }
            else if (_pendingLine != null)
            {
                snapshot = ReplyGenerator.TakeSnapshot(_pendingLine, LogFor(_pendingLine.SpeakerIsHero ? _pendingLine.SpeakerId : _pendingLine.SpeakerName), OptionCount);
                thinking = "Thinking of replies...";
            }
            else return;

            snapshot.Guidance = string.IsNullOrEmpty(guidance) ? null : guidance;
            ShowOptions(snapshot, thinking);
        }

        // Shows the "thinking" state, asks Player2 in the background,
        // then fills in the options on the main thread.
        private static void ShowOptions(ConversationSnapshot snapshot, string thinking)
        {
            int myId = ++_requestId;
            ReplyOptionsVM vm = _layer.ViewModel;
            vm.Options.Clear();
            vm.Status = thinking;
            vm.GenerateLabel = "Thinking...";
            vm.CanGenerate = false;

            Task.Run(() =>
            {
                List<ReplyOption> options = null;
                string error = null;
                try { options = ReplyGenerator.Generate(snapshot); }
                catch (Exception e) { error = e.Message; }

                MainThreadQueue.Enqueue(() =>
                {
                    if (myId != _requestId) return;   // something newer happened meanwhile
                    vm.CanGenerate = true;            // the button stays, to try again
                    vm.GenerateLabel = "Generate again";
                    if (error != null) { vm.Status = "Couldn't get options: " + error; return; }

                    int n = 1;
                    foreach (ReplyOption o in options)
                        vm.Options.Add(new ReplyOptionVM(n++, o.Tone, o.Text, OnOptionSelected));
                    vm.Status = "Click a reply to copy it, then paste it with Ctrl+V.";
                });
            });
        }

        // AI Influence: the player said something. Hide the options until the NPC answers.
        private static void OnPlayerSpoke(PlayerLine line)
        {
            if (_currentLogKey != null) Remember(_currentLogKey, $"Player: {line.Text}");
            if (_layer != null) HidePanel();
        }

        // True when you've left the place where the panel was opened:
        // a different scene (or back to the map), or the dialogue window closed.
        // (If it was opened on the map outside any conversation, use X or Ctrl+H.)
        private static void RememberWhereOpened()
        {
            _openedInMission = Mission.Current;
            _openedInConversation = Campaign.Current?.ConversationManager?.IsConversationInProgress ?? false;
        }

        private static bool ContextEnded()
        {
            if (Mission.Current != _openedInMission) return true;
            bool inConversation = Campaign.Current?.ConversationManager?.IsConversationInProgress ?? false;
            return _openedInConversation && !inConversation;
        }

        private static void HidePanel()
        {
            _requestId++;   // ignore any answer still on its way
            _pendingLine = null;
            _pendingStarter = null;
            _layer.ViewModel.IsVisible = false;
        }

        // You clicked an option card: copy it so you can edit before sending.
        private static void OnOptionSelected(string text)
        {
            Input.SetClipboardText(text);
            _layer.ViewModel.Status = "Copied! Paste it with Ctrl+V, edit if you like, and send.";
        }

        private static string[] LogFor(string key) =>
            key != null && OwnLogs.TryGetValue(key, out var log) ? log.ToArray() : new string[0];

        private static void Remember(string key, string entry)
        {
            if (key == null) return;
            if (!OwnLogs.TryGetValue(key, out var log)) OwnLogs[key] = log = new List<string>();
            log.Add(entry);
            if (log.Count > 30) log.RemoveAt(0);
        }

        // Shows a message in the bottom-left message log.
        private static void Say(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(text, Color.FromUint(0xFF8FD3FF)));
    }
}

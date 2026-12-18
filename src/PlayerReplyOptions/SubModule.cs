// SubModule.cs: the "front door" of our mod.
// Bannerlord creates one SubModule object when the game starts and calls its methods
// at key moments (game loading, every frame, campaign starting...). We override the ones we need.
//
// The flow for one NPC line:
//   AI Influence says "NPC spoke"  ->  OnNpcSpoke copies the context and shows "Thinking..."
//   -> a background task asks Player2 for options  ->  the answer is queued
//   -> OnApplicationTick (next frame, main thread) puts the options on screen
//   -> you click one  ->  OnOptionSelected sends it (scene) or copies it (dialogue window).

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using AIInfluence.Modding;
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

        // How many options to ask for (at least 4). Becomes a setting in step 4.
        private const int OptionCount = 4;

        private static ReplyOptionsLayer _layer;

        // Work finished in the background, waiting to be applied on the main thread.
        private static readonly ConcurrentQueue<Action> MainThreadQueue = new ConcurrentQueue<Action>();

        // Our own short log of the conversation, used when AI Influence has no history for the speaker.
        private static readonly List<string> OwnLog = new List<string>();

        // Each request gets a number; if a newer NPC line arrives, older answers are ignored.
        private static int _requestId;

        // Where the current conversation happens, and with whom.
        private static TalkPlace _place;
        private static string _speakerName;

        private float _heartbeatTimer;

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
            OwnLog.Clear();
            if (_layer == null)
            {
                _layer = new ReplyOptionsLayer();
                ScreenManager.AddGlobalLayer(_layer, false);
            }
            _layer.ViewModel.IsVisible = false;
            Say($"Player Reply Options loaded (AI Influence API v{AIInfluenceApi.Version}).");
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
            Remember($"{line.SpeakerName}: {line.Text}");

            // Only offer replies when the NPC is talking to us.
            if (line.AddressedId != "main_hero" || _layer == null) return;

            _place = line.Place;
            _speakerName = line.SpeakerName;
            int myId = ++_requestId;

            // 1) Main thread: copy what we need and show the "thinking" state.
            ConversationSnapshot snapshot = ReplyGenerator.TakeSnapshot(line, OwnLog.ToArray(), OptionCount);
            ReplyOptionsVM vm = _layer.ViewModel;
            vm.Options.Clear();
            vm.Title = $"Reply to {line.SpeakerName}";
            vm.Status = "Thinking of replies...";
            vm.IsVisible = true;

            // 2) Background: ask Player2. 3) Back on main thread: show results.
            Task.Run(() =>
            {
                List<ReplyOption> options = null;
                string error = null;
                try { options = ReplyGenerator.Generate(snapshot); }
                catch (Exception e) { error = e.Message; }

                MainThreadQueue.Enqueue(() =>
                {
                    if (myId != _requestId) return;   // a newer line arrived meanwhile
                    if (error != null) { vm.Status = "Couldn't get replies: " + error; return; }

                    int n = 1;
                    foreach (ReplyOption o in options)
                        vm.Options.Add(new ReplyOptionVM(n++, o.Tone, o.Text, OnOptionSelected));
                    vm.Status = _place == TalkPlace.SceneCircle
                        ? "Click a reply to say it."
                        : "Click a reply to copy it, then paste it with Ctrl+V and send.";
                });
            });
        }

        // AI Influence: the player said something. Hide the options until the NPC answers.
        private static void OnPlayerSpoke(PlayerLine line)
        {
            Remember($"Player: {line.Text}");
            _requestId++;
            if (_layer != null) _layer.ViewModel.IsVisible = false;
        }

        // You clicked an option.
        private static void OnOptionSelected(string text)
        {
            if (_place == TalkPlace.SceneCircle && AIInfluenceApi.Scene.SubmitPlayerLine(ModId, text))
            {
                _layer.ViewModel.IsVisible = false;
                return;
            }

            // Dialogue window (or the scene call failed): copy it for pasting.
            Input.SetClipboardText(text);
            _layer.ViewModel.Status = "Copied! Paste it with Ctrl+V and send.";
            Say($"[Reply Options] Copied your reply to {_speakerName}.");
        }

        private static void Remember(string entry)
        {
            OwnLog.Add(entry);
            if (OwnLog.Count > 30) OwnLog.RemoveAt(0);
        }

        // Shows a message in the bottom-left message log.
        private static void Say(string text) =>
            InformationManager.DisplayMessage(new InformationMessage(text, Color.FromUint(0xFF8FD3FF)));
    }
}

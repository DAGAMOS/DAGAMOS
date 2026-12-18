// OptionsPanel.cs: the on-screen panel with the reply options.
//
// Bannerlord's UI system ("Gauntlet") splits a screen into two parts:
//   - a layout file (GUI/Prefabs/PlayerReplyOptionsPanel.xml) that says what it looks like, and
//   - a "ViewModel" class (below) that holds the data. Properties marked [DataSourceProperty]
//     are what the layout file reads, and methods named Execute... are what buttons call.

using System;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace PlayerReplyOptions
{
    // One clickable option.
    public class ReplyOptionVM : ViewModel
    {
        private readonly Action<string> _onSelect;
        public ReplyOptionVM(int number, string tone, string text, Action<string> onSelect)
        {
            _onSelect = onSelect;
            Text = text;
            Label = string.IsNullOrEmpty(tone) ? $"{number}." : $"{number}. [{tone}]";
        }

        [DataSourceProperty] public string Label { get; }
        [DataSourceProperty] public string Text { get; }

        // Called by the button in the layout file (Command.Click="ExecuteSelect").
        public void ExecuteSelect() => _onSelect(Text);
    }

    // The whole panel.
    public class ReplyOptionsVM : ViewModel
    {
        private bool _isVisible;
        private string _status = "";
        private string _title = "";

        [DataSourceProperty] public MBBindingList<ReplyOptionVM> Options { get; } = new MBBindingList<ReplyOptionVM>();

        [DataSourceProperty]
        public bool IsVisible
        {
            get => _isVisible;
            set { if (value != _isVisible) { _isVisible = value; OnPropertyChangedWithValue(value); } }
        }

        // "Thinking...", error messages, or the hint about pasting.
        [DataSourceProperty]
        public string Status
        {
            get => _status;
            set { if (value != _status) { _status = value; OnPropertyChangedWithValue(value); } }
        }

        [DataSourceProperty]
        public string Title
        {
            get => _title;
            set { if (value != _title) { _title = value; OnPropertyChangedWithValue(value); } }
        }

        // Called by the close (X) button.
        public void ExecuteClose() => IsVisible = false;

        // Shows the "Generate replies" button (before you've asked for options).
        private bool _canGenerate;
        [DataSourceProperty]
        public bool CanGenerate
        {
            get => _canGenerate;
            set { if (value != _canGenerate) { _canGenerate = value; OnPropertyChangedWithValue(value); } }
        }
        public Action OnGenerateRequested;
        public void ExecuteGenerate() => OnGenerateRequested?.Invoke();

        // Called by the "New topic" button: asks for conversation starters instead of replies.
        public Action OnStartersRequested;
        public void ExecuteStarters() => OnStartersRequested?.Invoke();
    }

    // A "global layer" sits on top of every screen, so the panel shows both in the
    // dialogue window and in scenes (towns, castles) without us touching AI Influence's UI.
    public class ReplyOptionsLayer : GlobalLayer
    {
        public ReplyOptionsVM ViewModel { get; } = new ReplyOptionsVM();
        private readonly GauntletLayer _gauntlet;
        private bool _wasVisible;

        public ReplyOptionsLayer()
        {
            _gauntlet = new GauntletLayer("PlayerReplyOptions", 4000);
            _gauntlet.LoadMovie("PlayerReplyOptionsPanel", ViewModel);
            _gauntlet.InputRestrictions.ResetInputRestrictions();
            Layer = _gauntlet;
        }

        protected override void OnLateTick(float dt)
        {
            base.OnLateTick(dt);
            // Only take mouse clicks while the panel is open, so we never get in the game's way.
            // We never take the keyboard: you can still type in AI Influence's box.
            if (ViewModel.IsVisible != _wasVisible)
            {
                _wasVisible = ViewModel.IsVisible;
                if (_wasVisible) _gauntlet.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
                else _gauntlet.InputRestrictions.ResetInputRestrictions();
            }
        }
    }
}

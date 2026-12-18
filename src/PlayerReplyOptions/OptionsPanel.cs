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
            Number = number.ToString();
            Tone = (tone ?? "").ToUpperInvariant();
            Text = text;
        }

        [DataSourceProperty] public string Number { get; }
        [DataSourceProperty] public string Tone { get; }
        [DataSourceProperty] public bool HasTone => !string.IsNullOrEmpty(Tone);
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
            set
            {
                value = value ?? "";
                if (value == _status) return;
                _status = value;
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(HasStatus));
            }
        }
        [DataSourceProperty] public bool HasStatus => !string.IsNullOrEmpty(_status);

        // Small line under the title: "Lord X is waiting for your answer."
        private string _subtitle = "";
        [DataSourceProperty]
        public string Subtitle
        {
            get => _subtitle;
            set { if (value != _subtitle) { _subtitle = value ?? ""; OnPropertyChangedWithValue(value); } }
        }

        // True while you are typing in the direction box (lights up its border).
        private bool _isTyping;
        [DataSourceProperty]
        public bool IsTyping
        {
            get => _isTyping;
            set
            {
                if (value == _isTyping) return;
                _isTyping = value;
                OnPropertyChangedWithValue(value);
                OnPropertyChanged(nameof(DirectionHint));
            }
        }
        [DataSourceProperty]
        public string DirectionHint => _isTyping
            ? "Typing... Enter when done."
            : "Click to type, or leave empty.";

        [DataSourceProperty]
        public string Title
        {
            get => _title;
            set { if (value != _title) { _title = value; OnPropertyChangedWithValue(value); } }
        }

        // ----- Layout from MCM settings (bound in the layout file) -----
        private float _panelWidth = 370, _panelTop = 80, _panelRight = 20;
        private string _hintText = "";
        private bool _showHints = true;
        private Color _backColor = Color.FromUint(0xF2080B0E);

        [DataSourceProperty] public float PanelWidth { get => _panelWidth; set { if (value != _panelWidth) { _panelWidth = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public float PanelTop { get => _panelTop; set { if (value != _panelTop) { _panelTop = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public float PanelRight { get => _panelRight; set { if (value != _panelRight) { _panelRight = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public bool ShowHints { get => _showHints; set { if (value != _showHints) { _showHints = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public string HintText { get => _hintText; set { if (value != _hintText) { _hintText = value; OnPropertyChangedWithValue(value); } } }
        [DataSourceProperty] public Color BackColor { get => _backColor; set { if (value != _backColor) { _backColor = value; OnPropertyChangedWithValue(value); } } }

        public void ApplySettings(Settings c)
        {
            PanelWidth = c.PanelWidth;
            PanelTop = c.PanelTop;
            PanelRight = c.PanelRight;
            ShowHints = c.ShowHints;
            HintText = $"{Settings.Describe(c.GenerateMod, c.GenerateKey)}  generate    " +
                       $"{Settings.Describe(c.StarterMod, c.StarterKey)}  starters    " +
                       $"{Settings.Describe(c.HideMod, c.HideKey)}  hide";
            // Dark brown-black; alpha from the opacity setting.
            BackColor = new Color(0x0E / 255f, 0x0B / 255f, 0x08 / 255f, c.PanelOpacity / 100f);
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

        // Text on the generate button: "Generate replies", "Generate openers", "Generate again".
        private string _generateLabel = "Generate";
        [DataSourceProperty]
        public string GenerateLabel
        {
            get => _generateLabel;
            set { if (value != _generateLabel) { _generateLabel = value; OnPropertyChangedWithValue(value); } }
        }

        // Your own direction for the AI, typed in the panel's text box ("ask about her brother", "be sarcastic").
        private string _guidance = "";
        [DataSourceProperty]
        public string Guidance
        {
            get => _guidance;
            set { if (value != _guidance) { _guidance = value ?? ""; OnPropertyChangedWithValue(value); } }
        }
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

        private bool _typing;

        protected override void OnLateTick(float dt)
        {
            base.OnLateTick(dt);
            if (!ViewModel.IsVisible) StopTyping();

            // Only take mouse clicks while the panel is open, so we never get in the game's way.
            if (ViewModel.IsVisible != _wasVisible)
            {
                _wasVisible = ViewModel.IsVisible;
                if (_wasVisible) _gauntlet.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
                else _gauntlet.InputRestrictions.ResetInputRestrictions();
            }

            // Keyboard: only while you are typing in OUR text box. Clicking it gives us the keyboard;
            // pressing Enter, Generate, or closing the panel gives it back (so AI Influence's box works again).
            bool boxFocused = ViewModel.IsVisible && _gauntlet.IsFocusedOnInput();
            if (boxFocused && !_typing)
            {
                _typing = true;
                ViewModel.IsTyping = true;
                _gauntlet.InputRestrictions.SetInputRestrictions(true, InputUsageMask.All);
                _gauntlet.IsFocusLayer = true;
                ScreenManager.TrySetFocus(_gauntlet);
            }
            else if (!boxFocused && _typing) StopTyping();

            if (_typing && (TaleWorlds.InputSystem.Input.IsKeyPressed(TaleWorlds.InputSystem.InputKey.Enter) ||
                            TaleWorlds.InputSystem.Input.IsKeyPressed(TaleWorlds.InputSystem.InputKey.NumpadEnter)))
                StopTyping();
        }

        public void StopTyping()
        {
            if (!_typing) return;
            _typing = false;
            ViewModel.IsTyping = false;
            _gauntlet.UIContext?.EventManager?.ClearFocus();
            _gauntlet.IsFocusLayer = false;
            ScreenManager.TryLoseFocus(_gauntlet);
            if (ViewModel.IsVisible) _gauntlet.InputRestrictions.SetInputRestrictions(true, InputUsageMask.Mouse);
            else _gauntlet.InputRestrictions.ResetInputRestrictions();
        }
    }
}

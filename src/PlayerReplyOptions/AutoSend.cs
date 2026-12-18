// AutoSend.cs: the "Send" button.
//
// In a scene (town, castle), AI Influence's Submod API can say a line for you directly.
// In the dialogue window it can't, so we do what you would do by hand: put the text on the
// clipboard, then press Ctrl+V and Enter for you. We only press keys when a text box has the
// keyboard (AI Influence's "Talk" box is open), so stray keys never reach the game.
// This only simulates key presses; it doesn't touch AI Influence's code.

using System;
using System.Runtime.InteropServices;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace PlayerReplyOptions
{
    internal static class AutoSend
    {
        // Windows' keyboard simulation function.
        [DllImport("user32.dll")]
        private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        private const uint KeyUp = 0x0002;
        private const byte VkControl = 0x11, VkV = 0x56, VkReturn = 0x0D;

        // Steps run one per frame so the game sees each key press.
        private static int _step = -1;

        // True if some text box (normally AI Influence's Talk box) has the keyboard right now.
        public static bool TextBoxIsOpen()
        {
            ScreenLayer focused = ScreenManager.FocusedLayer;
            return focused != null && focused.IsFocusedOnInput();
        }

        public static void Start(string text)
        {
            Input.SetClipboardText(text);
            _step = 0;
        }

        // Called every frame from SubModule.OnApplicationTick.
        public static void Tick()
        {
            if (_step < 0) return;
            switch (_step)
            {
                case 0: break;                                       // let the click finish
                case 1: keybd_event(VkControl, 0, 0, UIntPtr.Zero);
                        keybd_event(VkV, 0, 0, UIntPtr.Zero); break;  // Ctrl+V down
                case 2: keybd_event(VkV, 0, KeyUp, UIntPtr.Zero);
                        keybd_event(VkControl, 0, KeyUp, UIntPtr.Zero); break;
                case 4: keybd_event(VkReturn, 0, 0, UIntPtr.Zero); break; // Enter
                case 5: keybd_event(VkReturn, 0, KeyUp, UIntPtr.Zero);
                        _step = -2; break;                           // done
            }
            _step++;
        }
    }
}

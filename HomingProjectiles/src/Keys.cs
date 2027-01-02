using System;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.ScreenSystem;

namespace HomingProjectiles
{
    // Small keyboard helpers shared by the cheats.
    public static class Keys
    {
        // True only on the frame the named key goes down, and never while you're typing in a text box.
        public static bool IsPressed(string keyName, out InputKey key) =>
            Enum.TryParse(keyName, out key) && Input.IsKeyPressed(key) && !IsTyping();

        public static bool IsControlDown() =>
            Input.IsKeyDown(InputKey.LeftControl) || Input.IsKeyDown(InputKey.RightControl);

        // True when a text box on screen has the keyboard focus.
        private static bool IsTyping()
        {
            var layer = ScreenManager.FocusedLayer as GauntletLayer;
            return layer?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
        }
    }
}

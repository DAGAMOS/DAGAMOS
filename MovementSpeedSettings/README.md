# Movement Speed Settings

A small Bannerlord mod that lets you change how fast your own character moves on foot,
with three sliders in the Mod Configuration Menu (MCM):

- **Running speed**: normal movement.
- **Walking speed**: while walk mode is on.
- **Crouching speed**: while crouching.

100% is the game's normal speed. Each slider goes from 25% to 300%. There is also an
**Enabled** checkbox. Changes apply right away, no restart needed.

Find it in game under **Options > Mod Options > Movement Speed Settings**.

## Requirements
- Mount & Blade II: Bannerlord 1.5.7 (Steam)
- Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5

## Code tour
- `Module/SubModule.xml`: tells the game about the mod and what it needs loaded first.
- `src/SubModule.cs`: entry point. Adds our speed changer to every 3D scene.
- `src/Settings.cs`: the MCM page. Each property with a `[SettingProperty...]` tag becomes a slider or checkbox.
- `src/PlayerSpeedBehavior.cs`: every frame, checks if you're running, walking or crouching,
  and sets your speed to the game's own speed times the matching slider.

## How it works
Bannerlord gives every character a `MaxSpeedMultiplier` (and `CombatMaxSpeedMultiplier`
for when a weapon is out), calculated from things like armour weight and Athletics.
We keep the game's value as the "normal" speed and multiply it by your slider. When the game
recalculates it, we notice and multiply the new value instead, so armour and skills still matter.
Only the player on foot is changed; horses and other characters are left alone.

## How it's built
Run `dotnet build -c Release` inside `src/`. The finished module lands in `dist/MovementSpeedSettings`;
copy that folder into the game's `Modules` folder.

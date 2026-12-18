# Movement Speed Settings

A small Bannerlord mod that lets you change how fast your own character moves on foot,
with settings in the Mod Configuration Menu (MCM):

- **Running speed**: normal movement (25% to 1000%).
- **Crouching speed**: while crouching (25% to 1000%).
- **Super sprint speed** (100% to 1000%) and **Super sprint toggle key**: press the key once to
  turn super sprint on, again to turn it off. It's ignored while you're typing in a text box.
- **Your horse's speed**, **NPC horse speed** and **Super sprint on horseback** (25% to 1000%).
- **NPC speed**: on-foot speed of everyone else (25% to 1000%).

100% is the game's normal speed. There is also an **Enabled** checkbox.
Changes apply right away, no restart needed.

Find it in game under **Options > Mod Options > Movement Speed Settings**.

## Requirements
- Mount & Blade II: Bannerlord 1.5.7 (Steam)
- Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5

## Code tour
- `Module/SubModule.xml`: tells the game about the mod and what it needs loaded first.
- `src/SubModule.cs`: entry point. Adds our speed changer to every 3D scene.
- `src/Settings.cs`: the MCM page. Each property with a `[SettingProperty...]` tag becomes a slider or checkbox.
- `src/SpeedBehavior.cs`: every frame, goes through everyone in the scene (you, NPCs, horses),
  picks the matching slider, and sets their speed to the game's own speed times that slider.
  It also watches for the super sprint key.

## How it works
Bannerlord gives every character a `MaxSpeedMultiplier` (and `CombatMaxSpeedMultiplier`
for when a weapon is out), calculated from things like armour weight and Athletics.
We keep the game's value as the "normal" speed and multiply it by your slider. When the game
recalculates it, we notice and multiply the new value instead, so armour and skills still matter.
(Walk mode isn't changed: the game seems to cap walking speed on its own.)
Horses use their own top speed (`MountSpeed`), so they get their own sliders.

## How it's built
Run `dotnet build -c Release` inside `src/`. The finished module lands in `dist/MovementSpeedSettings`;
copy that folder into the game's `Modules` folder.

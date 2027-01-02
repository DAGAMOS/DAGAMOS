# Gunboat

Adds the "Armored Gunboat MK-V" to Bannerlord's sea battles: a fast motorboat with twin cannons that one person can sail.

![The model](preview.png)

- You get one in your fleet the first time you are on the campaign map. If it is your first ship, it waits in the nearest
  friendly port. **Options > Mod Options > Gunboat** has a button for more.
- It is also in the naval custom battle's ship list, which is the quickest way to try it. (The small picture there still
  shows the fishing ship it is built on.)
- One person is enough to sail it. The crew sits on eight seats on the aft deck.
- At the helm: **W** full ahead, **S** brake and reverse, **A** and **D** to steer.
- The cannons follow your view. Hold the **left mouse button** to fire. The ring turns white when they are ready, orange
  while they reload, and red while they turn, when the target is too far, or when the cabin is in the way.
- Shells damage and burn enemy ships, explode, and hurt enemies close by.
- When someone else steers, the crew fires at the nearest enemy ship.
- Settings: top speed, calm ride, engine sound, paint brightness, cannons on or off, damage, time between shots, crew fire.

## Requirements
Mount & Blade II: Bannerlord 1.5.7 with the War Sails DLC, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## How it works
The boat is the game's fishing ship, which is never drawn. The game makes it float, collide and be boarded. The mod draws
the gunboat in its place, pushes it with an engine, moves the helm into the cabin, and shoots the cannons. That is why you
can walk through the cabin walls and the turret, and why the corners of the aft deck can't be reached.

## Code tour
- `Module/ModuleData/gunboat_ship_hulls.xml`: the boat as you own it: crew, health, price, speed on the map.
- `Module/ModuleData/gunboat_mission_ships.xml`: how it floats in battle.
- `Module/ModuleData/gunboat_items.xml`: the cannon shell.
- `src/Patches.cs`: where the mod hooks into War Sails.
- `src/Dress.cs`: hides the fishing ship and puts our model on it.
- `src/GunboatBehavior.cs`: keeps track of the gunboats in a battle, and who fires at what.
- `src/Boat.cs`: one boat: engine, helm, steering wheel.
- `src/Turret.cs`, `src/Shells.cs`: turning and firing the cannons, and what happens where a shell lands.
- `src/Driving.cs`, `src/Gunnery.cs`: the math of both, checked by `tests/`.
- `src/EngineSound.cs`: plays the engine.
- `src/ModelFile.cs`, `src/Models.cs`, `src/Paint.cs`: load the 3D model and choose its colors.
- `src/GiveBehavior.cs`: puts the boat in your fleet.
- `src/Settings.cs`: the settings page.
- `tools/`: makes the model (`make_gunboat.py`), its preview and the sounds (`make_sounds.py`) from scratch.

To build, copy `NavalDLC.dll` and `NavalDLC.View.dll` from your game's `Modules/NavalDLC/bin/Win64_Shipping_Client` into
`Gunboat/libs` (they belong to the game, so they aren't in this repository), then run `dotnet build -c Release` inside
`src`. The finished module lands in `dist/Gunboat`. Run `dotnet run` inside `tests` for the checks.

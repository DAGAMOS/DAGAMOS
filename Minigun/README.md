# Minigun

Adds a six-barrel minigun and its ammo drum to Bannerlord. You get one of each in your inventory the first time
you are on the campaign map. Equip both, then **hold attack** to fire and let go to stop.

![The model](preview.png)

- Rapid fire follows the crosshair, on foot or mounted. 1000 rounds per ammo drum, refilled for every battle.
- Letting go fires one last normal shot. After 20 of those the game plays a reload.
- Bullets go through people: up to 3, and can still hit a 4th. Walls stop them.
- Shields stop bullets too, but take double damage. A typical one breaks after about 40 hits.
- Each bullet flies as a glowing tracer streak.
- Sounds: barrels spinning up and down, the firing roar, single shots and falling shells.
- It counts as a crossbow: same skill, same animations. Ordinary bolts work as ammo too.
- Companions can carry one. Each of their shots becomes a 12-bullet burst.
- Not sold in shops. **Options > Mod Options > Minigun** has a button for more, plus bullets per second,
  damage, spread, spin-up time, unlimited ammo, sparks, and a slower
  mode to use if the gun is invisible.

## Breaching gear
Also adds a **Tactical Breaching Hammer** and a **Heavy Ballistic Shield**, one of each per campaign.

![The breaching gear](preview-breaching.png)

- Hammer: one-handed with a shield, two-handed without (the game's weapon-mode key switches it). Blunt, can knock people
  down and does extra damage to shields. Two-handed swings can also break through a block.
- Shield: as big as the game's pavise, with 1500 hit points (the pavise has 750). The lamps are only for looks.

## Requirements
Mount & Blade II: Bannerlord 1.5.7, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## Code tour
- `Module/ModuleData/minigun_items.xml`: the gun, the ammo drum and the bullet as game items.
- `src/MinigunBehavior.cs`: the rapid fire: aiming, bullets, sounds, sparks, spinning barrels.
- `src/FireClock.cs`: how many bullets are due each frame.
- `src/Shape.cs`, `src/Models.cs`: the 3D models, built from round parts, boxes and bars in code.
- `src/BreachingModels.cs`, `src/HammerStats.cs`: the hammer and shield models, and how hard the hammer hits.
- `src/MeshPatches.cs`: hands those models to the game. If it fails, you see a crossbow instead.
- `src/GiveBehavior.cs`: puts the gun in your inventory.
- `src/Settings.cs`: the settings page.
- `tools/make_sounds.py`: makes the sounds from scratch.
- `tests/`: checks the firing rhythm and the models. Run `dotnet run` there.

Build with `dotnet build -c Release` inside `src`; the finished module lands in `dist/Minigun`.

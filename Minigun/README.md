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

## Tomahawks, sword, knife and pistol
One of each per campaign; the settings page has a button for more.

![The other weapons](preview-weapons.png)

- **Tactical Tomahawk**: 6 to throw. The weapon-mode key switches to swinging one.
- **Tactical Breaching Sword**: one-handed, worn in its own sheath.
- **Military Combat Knife**: a civilian weapon, so you can wear it in towns. Also has a sheath.
- **Tactical Combat Pistol** and **Pistol Magazines**: civilian too. One shot per click, 17 per magazine, 170 rounds. It uses the
  Crossbow skill and animations, so you hold it with both hands and the reload looks like a crossbow's.

## MK-IV standard

![The banner](preview-banner.png)

A real banner item: a steel holder with a blank cloth. Put it in the banner slot of whoever leads a formation (you or a companion).
While someone in that formation carries it, its troops get **+30% reload speed and rate of fire** and **+30% movement speed**, horses too.
Both numbers can be changed in Mod Options > Minigun. Lords never get this banner.

## The logo
The banner editor has a new **MK-V** icon group with the wheel emblem. It is a normal banner icon: pick its colors, size and outline.
Before removing the mod, pick another icon and save, because banners that use it need the mod.

![The logo](preview-logo.png)

## Requirements
Mount & Blade II: Bannerlord 1.5.7, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## Code tour
- `Module/ModuleData/minigun_items.xml`: the gun, the ammo drum and the bullet as game items.
- `src/MinigunBehavior.cs`: the rapid fire: aiming, bullets, sounds, sparks, spinning barrels.
- `src/FireClock.cs`: how many bullets are due each frame.
- `src/Shape.cs`, `src/Models.cs`: the 3D models, built from round parts, boxes and bars in code.
- `src/BreachingModels.cs`, `src/BladeModels.cs`, `src/PistolModels.cs`, `src/BannerModels.cs`: the other models.
- `src/BannerBonus.cs`: what the banner does for troops.
- `src/GearBalance.cs`, `src/GearStats.cs`: how hard the melee weapons hit.
- `Module/ModuleData/banner_icons.xml`, `Module/GUI`, `Module/AssetPackages`: the logo. `tools/make_logo.py` draws and packs it.
- `src/MeshPatches.cs`: hands those models to the game. If it fails, you see a crossbow instead.
- `src/GiveBehavior.cs`: puts the gun in your inventory.
- `src/Settings.cs`: the settings page.
- `tools/make_sounds.py`: makes the sounds from scratch.
- `tests/`: checks the firing rhythm and the models. Run `dotnet run` there.

Build with `dotnet build -c Release` inside `src`; the finished module lands in `dist/Minigun`.

# MK-V Arsenal

One Bannerlord mod with modern military gear: a minigun and other weapons, a juggernaut suit and a quad bike you can ride.
It replaces three separate mods (Minigun, Juggernaut Armor, Quad Bike). Don't run those next to this one.

You get one of everything in your inventory the first time you are on the campaign map. Nothing is sold in shops.
**Options > Mod Options > MK-V Arsenal** has buttons for more and all the settings.

The pictures here are drawn by the tools in `tools/`, not taken in the game.

## Weapons
![The minigun](previews/minigun.png)

- **Minigun** and ammo drum: equip both and **hold attack** to fire. 1000 rounds per drum, refilled for every battle.
  Bullets go through up to 3 people; shields stop them but take double damage. It counts as a crossbow (same skill and animations).
  Companions can carry one too.
- **Tactical Breaching Hammer**: one-handed with a shield, two-handed without (the weapon-mode key switches it).
- **Heavy Ballistic Shield**: as big as the game's pavise, with twice its hit points.
- **Tactical Tomahawk**: 6 to throw, or swing one with the weapon-mode key.
- **Tactical Breaching Sword** and **Military Combat Knife**, each with a sheath. The knife is a civilian weapon.
- **Tactical Combat Pistol** and **Pistol Magazines**: civilian too, 17 shots per magazine. The game has no pistol animations,
  so you hold it with both hands like a crossbow.

- **MK-IV Standard**: a banner that shows your clan's logo, for the banner slot of whoever leads a formation (you or a companion). While someone in that
  formation carries it, its troops get +30% reload speed and rate of fire and +30% movement speed, horses too. Both can be changed.

![The breaching gear](previews/breaching.png)
![The other weapons](previews/weapons.png)
![The banner](previews/banner.png)

## Juggernaut armor
![The armor](previews/juggernaut.png)

Five pieces with very high armor. With all five on, 75% of the damage that still gets through is removed (each piece gives a
fifth of that), and hits don't interrupt you, push you back or knock you down. Both can be changed.

## Quad bike
![The quad bike](previews/quadbike.png)

Put it in your **horse** slot and its armor kit in the **horse armor** slot. You ride, steer and fight from it like a horse.
Hold the back key to brake hard. The wheels roll and steer, the engine revs, a parked quad stays put, and it ends as a smoking wreck. Like a horse, it can be lost that way.
To the game it is a horse that is never drawn; the mod draws a quad in its place.

## Banner logo
![The logo](previews/logo.png)

The banner editor has a new **MK-V** icon group. Before removing the mod, pick another icon and save, because banners that use it need the mod.

## Requirements
Mount & Blade II: Bannerlord 1.5.7, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## Code tour
- `src/SubModule.cs`: the entry point; starts the three parts.
- `src/GiveBehavior.cs`: puts the items in your inventory, skipping what your party already has.
- `src/Settings.cs`: the settings page.
- `src/Weapons`: `MinigunBehavior.cs` (rapid fire), `FireClock.cs` (how many bullets are due), `Shape.cs` and the `*Models.cs` files
  (3D models built in code), `MeshPatches.cs` (hands them to the game), `GearBalance.cs` and `GearStats.cs` (how hard melee weapons hit),
  `BannerBonus.cs` (what the banner does for troops), `ClanLogo.cs` (your clan's logo on it).
- `src/Armor`: `Suit.cs` (who wears how much of it), `JuggernautDamageModel.cs` (less damage, no staggering).
- `src/Quad`: `Patches.cs` (shows the quad instead of the horse), `QuadBehavior.cs` and `Bike.cs` (each quad in a battle),
  `Motion.cs` (wheels and steering), `Brakes.cs`, `EngineSound.cs`, `ModelFile.cs`, `Models.cs` and `Paint.cs` (the 3D model).
- `Module`: the files the game reads: items, sounds, the logo, the quad's model.
- `tools`: make the models, sounds and logo. `tools/*/tpaclib.py` (MIT, from bannerlord-editor-free-sdk) writes the game's asset files.
- `tests`: run `dotnet run` in `tests/Weapons` and `tests/Quad`.

## Building
1. `dotnet build -c Release` inside `src`. The module lands in `dist/MKVArsenal`, all but the armor's model.
2. The armor is shaped from the game's own body, so its file is not in this repository. Make it on a PC that has the game
   (needs Python with numpy and Pillow):
   `python tools/armor/make_armor.py "<game folder>/Modules" "<game folder>/Modules/MKVArsenal/AssetPackages"`
   It also leaves a `pieces.npz` there, which the game doesn't need.

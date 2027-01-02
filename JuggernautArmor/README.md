# Juggernaut Armor

Adds a five-piece juggernaut suit to Bannerlord: helmet, shoulder plates, body armor, gloves and boots.
You get one of each in your inventory the first time you are on the campaign map.

- Very high armor on every body part.
- With all five pieces on, 75% of the damage that still gets through is removed (each piece gives a fifth of that).
- With all five pieces on, hits don't interrupt you, push you back or knock you down.
- **Options > Mod Options > Juggernaut Armor** changes both and has a button for another suit.

![Test drawing of the armor, made outside the game](preview.png)

## Requirements
Mount & Blade II: Bannerlord 1.5.7, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## Code tour
- `Module/ModuleData/juggernaut_items.xml`: the five pieces as game items.
- `src/Suit.cs`: counts how many pieces someone wears.
- `src/JuggernautDamageModel.cs`: less damage, no staggering.
- `src/GiveBehavior.cs`: puts the suit in your inventory.
- `src/Settings.cs`: the settings page.
- `tools/suit.py`: the design of the armor: every plate, strap and rivet.
- `tools/shapes.py`: building blocks: measuring the body, plates, bands, boxes.
- `tools/pack.py`: paints the textures and writes the game's asset file.
- `tools/game_files.py`: reads the game's body models. `tools/tpaclib.py`: the file format (MIT, from bannerlord-editor-free-sdk).
- `tools/preview.py`: draws the armor without starting the game.

## Building
The models are shaped from the game's own body, so the finished asset file is not in this repository. Make it on a PC that has
the game (needs Python with numpy and Pillow):

`python tools/make_armor.py "<game folder>/Modules" "<game folder>/Modules/JuggernautArmor/AssetPackages"`

It also leaves a `pieces.npz` there for `preview.py`; the game doesn't need it.

Build the code with `dotnet build -c Release` inside `src`; the finished module lands in `dist/JuggernautArmor`.

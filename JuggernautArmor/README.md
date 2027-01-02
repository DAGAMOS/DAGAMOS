# Juggernaut Armor

Adds a five-piece juggernaut suit to Bannerlord: helmet, shoulder plates, body armor, gloves and boots.
You get one of each in your inventory the first time you are on the campaign map.

- Very high armor on every body part.
- With all five pieces on, 75% of the damage that still gets through is removed (each piece gives a fifth of that).
- With all five pieces on, hits don't interrupt you, push you back or knock you down.
- **Options > Mod Options > Juggernaut Armor** changes both and has a button for another suit.

**Not finished:** the 3D models (`dagamos_juggernaut_*`) don't exist yet, so the pieces would be invisible in game.

## Requirements
Mount & Blade II: Bannerlord 1.5.7, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## Code tour
- `Module/ModuleData/juggernaut_items.xml`: the five pieces as game items.
- `src/Suit.cs`: counts how many pieces someone wears.
- `src/JuggernautDamageModel.cs`: less damage, no staggering.
- `src/GiveBehavior.cs`: puts the suit in your inventory.
- `src/Settings.cs`: the settings page.

Build with `dotnet build -c Release` inside `src`; the finished module lands in `dist/JuggernautArmor`.

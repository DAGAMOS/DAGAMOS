# Giants of Calradia

A playable **giant** race for Mount & Blade II: Bannerlord 1.5.7 (single player), plus an optional
add-on that teaches AI Influence's characters about giants.

Written from scratch as a lighter replacement for Old One Race. It shares no files or code with it.

## What it does

- **Giant race at character creation.** The mod adds a race called `giant`. Once a second race exists, the game's
  own face/body editor shows a **Race** choice. Pick `giant` while you make your character. The barber has the
  same choice, so you can also change an existing character.
- **Bigger body.** Giants are 25% bigger than a human with the same height slider, and heavier, so they're
  harder to shove.
- **Giants stay giants after loading.** The game doesn't save a hero's race, so race mods lose it on load.
  This mod keeps its own list of giants in your save and puts the race back after loading.
- **Giant children.** A baby with a giant mother or father is born a giant (you can turn this off).
- **Combat (Mod Options > Giants of Calradia):** extra health (default +50%), extra melee damage (default +25%),
  harder to stagger, and can't be knocked down or knocked back (each can be turned off).
- **Safe to remove.** Nothing is written into the game's own data. If you remove the mod, your giants load as humans.

## AI Influence add-on (`GiantsOfCalradia.AIInfluence`)

Uses only AI Influence's official Submod API (`AIInfluence.Modding.dll`). It doesn't decompile or patch AI Influence.

| Lore file (`ModuleData/lore/`) | Who hears it |
|---|---|
| `world_lore.txt` | Every NPC: giants exist, what people think of them |
| `giant_character_notes.txt` | NPCs who are giants themselves (for example your children) |
| `player_lore.txt` | NPCs talking to you while you're a giant: your own story (empty by default) |

Edit these files with Notepad to change the lore. Lines starting with `#` are notes and are not sent to the AI.
Restart the game after editing.

## Requirements

Harmony, ButterLib, UIExtenderEx, Mod Configuration Menu v5. The add-on also needs AI Influence 7.1+.
Load order: after Native, SandBox and MCM. The add-on goes after both Giants of Calradia and AI Influence.

**Don't run it together with Old One Race.** Both add a race and change combat, so they'll fight each other.

## Building

1. Make the race file from the game's own body definitions (rerun this after a game update):
   `python Giants/tools/make_giant_skins.py "<Bannerlord>/Modules/Native/ModuleData/skins.xml" 1.25`
   The last number is the size multiplier.
2. Put `AIInfluence.Modding.dll` in `libs/`, or let the add-on's project find it in your Steam Workshop folder.
3. `dotnet build -c Release GiantsAIInfluence/src` builds both modules into `dist/`.

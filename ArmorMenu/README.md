# Armor Menu

A menu for Mount & Blade II: Bannerlord (built for v1.5.7) to take off and put back on the armor your character is wearing, while you play.

- Press **U** in any 3D scene (town, castle, village, battle) to open it, and **U** or **Esc** to close it.
- Take pieces off one by one (head, shoulders, body, hands, feet) or all at once. The change shows right away.
- Protection and weight change too: without a helmet, your head has no armor.
- Your inventory and saved outfit are never changed. You are fully dressed again in the next scene.
- Settings (key, allow in battles): **Options > Mod Options > Armor Menu**.

Requires Harmony, ButterLib, UIExtenderEx and MCM (load them above this mod).

## How it works (`src/`)

| File | What it does |
| --- | --- |
| `SubModule.cs` | Entry point. |
| `ArmorMenuView.cs` | Runs in every scene: handles the key, shows the menu, passes your clicks on. |
| `Wardrobe.cs` | Remembers what you took off and works out the new outfit, always as a copy. |
| `OutfitChanger.cs` | Gives your character the outfit and redraws them, keeping weapons, ammo and shield damage as they are. |
| `ArmorMenuVM.cs` + `Module/GUI/Prefabs/ArmorMenuPanel.xml` | The menu's data and its look. |
| `Settings.cs` | The MCM settings page. |

## Build

`cd ArmorMenu/src && dotnet build -c Release`, then copy `ArmorMenu/dist/ArmorMenu` into the game's `Modules` folder.

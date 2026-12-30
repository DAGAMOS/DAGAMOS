# Armor Menu

A menu for Mount & Blade II: Bannerlord (built for v1.5.7) to take off and put back on the armor that you, or the people around you, are wearing, while you play.

- Press **U** in any 3D scene (town, castle, village, battle) to open it, and **U** or **Esc** to close it.
- Take pieces off one by one (head, shoulders, body, hands, feet) or all at once. The change shows right away.
- Face someone and press **U** to open the menu on them, or use **<** and **>** to go through you and the people nearby. The person you picked gets a gold outline.
- It also works during dialogue, both in scenes and on the world map, and opens on the person you are talking to. While you are typing in a text box, press **Ctrl+U** instead.
- Only adults (18 or older) can be picked. In fights, enemies can't be picked.
- Protection and weight change too: without a helmet, your head has no armor.
- Your inventory and saved outfit are never changed. Everyone is fully dressed again in the next scene.
- Settings (key, allow in battles, how near people must be): **Options > Mod Options > Armor Menu**.

Requires Harmony, ButterLib, UIExtenderEx and MCM (load them above this mod).

## How it works (`src/`)

| File | What it does |
| --- | --- |
| `SubModule.cs` | Entry point. |
| `MenuController.cs` | How the menu behaves: the key, opening and closing, picking a person, your clicks. |
| `ArmorMenuView.cs` | Uses the menu in 3D scenes, including dialogue there. |
| `MapDialogueMenu.cs` | Uses the menu in dialogue on the world map. |
| `Wardrobe.cs` | Remembers what you took off and works out the new outfit, always as a copy. |
| `People.cs` | Finds who can be picked nearby, and who you are facing. |
| `OutfitChanger.cs` | Gives the character the outfit and redraws them, keeping weapons, ammo and shield damage as they are. |
| `ArmorMenuVM.cs` + `Module/GUI/Prefabs/ArmorMenuPanel.xml` | The menu's data and its look. |
| `Settings.cs` | The MCM settings page. |

## Build

`cd ArmorMenu/src && dotnet build -c Release`, then copy `ArmorMenu/dist/ArmorMenu` into the game's `Modules` folder.

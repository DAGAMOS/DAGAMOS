# Bedroom Visits

A Bannerlord v1.5.7 mod. While you are in a town, castle or village you can visit someone who is staying there in their bedroom.

**Not tested in the game yet.** The code compiles against the v1.5.7 reference assemblies, and the maps were checked outside the game.

## Using it

1. Enable **Bedroom Visits** in the launcher, below Mod Configuration Menu, AI Influence and the Nord DLC.
2. Enter a settlement at night or early in the morning.
3. Pick **Visit someone in their bedroom** in the settlement menu and choose who to visit.
4. Press Tab to leave.

| Rule | Default | Where to change it |
| --- | --- | --- |
| Hours | 21:00 to 7:00 | Mod Options > Bedroom Visits |
| Minimum relation | 10 | Mod Options > Bedroom Visits |

You can visit adult (18+) nobles, notables, wanderers and party leaders who are staying in the settlement. Characters whose relation is too low are greyed out. You can't visit anyone while disguised or at war with the settlement's owner, and your own party's members are not listed.

## The bedrooms

Each culture (Empire, Battania, Khuzait, Sturgia, Nord, Vlandia, Aserai) has its own map, `bedroom_<culture>`. It has no passages to any other location, and invisible barriers close the doorway. The Nord room needs the Nord DLC; without it, the Sturgian room is used. Settlements of any other culture get the imperial room.

The rooms are furnished from the game's own keep bedrooms. `tools/make_bedrooms.py` builds them from an installed copy of the game, because the game's files can't be shared in this repository:

    python tools/make_bedrooms.py "<game>/Modules" "<game>/Modules/BedroomVisits/SceneObj"

## AI Influence

Optional. During a visit the host is told, through AI Influence's official Submod API, that they are in their own private bedroom, in which settlement, at what time, what the room looks like, and that only the player is there. Afterwards a short note in their history says that you visited.

## Code

| File | What it does |
| --- | --- |
| `src/VisitMenu.cs` | The menu option and the list of characters |
| `src/Visit.cs` | The rules (hours, relation, age) and the visit itself |
| `src/Bedrooms.cs` | Which room belongs to which culture |
| `src/RoomLogic.cs` | Puts the host in the room and keeps companions outside |
| `src/AiLink.cs` | AI Influence context and memory |
| `src/Settings.cs` | The Mod Options page |

Build: copy `AIInfluence.Modding.dll` to `libs/` (never commit it), then `dotnet build BedroomVisits/src -c Release`. The result is in `dist/BedroomVisits`; add the maps with the script above.

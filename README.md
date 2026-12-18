# Player Reply Options

A Bannerlord submod for **AI Influence**. After an NPC finishes speaking, it asks Player2 for
at least four reply options that fit your character's personality traits and the conversation so far.

- In a scene circle, clicking an option says it for you.
- In the dialogue window, clicking an option copies it so you can paste (Ctrl+V) and send.

Status: step 2, a "hello world" that proves the mod loads and can see NPC lines and your traits.

## Requirements
- Mount & Blade II: Bannerlord 1.5.7 (Steam)
- Harmony, UIExtenderEx and AI Influence 7.1.3+ (API 7)
- Player2 app running

## How it's built
- `Module/SubModule.xml`: tells the game about the mod.
- `src/PlayerReplyOptions/`: the C# code. Build with `dotnet build -c Release` inside that folder.
  The finished module lands in `dist/PlayerReplyOptions`; copy that folder into the game's `Modules` folder.
- Uses only AI Influence's public Submod API (`AIInfluence.Modding.dll`), as its license requires.
  No AI Influence files are included in this repo.

# Player Reply Options

A Bannerlord submod for **AI Influence**. After an NPC finishes speaking, it asks Player2 for
at least four reply options that fit your character's personality traits and the conversation so far.

- In a scene circle, clicking an option says it for you.
- In the dialogue window, clicking an option copies it so you can paste (Ctrl+V) and send.

Status: step 3, first working version of the options panel.

## Code tour
- `SubModule.cs`: entry point. Listens to AI Influence's `NpcSpoke`/`PlayerSpoke` events and runs the flow.
- `ReplyGenerator.cs`: gathers your traits + recent lines and writes the request for Player2; parses the answer.
- `Player2Client.cs`: the HTTP calls to the Player2 app (`127.0.0.1:4315`).
- `OptionsPanel.cs` + `Module/GUI/Prefabs/PlayerReplyOptionsPanel.xml`: the on-screen panel (data + layout).
- `StarterTarget.cs`: finds who you want to talk to for conversation starters (Ctrl+G or "New topic").
- `ContextBuilder.cs`: player description, scene and events context for the prompts.
- `Module/player_description.txt`: optional extra notes. The main description comes from AI Influence's per-campaign `playerdescription.txt`.
- `AutoSend.cs`: the Send button (API in scenes; paste + Enter into the Talk box in the dialogue window).
- `Json.cs`: small JSON helpers.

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

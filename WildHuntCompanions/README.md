# Wild Hunt Companions (AI Influence)

Connects two mods: **Wild Hunt - The War Can Wait** (hunting) and **AI Influence** (AI conversations).

- Ask a character to go hunting, in your own words. If they agree, they ride and shoot beside you.
- Now and then a companion, family member or friendly noble suggests a hunt themselves.
- They remember the hunt afterwards, and it raises their trust and mood a little.

## How a hunt starts
1. Talk to someone through AI Influence and agree to hunt.
2. Back on the campaign map, a window asks: hunt here now, ride to a hunting ground, or call it off.
3. What the guest brings down adds to your meat and hides (Wild Hunt counts every kill).

One guest at a time. Adults only. Wounded people, prisoners, enemies and nobles in an army or battle can't come.
Someone in your party keeps the promise for 5 days; anyone else has 1 day and must be close to you.
Guests stay out of Wild Hunt's contests with a wager.

## Code tour
- `SubModule.cs`: entry point.
- `AiBridge.cs`: everything said to and heard from AI Influence, through its public Submod API only.
- `HuntPlans.cs`: who agreed, the window on the map, starting the hunt, the daily chance of a proposal.
- `Guests.cs`: who can come and who might propose.
- `LocalGame.cs`: which animals live where you are (reads Wild Hunt's `quarry.xml`).
- `GuestHuntLogic.cs`: runs inside the hunt: brings the guest in, counts kills.
- `GuestHunter.cs`, `GuestGear.cs`: how the guest rides, aims and is equipped. Adapted from Wild Hunt.
- `Settings.cs`: the page in Mod Options.

## Build
Put `AIInfluence.Modding.dll` and `WildHunt.dll` in `libs/` (never committed), or have both mods installed, then run
`dotnet build -c Release` in `src/`. The finished module lands in `dist/WildHuntCompanions`.

## Credits and license
`GuestHunter.cs` and `GuestGear.cs` are adapted from *Wild Hunt - The War Can Wait* by Kipsta
(https://www.nexusmods.com/mountandblade2bannerlord/mods/16113), licensed
[CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). This mod is shared under the same license:
credit the author, no commercial use. No AI Influence files are included.

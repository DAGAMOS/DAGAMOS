# Player Settlement - Town Crash Fix

Stops a crash in Bannerlord v1.5.7 with **Player Settlement** v7.5.1 when you confirm building a town:

    MissingMethodException: CraftingCampaignBehavior.CreateTownOrder(Hero, Int32)

**Why:** the game changed this method to `CreateTownOrder(Town, Hero, int)`. Player Settlement was
built for v1.4.8 and still calls the old form. Only towns have smithy orders, so castles and villages work.

**Fix:** the broken method (`AddTown`) cannot be patched directly, because .NET cannot load it. The mod
finds the methods that call it and points them to a replacement that uses the new form. New towns get
their smithy orders as intended.

It contains no files from Player Settlement. Load it after Player Settlement. When Player Settlement
gets an official update for v1.5.7, this mod can be removed at any time; it stores nothing in saves.

Build: `dotnet build -c Release` in `src/`; output lands in `dist/PlayerSettlementTownFix`.

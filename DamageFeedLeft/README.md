# Damage Feed on the Left

Moves the battle damage feed ("46 Damage Delivered", "51 Looter"...) from the middle of the screen
to the left side, just above the message log. Bannerlord v1.5.7.

Two sliders in Options > Mod Options > Damage Feed on the Left adjust the position, even during a battle:
distance from the left edge, and height from the bottom.

**How it works:** a Harmony postfix on the game's `SingleplayerPersonalKillFeedWidget.OnUpdate` sets its
alignment and margins. Replacing the layout XML (`SingleplayerKillfeed.xml`) is avoided because the game
ships a precompiled copy of its layouts, and because a copy would go stale after game updates.

Needs Harmony, ButterLib, UIExtenderEx and MCM.

Build: `dotnet build -c Release` in `src/`; output lands in `dist/DamageFeedLeft`.

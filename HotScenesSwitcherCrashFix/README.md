# HotScenes Position Switcher - Crash Fix

Stops a crash in Bannerlord v1.5.7 with **Hot Scenes Position Switcher** v0.6.1:

    NullReferenceException at SceneTextureProvider.SetTargetSize(int width, int height)

**When it happens:** a HotScenes scene plays and closes normally, then any other cutscene popup
opens in the same game session (HotScenes, wedding, birth...).

**Why:** Position Switcher resizes the shared cutscene window and restores it on close. The game
drops the old scene on close, so when the next popup opens it sees a changed size and tries to
resize a scene that is not loaded yet.

**Fix:** one Harmony prefix skips the resize while no scene is loaded. The window requests the
resize again when the new scene arrives, so the picture still gets the right size.

It contains no files from either mod. Load it after Position Switcher.

Build: `dotnet build -c Release` in `src/`; output lands in `dist/HotScenesSwitcherCrashFix`.

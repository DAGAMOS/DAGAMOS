# Quad Bike

Adds the "ATV-M4" military quad bike to Bannerlord. You get one in your inventory the first time you are on the
campaign map, with its own armor kit. Put them in your **horse** and **horse armor** slots and ride in battles, towns
and villages.

![The model](preview.png)

- Get on and off, steer, and fight from it exactly like a horse. You can run people over too.
- Hold the back key to brake hard. The settings page has a slider for how hard.
- The wheels roll and steer, and the quad tilts with the ground under each wheel.
- The engine starts when you get on and revs with your speed. Driving fast throws up dust.
- Riders hold the handlebars while their weapons are put away.
- Out of health, it blows up (no extra damage) and stays as a smoking wreck. Like a horse, it can be lost that way.
- The armor kit protects it better than any horse armor and doesn't show. It fits only the quad, and horse armor doesn't fit the quad.
- Parked, it stays put, even when something hits it.
- Companions can ride one too.
- Not sold in shops. **Options > Mod Options > Quad Bike** has a button for more, plus engine sound, hands on the
  handlebars, seat height and paint brightness.

## Requirements
Mount & Blade II: Bannerlord 1.5.7, Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5.

## How it works
The game has no vehicles, so the quad bike is a horse that is never drawn. The horse does the riding and fighting, and
the mod draws a quad in its place and moves the wheels to match. That is why it turns and jumps like a horse.

## Code tour
- `Module/ModuleData/quadbike_items.xml`: the quad and its armor as game items: speed, health, protection.
- `Module/ModuleData/quadbike_monsters.xml`: the kind of mount it is: it never rears or runs off.
- `src/Patches.cs`: shows the quad wherever the game wants to draw that horse, and keeps a parked quad from bolting.
- `src/QuadBehavior.cs`: keeps track of every quad in a battle.
- `src/Bike.cs`: one quad: follows the horse, places the wheels on the ground, puts hands on the handlebars, wreck.
- `src/Motion.cs`: how far the wheels roll and steer.
- `src/Brakes.cs`: stops the quad quickly when you pull back.
- `src/EngineSound.cs`: plays the engine.
- `src/ModelFile.cs`, `src/Models.cs`, `src/Paint.cs`: load the 3D model and choose its colors.
- `src/GiveBehavior.cs`: puts the quad in your inventory.
- `src/Settings.cs`: the settings page.
- `tools/`: makes the model (`make_quad.py`), its preview and the sounds (`make_sounds.py`) from scratch.
- `tests/`: checks the model, the wheel motion and the item files. Run `dotnet run` there.

Build with `dotnet build -c Release` inside `src`; the finished module lands in `dist/QuadBike`.

# Homing Projectiles

A Bannerlord mod that makes arrows, bolts and thrown weapons curve toward enemies in flight.
By default only your own projectiles do it.

Settings are under **Options > Mod Options > Homing Projectiles**. Press **J** in a battle to turn homing on or off.

- **Whose projectiles**: mine (on), my side's (off), enemies' (off).
- **Turning strength**: degrees per second a projectile can turn (default 180).
- **Targeting angle**: how far off your aim an enemy can be (default 25 degrees).
- **Targeting range**: default 150 meters.
- **Aim for the head**: off means the chest.
- **Only targets in the open**: skips enemies behind walls, hills or your own troops.

Catapult and ballista shots are left alone.

## Requirements
- Mount & Blade II: Bannerlord 1.5.7 (Steam)
- Harmony, ButterLib, UIExtenderEx and Mod Configuration Menu v5

## Code tour
- `Module/SubModule.xml`: tells the game about the mod and what it needs loaded first.
- `src/SubModule.cs`: entry point. Adds the steering code to every 3D scene.
- `src/Settings.cs`: the MCM page.
- `src/HomingBehavior.cs`: every frame, picks a target for each projectile in the air and turns it that way.
- `src/HomingMath.cs`: the geometry: leading a moving target, turning by a limited angle, scoring targets.
- `tests/`: flies simulated arrows with gravity and checks they hit. Run `dotnet run` in that folder.

## How it works
The game has a function to read a projectile's velocity (its direction and speed) and one to change it.
We turn the direction a little each frame and keep the speed as it is, so steering doesn't change the damage.
Collisions, armor and shields are still handled by the game. A projectile that flies past its target stops homing.

## How it's built
Run `dotnet build -c Release` inside `src/`. The finished module lands in `dist/HomingProjectiles`;
copy that folder into the game's `Modules` folder.

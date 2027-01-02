# Homing Projectiles and Cheats

A Bannerlord cheat mod. Everything has its own switch under **Options > Mod Options > Homing Projectiles and Cheats**.

## Campaign cheats
- **Free smithing materials**: forging, smelting and refining use up no materials. Stamina is still used.
- **Add items / Add troops**: in the inventory or party screen, click an item or troop and press **Ctrl+K** for 10 more.
  The key and the amount can be changed. If nothing is clicked, the one under the mouse is used.
  Quest items, lords and companions can't be copied. A selected prisoner gives more prisoners.
- **Ctrl+click teleport**: on the campaign map, hold Ctrl and left-click to move your party there.
  Clicking a town, castle or village takes you to its entrance. It refuses places your party can't stand,
  and doesn't work in a menu, battle or siege. It replaces the game's Ctrl+click parley on settlements;
  parley with parties on the map still works.
- **No death in childbirth**: mothers never die while giving birth, anywhere in the world. Stillbirths can still happen.

## Unlimited projectiles
Your arrows, bolts and thrown weapons refill after every shot, in any battle or arena. Only affects you.

## Homing projectiles
Arrows, bolts and thrown weapons curve toward enemies in flight. By default only your own do it.
Press **J** in a battle to turn homing on or off.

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
- `src/SmithingCheat.cs`: changes the smithy's material costs to zero.
- `src/AddCheat.cs`: Ctrl+K in the inventory and party screens.
- `src/TeleportCheat.cs`: Ctrl+click on the campaign map.
- `src/UnlimitedAmmoBehavior.cs`: refills your ammo after each shot.
- `src/PoseCheck.cs`: when a campaign loads, corrects the game's animation list if it was filled too early (this makes characters lie sideways in the menus).
- `src/ChildbirthCheat.cs`: stops deaths whose reason is childbirth.
- `src/Keys.cs`: keyboard helpers.
- `src/HomingBehavior.cs`: every frame, picks a target for each projectile in the air and turns it that way.
- `src/HomingMath.cs`: the geometry: leading a moving target, turning by a limited angle, scoring targets.
- `tests/`: flies simulated arrows with gravity and checks they hit. Run `dotnet run` in that folder.

## How homing works
The game has a function to read a projectile's velocity (its direction and speed) and one to change it.
We turn the direction a little each frame and keep the speed as it is, so steering doesn't change the damage.
Collisions, armor and shields are still handled by the game. A projectile that flies past its target stops homing.

## How it's built
Run `dotnet build -c Release` inside `src/`. The finished module lands in `dist/HomingProjectiles`;
copy that folder into the game's `Modules` folder.

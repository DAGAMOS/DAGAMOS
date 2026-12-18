# Battle Overview Map

A minimap for Mount & Blade II: Bannerlord battles (built for game v1.5.7).

- Press **B** (changeable) to show or hide the map, or **hold Left Alt** to peek at it.
- The ground is colored by height (green low, tan and brown higher, pale on top), with hill shading
  and faint contour lines every 5 m. Ground outside the battle border is darker.
- Dots: **blue** = your side, **green** = allies, **red** = enemies. Riders and heroes get bigger dots.
  You are the **white arrow**, pointing where you look. When you're dead or commanding from the sky,
  a white ring shows where the camera is.
- Settings live in **Options > Mod Options > Battle Overview Map** (needs MCM): key, size, corner,
  opacity, dot size, terrain on/off, banner colors.

Requires: Harmony, ButterLib, UIExtenderEx, MCM (load them above this mod).

## How it works (short tour of `src/`)

| File | What it does |
| --- | --- |
| `SubModule.cs` | Entry point. Adds `BattleMapView` to every scene. |
| `BattleMapView.cs` | Runs in the battle: handles the keys, and each frame writes everyone's position into `MapData`. |
| `TerrainBuilder.cs` | First time the map opens in a battle: asks the game for ground heights on a 256x256 grid and paints the relief picture. |
| `PngWriter.cs` | Packs that picture as a PNG, which the game turns into a texture (`Texture.CreateFromMemory`). |
| `Shapes.cs` | Draws the little white dot, ring, arrow and square pictures (tinted at draw time). |
| `BattleMapWidget.cs` | Our own UI widget. Draws the frame, terrain, dots and arrow every frame. |
| `Settings.cs` | The MCM settings page. |

## Build

```
cd BattleOverviewMap/src
dotnet build -c Release
```

The finished mod folder appears in `BattleOverviewMap/dist/BattleOverviewMap`; copy it into the game's `Modules` folder.

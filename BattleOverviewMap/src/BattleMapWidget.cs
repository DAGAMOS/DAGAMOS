// The game's UI uses Vector2 from its own System.Numerics.Vectors.dll, which is a different
// type from the Vector2 built into .NET Framework. This picks the game's one.
extern alias GameVectors;
using Vector2 = GameVectors::System.Numerics.Vector2;
using System;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.Library;
using TaleWorlds.TwoDimension;
using NativeTexture = TaleWorlds.Engine.Texture;
using UITexture = TaleWorlds.TwoDimension.Texture;

namespace BattleOverviewMap
{
    // Our own kind of UI widget. The game finds it by its class name, so the layout file
    // (GUI/Prefabs/BattleOverviewMap.xml) can say <BattleMapWidget ... />.
    // Every frame it draws: a dark frame, the terrain picture, a dot per soldier, and you.
    public class BattleMapWidget : Widget
    {
        public BattleMapWidget(UIContext context) : base(context) { }

        protected override void OnUpdate(float dt)
        {
            base.OnUpdate(dt);
            Settings s = SubModule.CurrentSettings;
            // We stay "visible" to the UI system at all times (so this keeps running) and simply
            // draw nothing in OnRender while the map is switched off.

            if (MapData.BigMap && ParentWidget != null)
            {
                // Big map: centered, 90% of the screen height.
                float big = ParentWidget.Size.Y * _inverseScaleToUse * 0.9f;
                SuggestedWidth = big;
                SuggestedHeight = big;
                HorizontalAlignment = HorizontalAlignment.Center;
                VerticalAlignment = VerticalAlignment.Center;
            }
            else
            {
                // Size and corner come from the settings, so changes apply right away.
                SuggestedWidth = s.MapSize;
                SuggestedHeight = s.MapSize;
                int corner = s.Corner?.SelectedIndex ?? 0;
                HorizontalAlignment = (corner == 1 || corner == 3) ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                VerticalAlignment = (corner == 2 || corner == 3) ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            }
            // Tucked right into the corner, so it takes as little space as possible.
            MarginTop = 0f; MarginBottom = 0f; MarginLeft = 0f; MarginRight = 0f;
        }

        protected override void OnRender(TwoDimensionContext twoDimensionContext, TwoDimensionDrawContext drawContext)
        {
            base.OnRender(twoDimensionContext, drawContext);
            if (!MapData.Visible || _failed) return;
            try
            {
                RenderMap(drawContext);
            }
            catch (Exception e)
            {
                // A drawing problem should never crash the game: switch the map off and say why.
                _failed = true;
                InformationManager.DisplayMessage(new InformationMessage(
                    "Battle Overview Map could not draw and turned itself off: " + e.Message, Colors.Red));
            }
        }

        private static bool _failed;

        private void RenderMap(TwoDimensionDrawContext drawContext)
        {
            Settings s = SubModule.CurrentSettings;
            Shapes.EnsureCreated();

            float w = Size.X, h = Size.Y;            // Our size in screen pixels.
            float alpha = (MapData.BigMap ? Math.Max(s.Opacity, 0.9f) : s.Opacity) * Context.ContextAlpha;
            int shape = s.MapShape?.SelectedIndex ?? 0;

            // Background: in the square style a thin dark frame. Round and faded styles have
            // their see-through edges built into the picture itself.
            float border = shape == 0 ? 2f * _scaleToUse : 0f;
            if (shape == 0) Draw(drawContext, Shapes.Square, 0f, 0f, w, h, new Color(0.05f, 0.04f, 0.03f, 1f), alpha);
            float mx = border, my = border, mw = w - 2f * border, mh = h - 2f * border;
            if (MapData.DisplayTexture != null)
                Draw(drawContext, MapData.DisplayTexture, mx, my, mw, mh, Color.White, alpha);

            float dot = s.DotSize * _scaleToUse * (MapData.BigMap ? 1.4f : 1f);
            float pixelsPerMeter = mw / MapData.WorldSize;

            // Siege weapons and ships, under the soldiers (soldiers stand on ships).
            var objects = MapData.Objects;
            for (int i = 0; i < objects.Count; i++)
            {
                MapObject o = objects[i];
                float cx = mx + o.U * mw, cy = my + o.V * mh;
                float a = (o.Faded ? alpha * 0.45f : alpha) * TerrainBuilder.ShapeAlpha(shape, o.U, o.V);
                if (a <= 0.01f) continue;
                if (o.Kind == ObjectKind.Ship)
                {
                    float len = Math.Max(o.LengthM * pixelsPerMeter, dot * 3f);
                    float wid = Math.Max(o.WidthM * pixelsPerMeter, dot * 1.2f);
                    float rim = 1.5f * _scaleToUse;
                    Draw(drawContext, Shapes.Hull, cx - wid / 2f - rim, cy - len / 2f - rim, wid + 2f * rim, len + 2f * rim,
                         new Color(0.05f, 0.04f, 0.03f, 0.9f), a, o.AngleDegrees);
                    Color hull = new Color(o.Color.Red * 0.55f + 0.25f, o.Color.Green * 0.55f + 0.2f, o.Color.Blue * 0.55f + 0.15f, 1f);
                    Draw(drawContext, Shapes.Hull, cx - wid / 2f, cy - len / 2f, wid, len, hull, a, o.AngleDegrees);
                }
                else
                {
                    float size = dot * 2.6f;
                    Draw(drawContext, Shapes.Siege, cx - size * 0.6f, cy - size * 0.6f, size * 1.2f, size * 1.2f,
                         new Color(0f, 0f, 0f, 0.8f), a);
                    Draw(drawContext, Shapes.Siege, cx - size / 2f, cy - size / 2f, size, size, o.Color, a);
                }
            }

            // Casualties: the fallen soldier's symbol grows to 1.8x and fades out.
            var fallen = MapData.Casualties;
            for (int i = 0; i < fallen.Count; i++)
            {
                Casualty c = fallen[i];
                float t = Math.Min(c.Age / MapData.CasualtyFadeSeconds, 1f);
                float size = dot * (c.Shape == UnitShape.Infantry ? 1f : 1.35f) * (1f + 0.8f * t);
                float fade = alpha * (1f - t) * (1f - t) * TerrainBuilder.ShapeAlpha(shape, c.U, c.V);
                if (fade <= 0.01f) continue;
                NativeTexture pic = PictureFor(c.Shape);
                float cx = mx + c.U * mw, cy = my + c.V * mh;
                Draw(drawContext, pic, cx - size * 0.65f, cy - size * 0.65f, size * 1.3f, size * 1.3f,
                     new Color(0f, 0f, 0f, 0.7f), fade);
                Draw(drawContext, pic, cx - size / 2f, cy - size / 2f, size, size, c.Color, fade);
            }

            // Soldiers: dot = infantry, triangle = ranged, diamond = cavalry.
            var dots = MapData.Dots;
            for (int i = 0; i < dots.Count; i++)
            {
                MapDot d = dots[i];
                NativeTexture pic = PictureFor(d.Shape);
                float size = dot * d.SizeScale * (d.Shape == UnitShape.Infantry ? 1f : 1.35f);
                float cx = mx + d.U * mw, cy = my + d.V * mh;
                float da = alpha * TerrainBuilder.ShapeAlpha(shape, d.U, d.V);
                if (da <= 0.01f) continue;
                // A dark outline (slightly larger black copy) makes colors readable on any ground.
                Draw(drawContext, pic, cx - size * 0.65f, cy - size * 0.65f, size * 1.3f, size * 1.3f,
                     new Color(0f, 0f, 0f, 0.7f), da);
                Draw(drawContext, pic, cx - size / 2f, cy - size / 2f, size, size, d.Color, da);
            }

            // The camera (only when you're not on the field yourself, e.g. dead or commanding).
            if (MapData.HasCamera && !MapData.HasPlayer)
            {
                float c = dot * 3f;
                Draw(drawContext, Shapes.Ring, mx + MapData.CameraU * mw - c / 2f, my + MapData.CameraV * mh - c / 2f,
                     c, c, new Color(1f, 1f, 1f, 0.9f), alpha);
            }

            // You: a white arrow with a dark outline, pointing where you look.
            if (MapData.HasPlayer)
            {
                float a = dot * 4f;
                float px = mx + MapData.PlayerU * mw, py = my + MapData.PlayerV * mh;
                Draw(drawContext, Shapes.Arrow, px - a * 0.6f, py - a * 0.6f, a * 1.2f, a * 1.2f,
                     new Color(0f, 0f, 0f, 0.85f), alpha, MapData.PlayerAngleDegrees);
                Draw(drawContext, Shapes.Arrow, px - a / 2f, py - a / 2f, a, a,
                     new Color(1f, 1f, 1f, 1f), alpha, MapData.PlayerAngleDegrees);
            }
        }

        private static NativeTexture PictureFor(UnitShape shape) =>
            shape == UnitShape.Cavalry ? Shapes.Diamond : shape == UnitShape.Ranged ? Shapes.Triangle : Shapes.Dot;

        // Draws a picture inside this widget at (x, y) with size (w, h), all in screen pixels
        // measured from our top-left corner. Optional rotation (degrees, clockwise) about its center.
        private void Draw(TwoDimensionDrawContext drawContext, NativeTexture texture, float x, float y, float w, float h,
                          Color color, float alpha, float rotationDegrees = 0f)
        {
            UITexture uiTexture = Wrap(texture);
            if (uiTexture == null || !uiTexture.IsValid) return;

            Rectangle2D rect = Rectangle2D.Create();
            rect.LocalPosition = new Vector2(x, y);
            rect.LocalScale = new Vector2(w, h);
            rect.LocalPivot = new Vector2(0.5f, 0.5f);
            rect.LocalRotation = rotationDegrees;
            rect.CalculateMatrixFrame(in AreaRect);

            SimpleMaterial material = drawContext.CreateSimpleMaterial();
            material.Reset(uiTexture);
            material.Color = color;
            material.AlphaFactor = alpha;
            if (drawContext.CircularMaskEnabled)
            {
                // Round map styles: cut this picture to the circle too.
                material.CircularMaskingEnabled = true;
                material.CircularMaskingCenter = drawContext.CircularMaskCenter;
                material.CircularMaskingRadius = drawContext.CircularMaskRadius;
                material.CircularMaskingSmoothingRadius = drawContext.CircularMaskSmoothingRadius;
            }

            ImageDrawObject drawObject = ImageDrawObject.Create(in rect, in Vec2.Zero, in Vec2.One);
            drawObject.Scale = _scaleToUse;
            drawContext.Draw(material, in drawObject);
        }

        // The UI draws "UI textures", which are thin wrappers around engine textures.
        // We make each wrapper once and reuse it.
        private static readonly System.Collections.Generic.Dictionary<NativeTexture, UITexture> Wrappers =
            new System.Collections.Generic.Dictionary<NativeTexture, UITexture>();

        private static UITexture Wrap(NativeTexture texture)
        {
            if (texture == null) return null;
            if (!Wrappers.TryGetValue(texture, out UITexture wrapped))
            {
                if (Wrappers.Count > 32) Wrappers.Clear();   // Old battles' terrain pictures.
                wrapped = new UITexture(new TaleWorlds.Engine.GauntletUI.EngineTexture(texture));
                Wrappers[texture] = wrapped;
            }
            return wrapped;
        }
    }
}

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

        // Which part of the battlefield the map shows: a square window starting at (_u0, _v0)
        // that is _span wide, in "whole map" units (0..1). Whole battlefield = (0, 0, 1).
        private float _u0, _v0, _span = 1f;
        private float _mx, _my, _mw, _mh;
        private int _shape;

        // Turns a whole-map position into a spot on screen, plus how visible it should be there
        // (0 outside the map, fading toward the edge for round/faded shapes).
        private bool ToScreen(float u, float v, out float x, out float y, out float visible)
        {
            float su = (u - _u0) / _span, sv = (v - _v0) / _span;
            x = _mx + su * _mw; y = _my + sv * _mh;
            visible = (su < 0f || su > 1f || sv < 0f || sv > 1f) ? 0f : TerrainBuilder.ShapeAlpha(_shape, su, sv);
            return visible > 0.01f;
        }

        private void RenderMap(TwoDimensionDrawContext drawContext)
        {
            Settings s = SubModule.CurrentSettings;
            Shapes.EnsureCreated();

            float w = Size.X, h = Size.Y;            // Our size in screen pixels.
            float alpha = (MapData.BigMap ? Math.Max(s.Opacity, 0.9f) : s.Opacity) * Context.ContextAlpha;
            _shape = s.MapShape?.SelectedIndex ?? 0;

            // Follow mode: a zoomed-in window centered on you (or the camera if you're down).
            bool follow = s.FollowPlayer && !MapData.BigMap;
            if (follow)
            {
                _span = Math.Min(1f, 2f * s.FollowRadius / MapData.WorldSize);
                float cu = MapData.HasPlayer ? MapData.PlayerU : MapData.CameraU;
                float cv = MapData.HasPlayer ? MapData.PlayerV : MapData.CameraV;
                // Keep the window on the battlefield: near the edge the map stops moving and
                // your arrow moves off-center instead.
                _u0 = Math.Max(0f, Math.Min(1f - _span, cu - _span / 2f));
                _v0 = Math.Max(0f, Math.Min(1f - _span, cv - _span / 2f));
            }
            else { _u0 = 0f; _v0 = 0f; _span = 1f; }

            // Background: in the square style a thin dark frame.
            float border = _shape == 0 ? 2f * _scaleToUse : 0f;
            if (_shape == 0) Draw(drawContext, Shapes.Square, 0f, 0f, w, h, new Color(0.05f, 0.04f, 0.03f, 1f), alpha);
            _mx = border; _my = border; _mw = w - 2f * border; _mh = h - 2f * border;

            if (!follow)
            {
                // Whole battlefield: the picture already has the round/faded edges built in.
                if (MapData.DisplayTexture != null)
                    Draw(drawContext, MapData.DisplayTexture, _mx, _my, _mw, _mh, Color.White, alpha);
            }
            else
            {
                // Zoomed: draw only the part of the picture around you. Round/faded edges come
                // from a mask picture laid over it, because the cut-out moves with you.
                if (MapData.FlatTexture != null)
                    DrawPart(drawContext, MapData.FlatTexture, _mx, _my, _mw, _mh,
                             new Vec2(_u0, _v0), new Vec2(_u0 + _span, _v0 + _span), Color.White, alpha,
                             _shape == 0 ? null : Shapes.MaskFor(_shape));
            }

            float zoom = 1f / _span;
            float dot = s.DotSize * _scaleToUse * (MapData.BigMap ? 1.4f : 1f) * (follow ? Math.Min(1.8f, (float)Math.Sqrt(zoom)) : 1f);
            float pixelsPerMeter = _mw / (MapData.WorldSize * _span);

            // Siege weapons and ships, under the soldiers (soldiers stand on ships).
            var objects = MapData.Objects;
            for (int i = 0; i < objects.Count; i++)
            {
                MapObject o = objects[i];
                if (!ToScreen(o.U, o.V, out float cx, out float cy, out float vis)) continue;
                float a = (o.Faded ? alpha * 0.45f : alpha) * vis;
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
                if (!ToScreen(c.U, c.V, out float cx, out float cy, out float vis)) continue;
                float t = Math.Min(c.Age / MapData.CasualtyFadeSeconds, 1f);
                float size = dot * (c.Shape == UnitShape.Infantry ? 1f : 1.35f) * (1f + 0.8f * t);
                float fade = alpha * (1f - t) * (1f - t) * vis;
                if (fade <= 0.01f) continue;
                NativeTexture pic = PictureFor(c.Shape);
                Draw(drawContext, pic, cx - size * 0.65f, cy - size * 0.65f, size * 1.3f, size * 1.3f,
                     new Color(0f, 0f, 0f, 0.7f), fade);
                Draw(drawContext, pic, cx - size / 2f, cy - size / 2f, size, size, c.Color, fade);
            }

            // Soldiers: dot = infantry, triangle = ranged, diamond = cavalry.
            var dots = MapData.Dots;
            for (int i = 0; i < dots.Count; i++)
            {
                MapDot d = dots[i];
                if (!ToScreen(d.U, d.V, out float cx, out float cy, out float vis)) continue;
                NativeTexture pic = PictureFor(d.Shape);
                float size = dot * d.SizeScale * (d.Shape == UnitShape.Infantry ? 1f : 1.35f);
                float da = alpha * vis;
                // A dark outline (slightly larger black copy) makes colors readable on any ground.
                Draw(drawContext, pic, cx - size * 0.65f, cy - size * 0.65f, size * 1.3f, size * 1.3f,
                     new Color(0f, 0f, 0f, 0.7f), da);
                Draw(drawContext, pic, cx - size / 2f, cy - size / 2f, size, size, d.Color, da);
            }

            // The camera (only when you're not on the field yourself, e.g. dead or commanding).
            if (MapData.HasCamera && !MapData.HasPlayer && ToScreen(MapData.CameraU, MapData.CameraV, out float camX, out float camY, out float camVis))
            {
                float c = dot * 3f;
                Draw(drawContext, Shapes.Ring, camX - c / 2f, camY - c / 2f, c, c, new Color(1f, 1f, 1f, 0.9f), alpha * camVis);
            }

            // You: a white arrow with a dark outline, pointing where you look.
            if (MapData.HasPlayer && ToScreen(MapData.PlayerU, MapData.PlayerV, out float px, out float py, out float pVis))
            {
                float a = dot * 4f;
                Draw(drawContext, Shapes.Arrow, px - a * 0.6f, py - a * 0.6f, a * 1.2f, a * 1.2f,
                     new Color(0f, 0f, 0f, 0.85f), alpha * pVis, MapData.PlayerAngleDegrees);
                Draw(drawContext, Shapes.Arrow, px - a / 2f, py - a / 2f, a, a,
                     new Color(1f, 1f, 1f, 1f), alpha * pVis, MapData.PlayerAngleDegrees);
            }
        }

        // Draws part of a picture (uvMin..uvMax) into a rectangle. If a mask is given, it is laid
        // over the whole map area and its see-through parts cut the picture away.
        private void DrawPart(TwoDimensionDrawContext drawContext, NativeTexture texture, float x, float y, float w, float h,
                              Vec2 uvMin, Vec2 uvMax, Color color, float alpha, NativeTexture mask)
        {
            UITexture uiTexture = Wrap(texture);
            if (uiTexture == null || !uiTexture.IsValid || w <= 0f || h <= 0f) return;

            Rectangle2D rect = Rectangle2D.Create();
            rect.LocalPosition = new Vector2(x, y);
            rect.LocalScale = new Vector2(w, h);
            rect.CalculateMatrixFrame(in AreaRect);

            SimpleMaterial material = drawContext.CreateSimpleMaterial();
            material.Reset(uiTexture);
            material.Color = color;
            material.AlphaFactor = alpha;
            UITexture uiMask = Wrap(mask);
            if (uiMask != null && uiMask.IsValid)
            {
                // The same settings the game's own masked images use: the mask covers the map area.
                material.OverlayEnabled = true;
                material.OverlayTexture = uiMask;
                material.UseOverlayAlphaAsMask = true;
                material.StartCoordinate = new Vector2(x, y);
                material.Size = new Vector2(w, h);
                material.OverlayXOffset = 0f;
                material.OverlayYOffset = 0f;
                material.OverlayTextureWidth = w;     // One mask stretched over the whole picture.
                material.OverlayTextureHeight = h;
                material.Scale = _scaleToUse;
            }

            ImageDrawObject drawObject = ImageDrawObject.Create(in rect, in uvMin, in uvMax);
            drawObject.Scale = _scaleToUse;
            drawContext.Draw(material, in drawObject);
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

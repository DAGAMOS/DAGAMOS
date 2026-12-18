// The game's UI uses Vector2 from its own System.Numerics.Vectors.dll, which is a different
// type from the Vector2 built into .NET Framework. This picks the game's one.
extern alias GameVectors;
using Vector2 = GameVectors::System.Numerics.Vector2;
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

            // Size and corner come from the settings, so changes apply right away.
            SuggestedWidth = s.MapSize;
            SuggestedHeight = s.MapSize;
            int corner = s.Corner?.SelectedIndex ?? 0;
            HorizontalAlignment = (corner == 1 || corner == 3) ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            VerticalAlignment = (corner == 2 || corner == 3) ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            // Leave room at the top/bottom so we don't cover the game's own compass and health bars.
            MarginTop = 70f; MarginBottom = 120f; MarginLeft = 20f; MarginRight = 20f;
        }

        protected override void OnRender(TwoDimensionContext twoDimensionContext, TwoDimensionDrawContext drawContext)
        {
            base.OnRender(twoDimensionContext, drawContext);
            if (!MapData.Visible || _failed) return;
            try
            {
                RenderMap(drawContext);
            }
            catch (System.Exception e)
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
            float alpha = s.Opacity * Context.ContextAlpha;
            float border = 2f * _scaleToUse;

            // Frame + background.
            Draw(drawContext, Shapes.Square, 0f, 0f, w, h, new Color(0.05f, 0.04f, 0.03f, 1f), alpha);
            float mx = border, my = border, mw = w - 2f * border, mh = h - 2f * border;
            if (s.ShowTerrain && MapData.TerrainTexture != null)
                Draw(drawContext, MapData.TerrainTexture, mx, my, mw, mh, Color.White, alpha);
            else
                Draw(drawContext, Shapes.Square, mx, my, mw, mh, new Color(0.16f, 0.17f, 0.15f, 1f), alpha);

            // Soldiers.
            float dot = s.DotSize * _scaleToUse;
            var dots = MapData.Dots;
            for (int i = 0; i < dots.Count; i++)
            {
                MapDot d = dots[i];
                float size = dot * d.SizeScale;
                // A dark outline (slightly larger black dot) makes colors readable on any ground.
                Draw(drawContext, Shapes.Dot, mx + d.U * mw - size * 0.65f, my + d.V * mh - size * 0.65f,
                     size * 1.3f, size * 1.3f, new Color(0f, 0f, 0f, 0.7f), alpha);
                Draw(drawContext, Shapes.Dot, mx + d.U * mw - size / 2f, my + d.V * mh - size / 2f,
                     size, size, d.Color, alpha);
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

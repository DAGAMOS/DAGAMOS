using System;
using TaleWorlds.Core;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI.BaseTypes;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using TaleWorlds.MountAndBlade.View.MissionViews;
using TaleWorlds.ScreenSystem;

namespace BattleOverviewMap
{
    // Lives inside each battle ("mission"). It:
    //  - adds our UI layer (the map) to the battle screen,
    //  - listens for the show/hide key and Alt,
    //  - every frame, writes everyone's position into MapData for the widget to draw.
    // [DefaultView] tells the game to put this view into every scene that has a 3D battle screen.
    [DefaultView]
    public class BattleMapView : MissionView
    {
        private GauntletLayer _layer;
        private bool _toggledOn;
        private bool _terrainBuilt;

        // A Gauntlet "movie" needs a data source, even though our widget doesn't use one.
        private class EmptyVM : ViewModel { }

        public override void OnMissionScreenInitialize()
        {
            base.OnMissionScreenInitialize();
            MapData.Clear();
            _toggledOn = SubModule.CurrentSettings.ShowOnStart;
            if (MissionScreen == null) return;   // Safety: no battle screen, no map.

            try
            {
                // Order 100 puts the map above the 3D scene and below menus and pop-ups.
                _layer = new GauntletLayer("BattleOverviewMap", 100);
                _layer.LoadMovie("BattleOverviewMap", new EmptyVM());
                MissionScreen.AddLayer(_layer);
            }
            catch (Exception e)
            {
                // If the map can't be set up, skip it for this battle instead of crashing the game.
                _layer = null;
                InformationManager.DisplayMessage(new InformationMessage(
                    "Battle Overview Map could not start in this battle: " + e.Message, Colors.Red));
            }
        }

        public override void OnMissionScreenFinalize()
        {
            if (_layer != null && MissionScreen != null)
            {
                MissionScreen.RemoveLayer(_layer);
                _layer = null;
            }
            MapData.Clear();
            base.OnMissionScreenFinalize();
        }

        public override void OnMissionScreenTick(float dt)
        {
            base.OnMissionScreenTick(dt);
            try
            {
                Tick();
            }
            catch (Exception e)
            {
                // Never let a map problem crash the battle: hide the map and report once.
                MapData.Visible = false;
                if (!_reportedError)
                {
                    _reportedError = true;
                    InformationManager.DisplayMessage(new InformationMessage(
                        "Battle Overview Map hit an error and turned itself off for this battle: " + e.Message, Colors.Red));
                }
            }
        }

        private bool _reportedError;

        private void Tick()
        {
            Settings s = SubModule.CurrentSettings;
            if (_reportedError || _layer == null || !s.Enabled || Mission == null || !IsBattleMode(Mission.Mode)
                || MissionScreen.IsPhotoModeEnabled)
            {
                MapData.Visible = false;
                return;
            }

            // Keys. Ignored while you type in a text box (chat, console, and so on).
            if (!IsTyping())
            {
                if (Enum.TryParse(s.ToggleKey?.SelectedValue, out InputKey key) && Input.IsKeyPressed(key))
                    _toggledOn = !_toggledOn;
            }
            bool altHeld = s.ShowWhileAlt && Input.IsKeyDown(InputKey.LeftAlt);
            bool visible = _toggledOn || altHeld;
            MapData.Visible = visible;
            if (!visible) return;

            // The first time the map opens in this battle, paint the terrain (takes a moment).
            if (!_terrainBuilt)
            {
                _terrainBuilt = true;
                TerrainBuilder.ComputeWorldArea(Mission);
                MapData.TerrainTexture = TerrainBuilder.Build(Mission, s.DarkenOutside, s.ShowObjects);
            }

            UpdateDots(s);
        }

        private void UpdateDots(Settings s)
        {
            MapData.Dots.Clear();
            MapData.HasPlayer = false;

            foreach (Agent agent in Mission.Agents)
            {
                // Horses aren't drawn on their own: the rider's dot stands for both.
                if (!agent.IsActive() || agent.IsMount) continue;

                Vec3 p = agent.Position;
                if (!MapData.ToMap(p.x, p.y, out float u, out float v)) continue;

                if (agent.IsMainAgent)
                {
                    MapData.HasPlayer = true;
                    MapData.PlayerU = u; MapData.PlayerV = v;
                    Vec3 look = agent.LookDirection;
                    MapData.PlayerAngleDegrees = (float)(Math.Atan2(look.x, look.y) * 180.0 / Math.PI);
                    continue;
                }

                MapData.Dots.Add(new MapDot
                {
                    U = u,
                    V = v,
                    Color = ColorFor(agent, s),
                    SizeScale = agent.IsHero ? 1.6f : agent.HasMount ? 1.3f : 1f,
                });
            }

            // The camera, shown as a ring when you're not on the field.
            MapData.HasCamera = false;
            var camera = MissionScreen.CombatCamera;
            if (camera != null)
            {
                Vec3 c = camera.Position;
                MapData.HasCamera = MapData.ToMap(c.x, c.y, out MapData.CameraU, out MapData.CameraV);
            }
        }

        private static readonly Color YourTeam = new Color(0.30f, 0.60f, 1.00f, 1f);
        private static readonly Color Allies = new Color(0.35f, 0.85f, 0.35f, 1f);
        private static readonly Color Enemies = new Color(1.00f, 0.28f, 0.22f, 1f);
        private static readonly Color Neutral = new Color(0.85f, 0.85f, 0.85f, 1f);

        private static Color ColorFor(Agent agent, Settings s)
        {
            Team team = agent.Team;
            if (team == null) return Neutral;
            if (s.UseBannerColors)
            {
                Color c = Color.FromUint(team.Color);
                c.Alpha = 1f;
                return c;
            }
            if (team.IsPlayerTeam) return YourTeam;
            if (team.IsPlayerAlly) return Allies;
            return Enemies;
        }

        private static bool IsBattleMode(MissionMode mode) =>
            mode == MissionMode.Battle || mode == MissionMode.Deployment || mode == MissionMode.Stealth;

        private static bool IsTyping()
        {
            var layer = ScreenManager.FocusedLayer as GauntletLayer;
            return layer?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
        }
    }
}

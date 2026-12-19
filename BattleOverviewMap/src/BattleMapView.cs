using System;
using System.Collections.Generic;
using TaleWorlds.Engine;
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
            _lastDt = dt;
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
                    TerrainBuilder.Log("error: " + e);   // Full details go to the game's log file.
                    InformationManager.DisplayMessage(new InformationMessage(
                        "Battle Overview Map hit an error and turned itself off for this battle: " + e.Message, Colors.Red));
                }
            }
        }

        private bool _reportedError;
        private float _lastDt;
        private float _elapsed;     // Seconds since the battle screen opened.
        private bool _secondPass;

        private void Tick()
        {
            Settings s = SubModule.CurrentSettings;
            _elapsed += _lastDt;
            AgeCasualties(_lastDt);   // Even while hidden, so old ones don't flash when you reopen it.
            if (_reportedError || _layer == null || !s.Enabled || Mission == null || !IsMapMode(Mission.Mode, s)
                || MissionScreen.IsPhotoModeEnabled)
            {
                MapData.Visible = false;
                return;
            }

            // Keys. Ignored while you type in a text box (chat, console, and so on).
            if (!IsTyping())
            {
                if (Enum.TryParse(s.ToggleKey?.SelectedValue, out InputKey key) && Input.IsKeyPressed(key))
                {
                    _toggledOn = !_toggledOn;
                    if (!_toggledOn) MapData.BigMap = false;
                }
                if (Enum.TryParse(s.BigMapKey?.SelectedValue, out InputKey bigKey) && Input.IsKeyPressed(bigKey))
                    MapData.BigMap = !MapData.BigMap;
            }
            bool altHeld = s.ShowWhileAlt && Input.IsKeyDown(InputKey.LeftAlt);
            bool visible = _toggledOn || altHeld || MapData.BigMap;
            MapData.Visible = visible;
            if (!visible) return;

            // The first time the map opens in this battle, paint the terrain (takes a moment).
            // We wait 2 seconds into the battle first: right at the start the game is still
            // loading buildings and walls, so they'd be missing. A second pass at 12 seconds
            // catches anything that loaded late.
            if (MapData.TerrainPixels == null && _elapsed >= 2f)
            {
                TerrainBuilder.ComputeWorldArea(Mission);
                MapData.TerrainPixels = TerrainBuilder.Build(Mission, s.DarkenOutside, s.ShowObjects);
                MapData.DisplayKey = -1;
            }
            else if (MapData.TerrainPixels != null && !_secondPass && _elapsed >= 12f)
            {
                _secondPass = true;
                TerrainBuilder.Log("second pass");
                MapData.TerrainPixels = TerrainBuilder.Build(Mission, s.DarkenOutside, s.ShowObjects);
                MapData.DisplayKey = -1;   // Remake the texture below.
            }
            if (MapData.TerrainPixels == null)
            {
                MapData.Visible = false;   // Not ready yet (first 2 seconds).
                return;
            }

            // (Re)make the texture when the map shape or the terrain on/off setting changes.
            int shape = s.MapShape?.SelectedIndex ?? 0;
            int displayKey = shape * 2 + (s.ShowTerrain ? 1 : 0);
            if (displayKey != MapData.DisplayKey)
            {
                MapData.DisplayKey = displayKey;
                MapData.DisplayTexture?.ReleaseAfterNumberOfFrames(3);
                MapData.DisplayTexture = TerrainBuilder.MakeDisplayTexture(s.ShowTerrain ? MapData.TerrainPixels : null, shape);
                MapData.FlatTexture?.ReleaseAfterNumberOfFrames(3);
                MapData.FlatTexture = TerrainBuilder.MakeDisplayTexture(s.ShowTerrain ? MapData.TerrainPixels : null, 0);
            }

            UpdateDots(s);
        }

        private void UpdateDots(Settings s)
        {
            MapData.Dots.Clear();
            MapData.HasPlayer = false;
            // Walking around a town, village or castle (no fight going on): everyone who isn't
            // in your group is a grey neutral dot, even guards, instead of an "enemy" red.
            bool calm = Mission.Mode == MissionMode.StartUp;

            foreach (Agent agent in Mission.Agents)
            {
                if (!agent.IsActive()) continue;
                // Town animals (chickens, cats...) aren't people or horses: skip them.
                if (!agent.IsHuman && !agent.IsMount) continue;
                // A ridden horse isn't drawn: the rider's dot stands for both.
                if (agent.IsMount && agent.RiderAgent != null) continue;

                Vec3 p = agent.Position;
                if (!MapData.ToMap(p.x, p.y, out float u, out float v)) continue;

                // A horse with no rider (its rider fell, or it's a loose horse) gets a
                // small grey diamond, so it doesn't look like a fighting unit.
                if (agent.IsMount)
                {
                    MapData.Dots.Add(new MapDot
                    {
                        U = u, V = v, Color = Neutral, SizeScale = 0.75f, Shape = UnitShape.Cavalry,
                    });
                    continue;
                }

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
                    Color = calm && agent.Team != Mission.PlayerTeam ? Neutral : ColorFor(agent.Team, s),
                    SizeScale = agent.IsHero ? 1.5f : 1f,
                    Shape = agent.HasMount ? UnitShape.Cavalry
                          : agent.Equipment != null && agent.IsRangedCached ? UnitShape.Ranged
                          : UnitShape.Infantry,
                });
            }

            UpdateObjects(s);
            if (_loggedObjects && !_loggedFirstObjectFrame) { _loggedFirstObjectFrame = true; TerrainBuilder.Log("first map frame ready"); }

            // The camera, shown as a ring when you're not on the field.
            MapData.HasCamera = false;
            var camera = MissionScreen.CombatCamera;
            if (camera != null)
            {
                Vec3 c = camera.Position;
                MapData.HasCamera = MapData.ToMap(c.x, c.y, out MapData.CameraU, out MapData.CameraV);
            }
        }

        // ---------- Siege weapons and ships ----------

        // Finding them means looking through every object in the battle, so we only do that
        // once a second; in between we just read where the ones we found are now.
        private readonly List<MissionObject> _trackedObjects = new List<MissionObject>();
        private float _rescanTimer;
        private bool _loggedObjects, _loggedFirstObjectFrame;
        private int _loggedCount = -1;

        private void UpdateObjects(Settings s)
        {
            _rescanTimer -= _lastDt;
            if (_rescanTimer <= 0f)
            {
                _rescanTimer = 1f;
                _trackedObjects.Clear();
                foreach (MissionObject obj in Mission.ActiveMissionObjects)
                    if (obj is SiegeWeapon) _trackedObjects.Add(obj);
                AddShips(_trackedObjects);
                if (_trackedObjects.Count != _loggedCount)
                {
                    _loggedCount = _trackedObjects.Count;
                    TerrainBuilder.Log("tracking " + _trackedObjects.Count + " siege weapons/ships");
                }
                _loggedObjects = true;
            }

            if (_loggedObjects && !_loggedFirstObjectFrame) TerrainBuilder.Log("reading siege weapon/ship positions");
            MapData.Objects.Clear();
            BattleSideEnum playerSide = Mission.PlayerTeam?.Side ?? BattleSideEnum.None;
            foreach (MissionObject obj in _trackedObjects)
            {
                if (obj.IsDisabled) continue;
                WeakGameEntity entity = obj.GameEntity;
                if (!entity.IsValid) continue;
                MatrixFrame frame = entity.GetGlobalFrame();
                if (!MapData.ToMap(frame.origin.x, frame.origin.y, out float u, out float v)) continue;

                if (obj is SiegeWeapon weapon)
                {
                    Color color = weapon.Side == BattleSideEnum.None ? Neutral
                                : weapon.Side == playerSide ? YourTeam : Enemies;
                    MapData.Objects.Add(new MapObject
                    {
                        Kind = ObjectKind.SiegeWeapon, U = u, V = v, Color = color, Faded = weapon.IsDestroyed,
                    });
                }
                else
                {
                    // Ship size from its outline (bounding box), along its own forward direction.
                    BoundingBox box = entity.GetLocalBoundingBox();
                    float length = Math.Abs(box.max.y - box.min.y), width = Math.Abs(box.max.x - box.min.x);
                    if (width > length) { float t = width; width = length; length = t; }
                    Vec3 forward = frame.rotation.f;
                    Team team = ReadShipTeam(obj);
                    MapData.Objects.Add(new MapObject
                    {
                        Kind = ObjectKind.Ship, U = u, V = v,
                        Color = team != null ? ColorFor(team, s) : Neutral,
                        AngleDegrees = (float)(Math.Atan2(forward.x, forward.y) * 180.0 / Math.PI),
                        LengthM = Math.Min(Math.Max(length, 8f), 90f),
                        WidthM = Math.Min(Math.Max(width, 3f), 25f),
                        Faded = ReadShipBool(obj, "IsSinking"),
                    });
                }
            }
        }

        // Ships come from the War Sails (naval) expansion. We don't link to its code, so the map
        // still works without it: we recognise ships by their type name and read their team by name.
        // The expansion keeps every ship in a list on its "NavalShipsLogic" helper; we read it by name.
        private void AddShips(List<MissionObject> into)
        {
            try
            {
                foreach (MissionBehavior behavior in Mission.MissionBehaviors)
                {
                    if (behavior.GetType().Name != "NavalShipsLogic") continue;
                    if (behavior.GetType().GetProperty("AllShips")?.GetValue(behavior) is System.Collections.IEnumerable ships)
                        foreach (object ship in ships)
                            if (ship is MissionObject mo) into.Add(mo);
                    return;
                }
            }
            catch { /* No naval expansion, or it changed: just no ships. */ }
        }

        private static Team ReadShipTeam(MissionObject ship)
        {
            try { return ship.GetType().GetProperty("Team")?.GetValue(ship) as Team; }
            catch { return null; }
        }

        private static bool ReadShipBool(MissionObject ship, string property)
        {
            try { return ship.GetType().GetProperty(property)?.GetValue(ship) is bool b && b; }
            catch { return false; }
        }

        // ---------- Casualties ----------

        // The game calls this whenever someone leaves the battle. If they died or were knocked
        // out, we remember where, so the map can flash their symbol there.
        public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow blow)
        {
            base.OnAgentRemoved(affectedAgent, affectorAgent, agentState, blow);
            try
            {
                if (affectedAgent == null || affectedAgent.IsMount || affectedAgent.IsMainAgent) return;
                if (agentState != AgentState.Killed && agentState != AgentState.Unconscious) return;
                Vec3 p = affectedAgent.Position;
                if (!MapData.ToMap(p.x, p.y, out float u, out float v)) return;
                if (MapData.Casualties.Count > 400) MapData.Casualties.RemoveAt(0);
                MapData.Casualties.Add(new Casualty
                {
                    U = u, V = v,
                    Color = ColorFor(affectedAgent.Team, SubModule.CurrentSettings),
                    Shape = affectedAgent.HasMount ? UnitShape.Cavalry
                          : affectedAgent.IsRangedCached ? UnitShape.Ranged : UnitShape.Infantry,
                });
            }
            catch { /* Never let the map break the battle. */ }
        }

        // Ages each casualty and drops the ones that have finished fading.
        private static void AgeCasualties(float dt)
        {
            var list = MapData.Casualties;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                Casualty c = list[i];
                c.Age += dt;
                if (c.Age >= MapData.CasualtyFadeSeconds) list.RemoveAt(i);
                else list[i] = c;
            }
        }

        private static readonly Color YourTeam = new Color(0.30f, 0.60f, 1.00f, 1f);
        private static readonly Color Allies = new Color(0.35f, 0.85f, 0.35f, 1f);
        private static readonly Color Enemies = new Color(1.00f, 0.28f, 0.22f, 1f);
        private static readonly Color Neutral = new Color(0.85f, 0.85f, 0.85f, 1f);

        private static Color ColorFor(Team team, Settings s)
        {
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

        // When the map may show. Battles always; towns, villages, castles, hideouts,
        // arenas and tournaments too if that setting is on. Never during conversations,
        // trading or cutscenes.
        private static bool IsMapMode(MissionMode mode, Settings s) =>
            mode == MissionMode.Battle || mode == MissionMode.Deployment || mode == MissionMode.Stealth
            || (s.ShowOutsideBattles && (mode == MissionMode.StartUp || mode == MissionMode.Duel
                                         || mode == MissionMode.Tournament));

        private static bool IsTyping()
        {
            var layer = ScreenManager.FocusedLayer as GauntletLayer;
            return layer?.UIContext?.EventManager?.FocusedWidget is EditableTextWidget;
        }
    }
}

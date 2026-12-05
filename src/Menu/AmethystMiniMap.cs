using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Amethyst;

internal static class AmethystMiniMap
{
    private const float TextureScale = 0.25f;
    private const float Margin = 14f;
    private const float RightTopOffsetY = 150f;
    private const float TaskRefreshSeconds = 0.5f;
    private const float MapAlpha = 0.6f;
    private const float FadeSeconds = 0.5f;
    private const float HoldSeconds = 1.8f;
    private const float MarkerSize = 12f;

    private const float TickScale = 1.25f;
    private const float DefaultScale = 1.0f;
    private const int FadingCap = 64;

    private readonly struct MapSpec
    {
        internal MapSpec(float offX, float offY, float scale, float width, float height, float correctX = 0f, float correctY = 0f)
        {
            OffX = offX;
            OffY = offY;
            Scale = scale;
            Width = width;
            Height = height;
            CorrectX = correctX;
            CorrectY = correctY;
        }

        internal readonly float OffX;
        internal readonly float OffY;
        internal readonly float Scale;
        internal readonly float Width;
        internal readonly float Height;
        internal readonly float CorrectX;
        internal readonly float CorrectY;
    }

    private struct FadingPoint
    {
        internal Vector2 World;
        internal float StartAt;
    }

    private static readonly MapSpec Skeld = new MapSpec(277f, 77f, 11.5f, 980f, 561f);
    private static readonly MapSpec Mira = new MapSpec(115f, 240f, 9.25f, 760f, 554f);
    private static readonly MapSpec Polus = new MapSpec(8f, 21f, 10f, 832f, 575f);
    private static readonly MapSpec Airship = new MapSpec(162f, 107f, 6f, 800f, 425f);
    private static readonly MapSpec Fungle = new MapSpec(237f, 140f, 8.5f, 944f, 560f);

    private static readonly List<Vector2> TaskPoints = new List<Vector2>(64);
    private static readonly List<Vector2> SabotagePoints = new List<Vector2>(16);
    private static readonly List<FadingPoint> Fading = new List<FadingPoint>(64);
    private static readonly Dictionary<int, List<Vector2>> Tracked = new Dictionary<int, List<Vector2>>();

    private static GUIStyle _mapStyle;
    private static GUIStyle _taskStyle;
    private static GUIStyle _beanStyle;
    private static GUIStyle _progressStyle;

    private static int _taskMapId = int.MinValue;
    private static int _trackPlayer = int.MinValue;
    private static float _taskStamp = float.MinValue;
    private static float _sabStamp = float.MinValue;
    private static readonly HashSet<int> SabLive = new HashSet<int>();
    private static readonly Dictionary<int, List<Vector2>> SabLastPos = new Dictionary<int, List<Vector2>>();

    private static float _posX = -1f;
    private static float _posY = -1f;
    private static bool _posLoaded;
    private static bool _dragging;
    private static Vector2 _dragGrab;

    private static readonly Color TaskFill = new Color(1f, 0.86f, 0.22f, 0.95f);
    private static readonly Color SabotageTint = new Color(1f, 0.28f, 0.28f, 0.95f);
    private static readonly Color TaskEdge = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color SelfEdge = new Color(0f, 0f, 0f, 0.60f);
    private static readonly Color VisorTint = new Color(0.78f, 0.88f, 0.96f, 1f);

    internal static void DrawGui()
    {
        if (AmethystConfig.MiniMap == null || !AmethystConfig.MiniMap.Value) return;
        DrawGuiInner();
    }

    private static void DrawGuiInner()
    {
        if (ShipStatus.Instance == null) return;
        if (MeetingHud.Instance != null) return;

        MapBehaviour map = MapBehaviour.Instance;
        if (map != null && map.IsOpen) return;

        PlayerControl me = PlayerControl.LocalPlayer;
        if (me == null || me.Data == null || me.Data.IsDead) return;

        HudManager hud = HudManager.Instance;
        if (hud != null && hud.IsIntroDisplayed) return;

        int mapId = Patches.AmethystRpcGuard.CurrentMapId();
        if (!TryGetMapByShip(out Sprite sprite, out MapSpec spec, out bool mirror)) return;

        Texture2D texture = sprite.texture;
        if (texture == null) return;

        float drawW = spec.Width * TextureScale;
        float drawH = spec.Height * TextureScale;
        if (drawW < 1f || drawH < 1f) return;

        float scale = CurrentScale();
        float boxW = drawW * scale;
        float boxH = drawH * scale;

        float maxW = Mathf.Max(48f, Screen.width - Margin * 2f);
        float maxH = Mathf.Max(48f, Screen.height - Margin * 2f);
        float fit = Mathf.Min(1f, Mathf.Min(maxW / boxW, maxH / boxH));
        if (fit <= 0f) return;

        boxW *= fit;
        boxH *= fit;

        float k = boxW / drawW;
        if (k <= 0f) return;

        if (!_posLoaded)
        {
            _posLoaded = true;
            LoadPosition(boxW, boxH);
        }

        _posX = Mathf.Clamp(_posX, 0f, Mathf.Max(0f, Screen.width - boxW));
        _posY = Mathf.Clamp(_posY, 0f, Mathf.Max(0f, Screen.height - boxH));

        Rect rect = new Rect(_posX, _posY, boxW, boxH);
        HandleDrag(rect);

        Color prevColor = GUI.color;
        Matrix4x4 prevMatrix = GUI.matrix;
        try
        {
            if (mirror)
            {
                GUI.matrix = prevMatrix * Matrix4x4.TRS(
                    new Vector3(rect.xMin + rect.xMax, 0f, 0f),
                    Quaternion.identity,
                    new Vector3(-1f, 1f, 1f));
            }

            _mapStyle ??= new GUIStyle();
            _mapStyle.normal.background = texture;

            GUI.color = new Color(1f, 1f, 1f, MapAlpha);
            GUI.Box(rect, GUIContent.none, _mapStyle);
            GUI.color = Color.white;

            try
            {
                DrawTasks(rect, spec, k, mapId, me);
            }
            catch (Exception)
            {
                TaskPoints.Clear();
                SabotagePoints.Clear();
                GUI.color = Color.white;
            }

            try
            {
                DrawSelf(rect, spec, k, me);
            }
            catch (Exception)
            {
                GUI.color = Color.white;
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }
    }

    private static void LoadPosition(float boxW, float boxH)
    {
        ConfigEntry<float> x = AmethystConfig.MiniMapPosX;
        ConfigEntry<float> y = AmethystConfig.MiniMapPosY;

        _posX = x != null ? x.Value : -1f;
        _posY = y != null ? y.Value : -1f;

        if (_posX < 0f) _posX = Mathf.Max(0f, Screen.width - Margin - boxW);
        if (_posY < 0f) _posY = RightTopOffsetY;
    }

    private static void HandleDrag(Rect rect)
    {
        Event e = Event.current;
        if (e == null) return;
        if (e.button != 0) return;

        if (e.type == EventType.MouseDown)
        {
            if (!rect.Contains(e.mousePosition)) return;

            _dragging = true;
            _dragGrab = e.mousePosition - new Vector2(rect.x, rect.y);
            return;
        }

        if (e.type == EventType.MouseDrag && _dragging)
        {
            Vector2 p = e.mousePosition - _dragGrab;
            _posX = Mathf.Clamp(p.x, 0f, Mathf.Max(0f, Screen.width - rect.width));
            _posY = Mathf.Clamp(p.y, 0f, Mathf.Max(0f, Screen.height - rect.height));
            return;
        }

        if (e.type == EventType.MouseUp && _dragging)
        {
            _dragging = false;

            ConfigEntry<float> x = AmethystConfig.MiniMapPosX;
            ConfigEntry<float> y = AmethystConfig.MiniMapPosY;
            if (x != null) x.Value = _posX;
            if (y != null) y.Value = _posY;
        }
    }

    private static void DrawTasks(Rect rect, MapSpec spec, float k, int mapId, PlayerControl me)
    {
        bool crew = IsCrew(me);
        if (!crew && !IsImp(me)) return;

        EnsureTaskPoints(mapId);
        if (!crew) EnsureSabotagePoints();

        Texture2D icon = TaskIconTexture();
        Texture2D sab = SabotageIconTexture();
        float size = MarkerSize;
        float half = size * 0.5f;
        float dotSize = Mathf.Max(2.5f, 4f * k);
        float dotHalf = dotSize * 0.5f;
        int radius = Mathf.Clamp((int)(dotSize * 0.5f), 2, 40);

        for (int i = 0; i < SabotagePoints.Count; i++)
        {
            try
            {
                if (!TryProject(rect, spec, k, SabotagePoints[i], out Vector2 at)) continue;

                if (sab != null)
                {
                    DrawSprite(new Rect(at.x - half, at.y - half, size, size), sab, ref _taskStyle, Color.white);
                    continue;
                }

                AmethystStyle.FillRounded(new Rect(at.x - dotHalf - 1f, at.y - dotHalf - 1f, dotSize + 2f, dotSize + 2f), TaskEdge, radius + 1);
                AmethystStyle.FillRounded(new Rect(at.x - dotHalf, at.y - dotHalf, dotSize, dotSize), SabotageTint, radius);
            }
            catch (Exception)
            {
                GUI.color = Color.white;
            }
        }

        for (int i = 0; i < TaskPoints.Count; i++)
        {
            try
            {
                if (!TryProject(rect, spec, k, TaskPoints[i], out Vector2 at)) continue;

                if (icon != null)
                {
                    DrawSprite(new Rect(at.x - half, at.y - half, size, size), icon, ref _taskStyle, Color.white);
                    continue;
                }

                AmethystStyle.FillRounded(new Rect(at.x - dotHalf - 1f, at.y - dotHalf - 1f, dotSize + 2f, dotSize + 2f), TaskEdge, radius + 1);
                AmethystStyle.FillRounded(new Rect(at.x - dotHalf, at.y - dotHalf, dotSize, dotSize), TaskFill, radius);
            }
            catch (Exception)
            {
                GUI.color = Color.white;
            }
        }

        DrawFading(rect, spec, k);
    }

    private static Texture2D TaskIconTexture()
    {
        try
        {
            return TextureOf(AmethystResources.MapIconTask);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Texture2D SabotageIconTexture()
    {
        try
        {
            return TextureOf(AmethystResources.MapIconSabotage);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Texture2D TickTexture()
    {
        try
        {
            return TextureOf(AmethystResources.MapTaskTick);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Texture2D BodyTexture()
    {
        try
        {
            return TextureOf(AmethystResources.MapPlayer);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Texture2D VisorTexture()
    {
        try
        {
            return TextureOf(AmethystResources.MapPlayerVisor);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static Texture2D TextureOf(Sprite sprite)
    {
        if (sprite == null) return null;

        try
        {
            return sprite.texture;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void DrawFading(Rect rect, MapSpec spec, float k)
    {
        float now = Time.unscaledTime;

        Texture2D tick = TickTexture();

        float size = MarkerSize * TickScale;
        float half = size * 0.5f;
        float dotSize = Mathf.Max(2.5f, 4f * k);
        float dotHalf = dotSize * 0.5f;
        int radius = Mathf.Clamp((int)(dotSize * 0.5f), 2, 40);

        for (int i = Fading.Count - 1; i >= 0; i--)
        {
            try
            {
                FadingPoint point = Fading[i];
                float elapsed = now - point.StartAt;
                if (elapsed >= HoldSeconds + FadeSeconds)
                {
                    Fading.RemoveAt(i);
                    continue;
                }

                float alpha = elapsed < HoldSeconds ? 1f : 1f - (elapsed - HoldSeconds) / FadeSeconds;
                if (!TryProject(rect, spec, k, point.World, out Vector2 at)) continue;

                if (tick != null)
                {
                    DrawSprite(new Rect(at.x - half, at.y - half, size, size), tick, ref _taskStyle, new Color(1f, 1f, 1f, alpha));
                    continue;
                }

                Color color = TaskFill;
                color.a *= alpha;
                AmethystStyle.FillRounded(new Rect(at.x - dotHalf, at.y - dotHalf, dotSize, dotSize), color, radius);
            }
            catch (Exception)
            {
                GUI.color = Color.white;
            }
        }
    }

    private static void DrawSelf(Rect rect, MapSpec spec, float k, PlayerControl me)
    {
        if (!TrySelfPosition(me, out Vector2 world)) return;
        if (!TryProject(rect, spec, k, world, out Vector2 at)) return;

        Color color = SelfColor(me);

        Texture2D body = BodyTexture();
        Texture2D visor = VisorTexture();

        if (body != null && visor != null)
        {
            float arrowH = Mathf.Max(10f, 21f * k);
            float arrowW = arrowH * ((float)body.width / body.height);
            Rect area = new Rect(at.x - arrowW * 0.5f, at.y - arrowH * 0.5f, arrowW, arrowH);

            Matrix4x4 beanMatrix = GUI.matrix;
            try
            {
                GUI.matrix = beanMatrix * Matrix4x4.TRS(
                    new Vector3(area.xMin + area.xMax, 0f, 0f),
                    Quaternion.identity,
                    new Vector3(-1f, 1f, 1f));

                DrawSprite(area, body, ref _beanStyle, color);
                DrawSprite(area, visor, ref _beanStyle, VisorTint);
            }
            finally
            {
                GUI.matrix = beanMatrix;
            }

            return;
        }

        float dot = Mathf.Max(6f, 9f * k);
        float half = dot * 0.5f;
        int radius = Mathf.Clamp((int)(dot * 0.5f), 2, 40);

        AmethystStyle.FillRounded(new Rect(at.x - half - 1f, at.y - half - 1f, dot + 2f, dot + 2f), SelfEdge, radius + 1);
        AmethystStyle.FillRounded(new Rect(at.x - half, at.y - half, dot, dot), color, radius);
    }

    private static bool TrySelfPosition(PlayerControl me, out Vector2 world)
    {
        world = Vector2.zero;
        if (me == null) return false;

        try
        {
            world = me.GetTruePosition();
            return true;
        }
        catch (Exception)
        {
            world = Vector2.zero;
        }

        try
        {
            Vector3 at = me.transform.position;
            world = new Vector2(at.x, at.y);
            return true;
        }
        catch (Exception)
        {
            world = Vector2.zero;
            return false;
        }
    }

    private static Color SelfColor(PlayerControl me)
    {
        try
        {
            NetworkedPlayerInfo data = me != null ? me.Data : null;
            if (data != null && data.DefaultOutfit != null) return AmethystColors.ColorOf(data.DefaultOutfit.ColorId);
        }
        catch (Exception)
        {
            return Color.white;
        }

        return Color.white;
    }

    private static void DrawSprite(Rect area, Texture2D texture, ref GUIStyle style, Color color)
    {
        if (style == null) style = new GUIStyle();
        style.normal.background = texture;

        Color prev = GUI.color;
        GUI.color = new Color(color.r, color.g, color.b, color.a * prev.a);
        GUI.Box(area, GUIContent.none, style);
        GUI.color = prev;
    }

    private static void DrawTaskProgress(Rect rect)
    {
        try
        {
            GameData data = GameData.Instance;
            if (data == null) return;

            int total = data.TotalTasks;
            if (total <= 0) return;

            int done = data.CompletedTasks;
            float pct = Mathf.Clamp01((float)done / total);

            AmethystStyle.Fill(new Rect(rect.xMin, rect.yMin - 14f, rect.width, 9f), new Color(0f, 0f, 0f, 0.45f));
            AmethystStyle.Fill(new Rect(rect.xMin, rect.yMin - 14f, rect.width * pct, 9f), AmethystStyle.Current.Accent);

            if (_progressStyle == null)
            {
                _progressStyle = new GUIStyle
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter
                };
                _progressStyle.normal.textColor = Color.white;
            }

            GUI.Label(new Rect(rect.xMin, rect.yMin - 16f, rect.width, 13f), Mathf.RoundToInt(pct * 100f) + "%", _progressStyle);
        }
        catch (Exception)
        {
            GUI.color = Color.white;
        }
    }

    private static bool IsImp(PlayerControl me)
    {
        try
        {
            NetworkedPlayerInfo data = me != null ? me.Data : null;
            if (data == null) return false;

            RoleBehaviour role = data.Role;
            return role != null && role.IsImpostor;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool IsCrew(PlayerControl me)
    {
        try
        {
            NetworkedPlayerInfo data = me != null ? me.Data : null;
            if (data == null) return false;

            RoleBehaviour role = data.Role;
            return role != null && !role.IsImpostor;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static readonly SystemTypes[] CommsSystems = { SystemTypes.Comms };
    private static readonly SystemTypes[] LightsSystems = { SystemTypes.Electrical };
    private static readonly SystemTypes[] OxySystems = { SystemTypes.LifeSupp };
    private static readonly SystemTypes[] ReactorSystems = { SystemTypes.Reactor, SystemTypes.Laboratory };
    private static readonly SystemTypes[] SeismicSystems = { SystemTypes.HeliSabotage, SystemTypes.Laboratory, SystemTypes.Reactor };
    private static readonly SystemTypes[] DrillSystems = { SystemTypes.Reactor, SystemTypes.HeliSabotage, SystemTypes.Laboratory };

    private static bool RepairSystemOf(int taskType, out SystemTypes[] systems)
    {
        systems = null;
        if (taskType < 0) return false;

        switch ((TaskTypes)taskType)
        {
            case TaskTypes.FixComms: systems = CommsSystems; return true;
            case TaskTypes.FixLights: systems = LightsSystems; return true;
            case TaskTypes.ResetReactor: systems = ReactorSystems; return true;
            case TaskTypes.RestoreOxy: systems = OxySystems; return true;
            case TaskTypes.ResetSeismic: systems = SeismicSystems; return true;
            case TaskTypes.RepairDrill: systems = DrillSystems; return true;
            default: return false;
        }
    }

    private static bool SystemActive(SystemTypes[] systems)
    {
        if (systems == null) return false;
        for (int i = 0; i < systems.Length; i++)
            if (SystemActive(systems[i])) return true;
        return false;
    }

    private static bool SystemActive(SystemTypes type)
    {
        try
        {
            ShipStatus ship = ShipStatus.Instance;
            if (ship == null || ship.Systems == null) return false;
            if (!ship.Systems.TryGetValue(type, out var raw) || raw == null) return false;

            if (type == SystemTypes.Electrical)
            {
                var power = raw.TryCast<SwitchSystem>();
                return power != null && power.IsActive;
            }

            if (type == SystemTypes.Comms)
            {
                var hud = raw.TryCast<HudOverrideSystemType>();
                if (hud != null) return hud.IsActive;
                var hq = raw.TryCast<HqHudSystemType>();
                return hq != null && hq.IsActive;
            }

            if (type == SystemTypes.Reactor || type == SystemTypes.Laboratory)
            {
                var reactor = raw.TryCast<ReactorSystemType>();
                return reactor != null && reactor.IsActive;
            }

            if (type == SystemTypes.LifeSupp)
            {
                var oxygen = raw.TryCast<LifeSuppSystemType>();
                return oxygen != null && oxygen.IsActive;
            }

            if (type == SystemTypes.HeliSabotage)
            {
                var heli = raw.TryCast<HeliSabotageSystem>();
                return heli != null && heli.IsActive;
            }

            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void EnsureTaskPoints(int mapId)
    {
        float now = Time.unscaledTime;
        if (_taskMapId == mapId && now - _taskStamp < TaskRefreshSeconds) return;

        PlayerControl me = PlayerControl.LocalPlayer;
        if (me == null || me.Data == null) return;

        int playerId = me.GetInstanceID();
        bool reset = _taskMapId != mapId || _trackPlayer != playerId;

        _taskMapId = mapId;
        _trackPlayer = playerId;
        _taskStamp = now;
        TaskPoints.Clear();

        if (reset)
        {
            Fading.Clear();
            Tracked.Clear();
            SabLive.Clear();
            SabLastPos.Clear();
        }

        if (!IsCrew(me))
        {
            Tracked.Clear();
            return;
        }

        SabotagePoints.Clear();

        try
        {
            var tasks = me.myTasks;
            if (tasks == null) return;

            for (int i = 0; i < tasks.Count; i++)
            {
                try
                {
                    PlayerTask task = tasks[i];
                    if (task != null) TrackTask(task, now);
                }
                catch (Exception)
                {
                    _taskStamp = now + TaskRefreshSeconds;
                }
            }
        }
        catch (Exception)
        {
            _taskStamp = now + TaskRefreshSeconds;
        }
    }

    private static void TrackTask(PlayerTask task, float now)
    {
        int id = task.GetInstanceID();

        int taskType = -1;
        try { taskType = (int)task.TaskType; } catch (Exception) { taskType = -1; }

        if (RepairSystemOf(taskType, out SystemTypes[] repair))
        {
            if (!SystemActive(repair))
            {
                if (Tracked.TryGetValue(id, out List<Vector2> fixedAt))
                {
                    for (int j = 0; j < fixedAt.Count; j++) AddFading(fixedAt[j], now);
                    Tracked.Remove(id);
                }

                return;
            }

            if (!Tracked.TryGetValue(id, out List<Vector2> path))
            {
                path = new List<Vector2>(4);
                Tracked[id] = path;
            }

            path.Clear();
            CollectPositions(task, path);
            for (int j = 0; j < path.Count; j++) SabotagePoints.Add(path[j]);
            return;
        }

        if (task.IsComplete)
        {
            if (Tracked.TryGetValue(id, out List<Vector2> done))
            {
                for (int j = 0; j < done.Count; j++) AddFading(done[j], now);
                Tracked.Remove(id);
            }

            return;
        }

        if (!Tracked.TryGetValue(id, out List<Vector2> at))
        {
            at = new List<Vector2>(4);
            Tracked[id] = at;
        }

        at.Clear();
        CollectPositions(task, at);

        for (int j = 0; j < at.Count; j++) TaskPoints.Add(at[j]);
    }

    private static void EnsureSabotagePoints()
    {
        float now = Time.unscaledTime;
        if (now - _sabStamp < TaskRefreshSeconds) return;
        _sabStamp = now;

        SabotagePoints.Clear();

        ShipStatus ship = ShipStatus.Instance;
        if (ship == null) return;

        var special = ship.SpecialTasks;
        if (special == null) return;

        for (int i = 0; i < special.Length; i++)
        {
            PlayerTask task = null;
            try { task = special[i]; }
            catch (Exception) { task = null; }
            if (task == null) continue;

            int taskType = -1;
            try { taskType = (int)task.TaskType; } catch (Exception) { taskType = -1; }

            if (!RepairSystemOf(taskType, out SystemTypes[] systems)) continue;

            int id = 0;
            try { id = task.GetInstanceID(); } catch (Exception) { id = 0; }

            bool live = SystemActive(systems);
            bool was = SabLive.Contains(id);

            if (!live)
            {
                if (was && id != 0 && SabLastPos.TryGetValue(id, out List<Vector2> was_at))
                {
                    for (int j = 0; j < was_at.Count; j++) AddFading(was_at[j], now);
                }

                SabLive.Remove(id);
                SabLastPos.Remove(id);
                continue;
            }

            SabLive.Add(id);

            int before = SabotagePoints.Count;
            try { CollectPositions(task, SabotagePoints); }
            catch (Exception) { }

            if (id != 0 && SabotagePoints.Count > before)
            {
                if (!SabLastPos.TryGetValue(id, out List<Vector2> seen))
                {
                    seen = new List<Vector2>(4);
                    SabLastPos[id] = seen;
                }

                seen.Clear();
                for (int j = before; j < SabotagePoints.Count; j++) seen.Add(SabotagePoints[j]);
            }
        }
    }


    private static void CollectPositions(PlayerTask task, List<Vector2> into)
    {
        try
        {
            var locations = task.Locations;
            if (locations != null && locations.Count > 0)
            {
                for (int j = 0; j < locations.Count; j++) into.Add(locations[j]);
                return;
            }
        }
        catch (Exception)
        {
            into.Clear();
        }

        try
        {
            var consoles = task.FindValidConsolesPositions();
            if (consoles == null) return;
            for (int j = 0; j < consoles.Count; j++) into.Add(consoles[j]);
        }
        catch (Exception)
        {
            into.Clear();
        }
    }

    private static void AddFading(Vector2 world, float now)
    {
        if (Fading.Count >= FadingCap) Fading.RemoveAt(0);
        Fading.Add(new FadingPoint { World = world, StartAt = now });
    }

    private static bool TryProject(Rect rect, MapSpec spec, float k, Vector2 world, out Vector2 at)
    {
        float px = spec.OffX + spec.CorrectX + world.x * spec.Scale;
        float py = spec.OffY + spec.CorrectY - world.y * spec.Scale;

        float unit = k * TextureScale * 2f;
        at = new Vector2(rect.x + px * unit, rect.y + py * unit);
        return at.x >= rect.x - 0.5f && at.x <= rect.xMax + 0.5f &&
               at.y >= rect.y - 0.5f && at.y <= rect.yMax + 0.5f;
    }

    private static float CurrentScale()
    {
        ConfigEntry<float> entry = AmethystConfig.MiniMapScale;
        return entry != null ? Mathf.Clamp(entry.Value, 0.5f, 1.5f) : DefaultScale;
    }

    private static bool TryGetMapByShip(out Sprite sprite, out MapSpec spec, out bool mirror)
    {
        sprite = null;
        spec = default;
        mirror = false;

        ShipStatus ship = ShipStatus.Instance;
        if (ship == null) return false;

        if (ship.TryCast<SkeldShipStatus>() != null)
        {
            spec = Skeld;
            sprite = AmethystResources.MapSkeld;
            mirror = IsSkeldMirrored(ship);
            return sprite != null;
        }

        if (ship.TryCast<MiraShipStatus>() != null)
        {
            spec = Mira;
            sprite = AmethystResources.MapMira;
            return sprite != null;
        }

        if (ship.TryCast<PolusShipStatus>() != null)
        {
            spec = Polus;
            sprite = AmethystResources.MapPolus;
            return sprite != null;
        }

        if (ship.TryCast<AirshipStatus>() != null)
        {
            spec = Airship;
            sprite = AmethystResources.MapAirship;
            return sprite != null;
        }

        if (ship.TryCast<FungleShipStatus>() != null)
        {
            spec = Fungle;
            sprite = AmethystResources.MapFungle;
            return sprite != null;
        }

        return false;
    }

    private static bool IsSkeldMirrored(ShipStatus ship)
    {
        if (Patches.AmethystRpcGuard.CurrentMapId() == 3) return true;
        return ship != null && ship.transform.localScale.x < 0f;
    }
}

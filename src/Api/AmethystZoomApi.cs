using System;
using UnityEngine;

namespace Amethyst.Api;

public enum ZoomContext
{
    None,
    Lobby,
    Dead,
    FreePlay
}

public static class AmethystZoomApi
{
    private const float StepFactor = 1.5f;
    private const float MaxFactor = 6f;
    private const float SmoothTime = 0.08f;

    private static float _baseWorld = -1f;
    private static float _baseUi = -1f;
    private static float _targetWorld = -1f;
    private static float _velocityWorld;
    private static Vector3 _baseChatScale = Vector3.one;
    private static Vector3 _baseMeetingScale = Vector3.one;
    private static bool _chatCaptured;
    private static bool _meetingCaptured;

    private static bool _active;
    private static bool _zoomed;
    private static ZoomContext _context;

    public static bool Active => _active;

    public static ZoomContext Context => _context;

    public static bool Available => Evaluate() != ZoomContext.None;

    private static bool PointerOverScroller()
    {
        try
        {
            var scrollers = UnityEngine.Object.FindObjectsOfType<Scroller>();
            if (scrollers == null || scrollers.Count == 0) return false;

            Camera ui = UiCamera();
            for (int i = 0; i < scrollers.Count; i++)
            {
                Scroller scroller = scrollers[i];
                if (scroller == null || !scroller.isActiveAndEnabled) continue;
                if (!scroller.allowY && !scroller.allowX) continue;
                if (scroller.Inner == null) continue;

                Collider2D hitbox = scroller.Hitbox;
                bool over = scroller.mouseOver;
                if (!over && hitbox != null && ui != null)
                {
                    Vector3 mouse = Input.mousePosition;
                    Vector3 world = ui.ScreenToWorldPoint(new Vector3(mouse.x, mouse.y, 0f));
                    over = hitbox.OverlapPoint(new Vector2(world.x, world.y));
                }

                if (over) return true;
                if (!scroller.MouseMustBeOverToScroll && hitbox == null) return true;
            }
        }
        catch (Exception)
        {
            return false;
        }

        return false;
    }

    private static int _wheelCheckFrame = -1;
    private static bool _wheelBlocked;

    private static float WheelDelta()
    {
        try { return Input.mouseScrollDelta.y; }
        catch (Exception) { return 0f; }
    }

    private static bool WheelBlockedByScene()
    {
        int frame = Time.frameCount;
        if (_wheelCheckFrame != frame)
        {
            _wheelBlocked = InventoryTabOpen() || PointerOverScroller();
            _wheelCheckFrame = frame;
        }
        return _wheelBlocked;
    }

    private static bool InventoryTabOpen()
    {
        try
        {
            var tabs = UnityEngine.Object.FindObjectsOfType<InventoryTab>();
            if (tabs == null) return false;
            for (int i = 0; i < tabs.Count; i++)
            {
                InventoryTab tab = tabs[i];
                if (tab != null && tab.isActiveAndEnabled) return true;
            }
        }
        catch (Exception)
        {
            return false;
        }

        return false;
    }

    private static bool UiOwnsWheel()
    {
        if (AmethystMenu.Opened) return true;
        if (AmethystMenu.Rebinding) return true;
        if (AmethystRecapWindow.IsOpen) return true;
        if (AmethystInputGuard.TextInputActive()) return true;

        try
        {
            PlayerCustomizationMenu menu = PlayerCustomizationMenu.Instance;
            if (menu != null && menu.isActiveAndEnabled) return true;
        }
        catch (Exception)
        {
        }

        try
        {
            HudManager hud = HudManager.Instance;
            if (hud != null && hud.Chat != null && hud.Chat.IsOpenOrOpening) return true;
        }
        catch (Exception)
        {
        }

        if (MeetingHud.Instance != null) return true;

        try
        {
            if (GameSettingMenu.Instance != null && GameSettingMenu.Instance.isActiveAndEnabled) return true;
        }
        catch (Exception)
        {
        }

        try
        {
            if (MapBehaviour.Instance != null && MapBehaviour.Instance.IsOpen) return true;
        }
        catch (Exception)
        {
        }

        return WheelDelta() != 0f && WheelBlockedByScene();
    }

    private static ZoomContext Evaluate()
    {
        ZoomContext context = ZoomContext.None;
        if (LobbyBehaviour.Instance != null && AmethystApi.InLobby && AmethystConfig.LobbyZoom.Value)
            context = ZoomContext.Lobby;
        else if (AmethystApi.InFreePlay && AmethystConfig.LobbyZoom.Value)
            context = ZoomContext.FreePlay;
        else if (AmethystApi.InGame && AmethystConfig.DeadZoom.Value && AmethystApi.LocalIsFreeSoul)
            context = ZoomContext.Dead;

        if (context == ZoomContext.None) return ZoomContext.None;
        if (UiOwnsWheel()) return ZoomContext.None;
        return context;
    }

    private static Camera UiCamera()
    {
        try
        {
            HudManager hud = HudManager.Instance;
            if (hud == null) return null;
            return hud.UICamera;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void Capture(Camera world)
    {
        _baseWorld = world.orthographicSize;
        _targetWorld = _baseWorld;
        _velocityWorld = 0f;
        _zoomed = false;

        Camera ui = UiCamera();
        _baseUi = ui != null ? ui.orthographicSize : -1f;

        _chatCaptured = false;
        _meetingCaptured = false;

        try
        {
            HudManager hud = HudManager.Instance;
            if (hud != null && hud.Chat != null)
            {
                _baseChatScale = hud.Chat.transform.localScale;
                _chatCaptured = true;
            }
        }
        catch (Exception)
        {
        }

        try
        {
            if (MeetingHud.Instance != null)
            {
                _baseMeetingScale = MeetingHud.Instance.transform.localScale;
                _meetingCaptured = true;
            }
        }
        catch (Exception)
        {
        }
    }

    private static void Drop()
    {
        _baseWorld = -1f;
        _baseUi = -1f;
        _targetWorld = -1f;
        _velocityWorld = 0f;
        _chatCaptured = false;
        _meetingCaptured = false;
        _active = false;
        _zoomed = false;
    }

    private static void Restore(Camera world)
    {
        if (world != null && _baseWorld > 0f)
        {
            try { world.orthographicSize = _baseWorld; } catch (Exception) { }
        }

        if (_baseUi > 0f)
        {
            Camera ui = UiCamera();
            if (ui != null)
            {
                try { ui.orthographicSize = _baseUi; } catch (Exception) { }
            }
        }

        if (_chatCaptured)
        {
            try
            {
                HudManager hud = HudManager.Instance;
                if (hud != null && hud.Chat != null) hud.Chat.transform.localScale = _baseChatScale;
            }
            catch (Exception)
            {
            }
        }

        if (_meetingCaptured)
        {
            try
            {
                if (MeetingHud.Instance != null) MeetingHud.Instance.transform.localScale = _baseMeetingScale;
            }
            catch (Exception)
            {
            }
        }

        if (_zoomed && !UiOwnsWheel()) RefreshUi();
        MaintainShadow(world);
        Drop();
    }

    private static bool Step(float factor)
    {
        if (!_active || _baseWorld <= 0f) return false;

        float target = Mathf.Clamp(_targetWorld * factor, _baseWorld, _baseWorld * MaxFactor);
        if (Mathf.Approximately(target, _targetWorld)) return false;

        _targetWorld = target;
        _zoomed = true;
        return true;
    }

    private static void Smooth(Camera world)
    {
        if (!_active || _baseWorld <= 0f) return;

        try
        {
            float next = Mathf.SmoothDamp(
                world.orthographicSize, _targetWorld, ref _velocityWorld,
                SmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            if (Mathf.Abs(next - _targetWorld) < 0.0005f)
            {
                next = _targetWorld;
                _velocityWorld = 0f;
            }

            world.orthographicSize = next;

            Camera ui = UiCamera();
            if (ui != null && _baseUi > 0f)
            {
                ui.orthographicSize = _baseUi * (next / _baseWorld);
            }
        }
        catch (Exception)
        {
        }
    }

    private static void MaintainShadow(Camera world)
    {
        try
        {
            HudManager hud = HudManager.Instance;
            if (hud == null || hud.ShadowQuad == null) return;
            if (world == null || _baseWorld <= 0f) return;

            bool alive = false;
            PlayerControl local = PlayerControl.LocalPlayer;
            if (local != null && local.Data != null && !local.Data.IsDead) alive = true;

            hud.ShadowQuad.gameObject.SetActive(Mathf.Approximately(world.orthographicSize, _baseWorld) && alive);
        }
        catch (Exception)
        {
        }
    }

    private static void RefreshUi()
    {
        try
        {
            ResolutionManager.ResolutionChanged?.Invoke(
                (float)Screen.width / Screen.height,
                Screen.width,
                Screen.height,
                Screen.fullScreen);
        }
        catch (Exception)
        {
        }
    }

    private static bool Ensure(Camera world)
    {
        ZoomContext context = Evaluate();
        _context = context;
        if (context == ZoomContext.None) return false;
        if (_active) return true;

        Capture(world);
        if (_baseWorld <= 0f) return false;

        _active = true;
        MaintainShadow(world);
        return true;
    }

    public static bool ZoomIn()
    {
        Camera world = Camera.main;
        if (world == null || !Ensure(world)) return false;

        bool changed = Step(1f / StepFactor);
        Smooth(world);
        MaintainShadow(world);
        return changed;
    }

    public static bool ZoomOut()
    {
        Camera world = Camera.main;
        if (world == null || !Ensure(world)) return false;

        bool changed = Step(StepFactor);
        Smooth(world);
        MaintainShadow(world);
        return changed;
    }

    public static void Reset()
    {
        if (_active) Restore(Camera.main);
        else Drop();

        _context = ZoomContext.None;
    }

    public static void Tick()
    {
        Camera world = Camera.main;
        if (world == null)
        {
            Drop();
            _context = ZoomContext.None;
            return;
        }

        ZoomContext context = Evaluate();

        if (context != _context)
        {
            if (_active) Restore(world);
            _context = context;
        }

        if (context == ZoomContext.None)
        {
            if (_active) Restore(world);
            else Drop();
            return;
        }

        if (!_active)
        {
            Capture(world);
            if (_baseWorld <= 0f) return;
            _active = true;
        }

        float scroll = WheelDelta();

        if (scroll > 0f) Step(1f / StepFactor);
        else if (scroll < 0f) Step(StepFactor);

        Smooth(world);
        MaintainShadow(world);
    }
}

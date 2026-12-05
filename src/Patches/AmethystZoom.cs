using System;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystZoom
{
    private const float Step = 1.5f;

    private const float MaxFactor = 6f;

    private static float _baseWorld = -1f;
    private static float _baseUi = -1f;

    private static bool _active;
    private static int _ctx = -1;

    private static bool Allowed(out int ctx)
    {
        ctx = -1;

        if (AmethystMenu.Opened) return false;
        if (AmethystMenu.Rebinding) return false;
        if (AmethystInputGuard.TextInputActive()) return false;
        if (MeetingHud.Instance != null) return false;

        try
        {
            if (MapBehaviour.Instance != null && MapBehaviour.Instance.IsOpen) return false;
        }
        catch (Exception)
        {
        }

        if (AmethystPlayerCacheStore.InLobby)
        {
            if (!AmethystConfig.LobbyZoom.Value) return false;
            ctx = 0;
            return true;
        }

        if (!AmethystPlayerCacheStore.InGame) return false;
        if (!AmethystPlayerCacheStore.LocalDead) return false;
        if (!AmethystConfig.DeadZoom.Value) return false;

        try
        {
            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return false;

            RoleTypes role = local.Data.RoleType;
            if (role == RoleTypes.GuardianAngel || role == RoleTypes.SpiritGuide) return false;
        }
        catch (Exception)
        {
            return false;
        }

        ctx = 1;
        return true;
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

        Camera ui = UiCamera();
        _baseUi = ui != null ? ui.orthographicSize : -1f;
    }

    private static void Drop()
    {
        _baseWorld = -1f;
        _baseUi = -1f;
        _active = false;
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

        Drop();
    }

    private static void Scale(Camera world, float factor)
    {
        try
        {
            float next = Mathf.Clamp(world.orthographicSize * factor, _baseWorld, _baseWorld * MaxFactor);
            if (Mathf.Approximately(next, world.orthographicSize)) return;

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

    internal static void Tick()
    {
        Camera world = Camera.main;
        if (world == null)
        {
            Drop();
            _ctx = -1;
            return;
        }

        bool allowed = Allowed(out int ctx);

        if (ctx != _ctx)
        {
            if (_active) Restore(world);
            else Drop();
            _ctx = ctx;
        }

        if (!allowed)
        {
            if (_active) Restore(world);
            return;
        }

        if (!_active)
        {
            Capture(world);
            if (_baseWorld <= 0f) return;
            _active = true;
        }

        if (_baseWorld <= 0f) return;

        float scroll = 0f;
        try { scroll = Input.mouseScrollDelta.y; } catch (Exception) { scroll = 0f; }

        if (scroll > 0f) Scale(world, 1f / Step);
        else if (scroll < 0f) Scale(world, Step);
    }
}

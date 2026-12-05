using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystMapRoleColor
{
    private static int _mapId;
    private static Color _original;
    private static bool _tinted;
    private static RoleTypes _appliedRole;
    private static int _tick;
    private static bool _overlay;

    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Show))]
    [HarmonyPostfix]
    private static void ShowPostfix(MapBehaviour __instance, MapOptions opts)
    {
        if (__instance == null || opts == null) return;

        if (opts.Mode == MapOptions.Modes.CountOverlay)
        {
            _overlay = true;
            Restore(__instance);
            return;
        }

        _overlay = false;
        Apply(__instance);
    }

    [HarmonyPatch(typeof(MapBehaviour), "FixedUpdate")]
    [HarmonyPostfix]
    private static void FixedUpdatePostfix(MapBehaviour __instance)
    {
        if ((++_tick & 15) != 0) return;
        if (__instance == null || !__instance.IsOpen) return;
        if (_overlay) return;

        try
        {
            if (AmethystConfig.MapRoleColor == null || !AmethystConfig.MapRoleColor.Value)
            {
                Restore(__instance);
                return;
            }

            if (!TryLocalRole(out RoleTypes role, out Color color)) return;
            if (_tinted && _appliedRole == role && _mapId == __instance.GetInstanceID()) return;

            Write(__instance, role, color);
        }
        catch { }
    }

    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Close))]
    [HarmonyPostfix]
    private static void ClosePostfix(MapBehaviour __instance)
    {
        _overlay = false;
        Restore(__instance);
    }

    internal static void Refresh()
    {
        try
        {
            MapBehaviour map = MapBehaviour.Instance;
            if (map == null || !map.IsOpen) return;

            if (AmethystConfig.MapRoleColor != null && AmethystConfig.MapRoleColor.Value) Apply(map);
            else Restore(map);
        }
        catch { }
    }

    private static void Apply(MapBehaviour map)
    {
        try
        {
            if (map == null) return;

            if (AmethystConfig.MapRoleColor == null || !AmethystConfig.MapRoleColor.Value)
            {
                Restore(map);
                return;
            }

            if (!TryLocalRole(out RoleTypes role, out Color color)) return;

            Write(map, role, color);
        }
        catch { }
    }

    private static void Write(MapBehaviour map, RoleTypes role, Color color)
    {
        AlphaPulse control = map.ColorControl;
        if (control == null) return;

        int id = map.GetInstanceID();
        if (!_tinted || _mapId != id)
        {
            _mapId = id;
            _original = control.baseColor;
        }

        control.SetColor(color);
        _tinted = true;
        _appliedRole = role;
    }

    private static void Restore(MapBehaviour map)
    {
        try
        {
            if (map == null || !_tinted) return;
            if (map.GetInstanceID() != _mapId) return;

            AlphaPulse control = map.ColorControl;
            if (control == null) return;

            control.SetColor(_original);
            _tinted = false;
        }
        catch { }
    }

    private static bool TryLocalRole(out RoleTypes role, out Color color)
    {
        role = RoleTypes.Crewmate;
        color = Color.white;
        try
        {
            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return false;

            RoleBehaviour behaviour = local.Data.Role;
            if (behaviour == null) return false;

            role = behaviour.Role;
            color = AmethystRoleColors.ColorOf(role);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using AmongUs.Data;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Reflection;

namespace Amethyst.Patches;


internal static class AmethystSabotageCooldownState
{
    internal static readonly Dictionary<SystemTypes, TextMeshPro> TimerTexts = new Dictionary<SystemTypes, TextMeshPro>();

    private static readonly Dictionary<Type, PropertyInfo> IsActiveProps = new Dictionary<Type, PropertyInfo>();
    private static readonly Dictionary<SystemTypes, bool> ActiveThisFrame = new Dictionary<SystemTypes, bool>();
    private static int _activeFrame = -1;

    private static PropertyInfo ResolveIsActive(Type type)
    {
        if (type == null) return null;
        if (IsActiveProps.TryGetValue(type, out PropertyInfo cached)) return cached;

        PropertyInfo prop = null;
        try { prop = type.GetProperty("IsActive"); } catch { prop = null; }
        IsActiveProps[type] = prop;
        return prop;
    }

    internal static bool IsActive(SystemTypes type)
    {
        try
        {
            
            int frame = Time.frameCount;
            if (frame != _activeFrame)
            {
                _activeFrame = frame;
                ActiveThisFrame.Clear();
            }
            else if (ActiveThisFrame.TryGetValue(type, out bool memo))
            {
                return memo;
            }

            bool result = false;
            if (ShipStatus.Instance != null
                && ShipStatus.Instance.Systems.TryGetValue(type, out ISystemType sys)
                && sys != null)
            {
                PropertyInfo prop = ResolveIsActive(sys.GetType());
                if (prop != null) result = prop.GetValue(sys) is bool value && value;
            }

            ActiveThisFrame[type] = result;
            return result;
        }
        catch { return false; }
    }
}


[HarmonyPatch(typeof(InfectedOverlay), "FixedUpdate")]
internal static class AmethystSabotageCooldownPatch
{
    public static void Postfix(InfectedOverlay __instance)
    {
        if (AmethystCompat.OtherSabotageCd) return;
        if (!AmethystConfig.SabotageCooldownDisplay.Value || __instance == null || __instance.sabSystem == null) return;
        try
        {
            float exact = __instance.sabSystem.PercentCool * (__instance.sabSystem.initialCooldown ? 10f : 30f);
            int remaining = Mathf.CeilToInt(exact);
            for (int i = 0; i < __instance.rooms.Count; i++)
            {
                MapRoom room = __instance.rooms[i];
                if (!room.special || room.special.transform == null) continue;
                if (!AmethystSabotageCooldownState.TimerTexts.TryGetValue(room.room, out TextMeshPro text) || text == null || text.transform.parent != room.special.transform)
                {
                    if (text != null) UnityEngine.Object.Destroy(text.gameObject);
                    if (HudManager.Instance == null || HudManager.Instance.KillButton == null || HudManager.Instance.KillButton.cooldownTimerText == null) continue;
                    text = UnityEngine.Object.Instantiate(HudManager.Instance.KillButton.cooldownTimerText, room.special.transform, true);
                    text.alignment = TextAlignmentOptions.Center;
                    text.transform.localPosition = new Vector3(0f, -0.4f, 0f);
                    text.overflowMode = TextOverflowModes.Overflow;
                    text.enableWordWrapping = false;
                    text.color = Color.white;
                    text.fontSize = text.fontSizeMax = text.fontSizeMin = 2.5f;
                    text.sortingOrder = 100;
                    text.gameObject.SetActive(true);
                    AmethystSabotageCooldownState.TimerTexts[room.room] = text;
                }
                bool active = AmethystSabotageCooldownState.IsActive(room.room);

                bool otherActive = false;
                foreach (KeyValuePair<SystemTypes, TextMeshPro> timerEntry in AmethystSabotageCooldownState.TimerTexts)
                {
                    if (timerEntry.Key == room.room) continue;
                    if (AmethystSabotageCooldownState.IsActive(timerEntry.Key)) { otherActive = true; break; }
                }
                if (active || otherActive || __instance.DoorsPreventingSabotage)
                {
                    text.text = active && !__instance.DoorsPreventingSabotage
                        ? "<b><#ff0000>\u25B6</color></b>"
                        : "<b><#ff0000>\u2298</color></b>";
                    text.enabled = true;
                }
                else
                {
                    string value = AmethystSabotageTimerFormat.Of(remaining, exact);
                    if (value == null) text.enabled = false;
                    else
                    {
                        text.text = "<b><#ffff00>" + value + "</color></b>";
                        text.enabled = true;
                    }
                }
            }
        }
        catch { }
    }
}




[HarmonyPatch(typeof(ActionButton), "SetFillUp")]
internal static class AmethystDurationTextPatch
{
    
    internal static float LastFillAt;

    public static void Postfix(ActionButton __instance, float timer)
    {
        if (AmethystCompat.OtherCooldown) return;
        if (!(AmethystConfig.BetterCooldownDisplay.Value || AmethystConfig.CooldownDecimals.Value) || __instance == null || __instance.cooldownTimerText == null) return;
        try
        {
            LastFillAt = Time.realtimeSinceStartup;
            AmethystCooldownTextPatch.Format(__instance, timer);
        }
        catch { }
    }
}


internal static class AmethystCooldownColorState
{
    internal static void Tick(HudManager __instance)
    {
        if (AmethystCompat.OtherCooldown) return;
        if (!AmethystConfig.BetterCooldownDisplay.Value || __instance == null) return;
        try
        {
            Color color = LocalColor();
            Apply(__instance.AbilityButton, color);
            Apply(__instance.SecondaryAbilityButton, color);
            Apply(__instance.KillButton, color);
            Apply(__instance.ImpostorVentButton, color);

            ClearIdle(__instance.AbilityButton);
            ClearIdle(__instance.SecondaryAbilityButton);
            ClearIdle(__instance.KillButton);
            ClearIdle(__instance.ImpostorVentButton);
        }
        catch { }
    }

    internal static void ApplyColor(ActionButton button)
    {
        if (AmethystCompat.OtherCooldown || button == null) return;
        Apply(button, LocalColor());
    }

    private static Color LocalColor()
    {
        try
        {
            PlayerControl local = PlayerControl.LocalPlayer;
            if (local != null)
            {
                var data = local.Data;
                if (data != null && data.Role != null)
                {
                    Color team = data.Role.TeamColor;
                    team.a = 1f;
                    return team;
                }
            }
        }
        catch { }

        return AmethystRoleColors.CrewmateColor;
    }

    private static void Apply(ActionButton button, Color color)
    {
        if (button == null || button.cooldownTimerText == null) return;
        if (button.cooldownTimerText.color != color) button.cooldownTimerText.color = color;
    }

    private static void ClearIdle(ActionButton button)
    {
        if (button == null || button.cooldownTimerText == null) return;
        if (button.isCoolingDown) return;
        if (Time.realtimeSinceStartup - AmethystDurationTextPatch.LastFillAt <= 0.5f) return;
        if (button.cooldownTimerText.text.Length != 0) button.cooldownTimerText.text = string.Empty;
    }
}

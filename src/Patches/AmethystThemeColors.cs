using System;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystThemeColors
{
    private static readonly Color AcceptedGreen = new Color(0f, 1f, 0f, 1f);
    private static readonly Color OptionOn = new Color(0f, 1f, 0.164f, 1f);

    internal static void ApplyPalette()
    {
        try
        {
            Palette.AcceptedGreen = AmethystStyle.AccentOn;
        }
        catch (Exception)
        {
            return;
        }
    }

    [HarmonyPatch(typeof(OptionsMenuBehaviour), nameof(OptionsMenuBehaviour.Start))]
    [HarmonyPostfix]
    private static void MenuStart_Postfix()
    {
        ApplyPalette();
    }

    [HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.DoMouseOver))]
    [HarmonyPrefix]
    private static void DoMouseOver_Prefix(ButtonRolloverHandler __instance)
    {
        if (__instance == null) return;

        Color over = __instance.OverColor;
        if (Same(over, AcceptedGreen) || Same(over, OptionOn) || Same(over, Palette.AcceptedGreen))
            __instance.OverColor = AmethystStyle.AccentHover;
    }

    [HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.DoMouseOut))]
    [HarmonyPrefix]
    private static void DoMouseOut_Prefix(ButtonRolloverHandler __instance)
    {
        if (__instance == null) return;

        Color outColor = __instance.OutColor;
        if (Same(outColor, AcceptedGreen) || Same(outColor, OptionOn) || Same(outColor, Palette.AcceptedGreen))
            __instance.OutColor = AmethystStyle.AccentOn;
    }

    [HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.ChangeOutColor))]
    [HarmonyPrefix]
    private static void ChangeOutColor_Prefix(ref Color color)
    {
        if (Same(color, OptionOn) || Same(color, AcceptedGreen) || Same(color, Palette.AcceptedGreen))
            color = AmethystStyle.AccentOn;
    }

    [HarmonyPatch(typeof(ButtonRolloverHandler), nameof(ButtonRolloverHandler.SetEnabledColors))]
    [HarmonyPostfix]
    private static void SetEnabledColors_Postfix(ButtonRolloverHandler __instance)
    {
        if (__instance == null) return;

        if (Same(__instance.OutColor, AcceptedGreen) || Same(__instance.OutColor, OptionOn))
            __instance.OutColor = AmethystStyle.AccentOn;

        if (Same(__instance.OverColor, AcceptedGreen) || Same(__instance.OverColor, OptionOn))
            __instance.OverColor = AmethystStyle.AccentHover;
    }

    [HarmonyPatch(typeof(ToggleButtonBehaviour), nameof(ToggleButtonBehaviour.UpdateText))]
    [HarmonyPostfix]
    private static void UpdateText_Postfix(ToggleButtonBehaviour __instance, bool on)
    {
        if (__instance == null) return;

        if (on)
        {
            if (__instance.Background != null) __instance.Background.color = AmethystStyle.AccentOn;
            if (__instance.Text != null) __instance.Text.color = Color.white;
        }

        ButtonRolloverHandler rollover = __instance.GetComponent<ButtonRolloverHandler>();
        if (rollover != null) rollover.OverColor = AmethystStyle.AccentHover;
    }

    private static bool Same(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.004f
               && Mathf.Abs(a.g - b.g) < 0.004f
               && Mathf.Abs(a.b - b.b) < 0.004f
               && Mathf.Abs(a.a - b.a) < 0.004f;
    }
}

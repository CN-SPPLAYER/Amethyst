using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(FreeplayPopover), "Show")]
internal static class AmethystFreeplayDleksPatch
{
    internal static bool FreeplayDleks;

    private static FreeplayPopover _lastInstance;

    [HarmonyPriority(Priority.Last)]
    private static void Prefix(FreeplayPopover __instance)
    {
        try
        {
            if (__instance == null) return;
            if (_lastInstance == __instance) return;
            _lastInstance = __instance;

            var buttons = __instance.buttons;
            if (buttons == null || buttons.Length < 5) return;

            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i] != null && buttons[i].map == MapNames.Dleks) return;

            FreeplayPopoverButton skeldButton = buttons[0];
            FreeplayPopoverButton cloneButton = buttons[4];
            if (skeldButton == null || cloneButton == null) return;

            FreeplayPopoverButton dleksButton = UnityEngine.Object.Instantiate(cloneButton, cloneButton.transform.parent);

            dleksButton.name = "DleksButton";
            dleksButton.map = MapNames.Dleks;

            SpriteRenderer dleksSpriteRenderer = dleksButton.GetComponent<SpriteRenderer>();
            SpriteRenderer skeldSpriteRenderer = skeldButton.GetComponent<SpriteRenderer>();
            if (dleksSpriteRenderer != null && skeldSpriteRenderer != null && skeldSpriteRenderer.sprite != null)
            {
                dleksSpriteRenderer.sprite = skeldSpriteRenderer.sprite;
                dleksSpriteRenderer.flipX = true;
            }

            dleksButton.OnPressEvent = cloneButton.OnPressEvent;

            cloneButton.transform.position = new UnityEngine.Vector3(
                buttons[0].transform.position.x,
                cloneButton.transform.position.y,
                cloneButton.transform.position.z);
            dleksButton.transform.position = new UnityEngine.Vector3(
                buttons[1].transform.position.x,
                dleksButton.transform.position.y,
                dleksButton.transform.position.z);

            SwapPositions(cloneButton, dleksButton);
            SwapPositions(dleksButton, buttons[3]);

            __instance.buttons = new List<FreeplayPopoverButton>(__instance.buttons) { dleksButton }.ToArray();
        }
        catch (Exception error)
        {
            AmethystPlugin.Logger?.LogWarning("[Dleks] freeplay failed: " + error.Message);
        }
    }

    private static void SwapPositions(UnityEngine.Component one, UnityEngine.Component two)
    {
        (one.transform.position, two.transform.position) = (two.transform.position, one.transform.position);
    }
}

[HarmonyPatch(typeof(FreeplayPopover), nameof(FreeplayPopover.OnMapButtonPressed))]
internal static class AmethystFreeplayMapButtonPatch
{
    [HarmonyPrefix]
    private static void Prefix([HarmonyArgument(0)] FreeplayPopoverButton button)
    {
        try
        {
            AmethystFreeplayDleksPatch.FreeplayDleks = button != null && button.map == MapNames.Dleks;
        }
        catch (Exception)
        {
        }
    }
}

[HarmonyPatch(typeof(FreeplayPopover), nameof(FreeplayPopover.PlayMap))]
internal static class AmethystFreeplayMapSelectPatch
{
    [HarmonyPrefix]
    private static void Prefix([HarmonyArgument(0)] MapNames map)
    {
        try
        {
            AmethystFreeplayDleksPatch.FreeplayDleks = map == MapNames.Dleks;
        }
        catch (Exception)
        {
        }
    }
}

using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystNotifierLayer
{
    private static NotificationPopper _appliedTo;

    internal static void Apply(HudManager hud)
    {
        if (hud == null) return;
        try
        {
            NotificationPopper notifier = hud.Notifier;
            if (notifier == null) return;
            if (ReferenceEquals(_appliedTo, notifier)) return;
            var ap = notifier.GetComponent<AspectPosition>();
            if (ap == null) return;
            ap.DistanceFromEdge += Vector3.back * 900f;
            _appliedTo = notifier;
        }
        catch { }
    }
}

[HarmonyPatch(typeof(HudManager), "Start")]
internal static class AmethystNotifierLayerStartPatch
{
    private static void Postfix(HudManager __instance)
    {
        try { AmethystNotifierLayer.Apply(__instance); }
        catch { }
    }
}

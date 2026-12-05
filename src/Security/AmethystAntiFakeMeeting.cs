using HarmonyLib;
using InnerNet;
using UnityEngine;
using Amethyst.Patches;

namespace Amethyst;

internal static class AmethystAntiFakeMeeting
{
    private static float lastNote;

    internal static bool On => AmethystConfig.BlockFakeMeetings != null && AmethystConfig.BlockFakeMeetings.Value;

    internal static bool Illegal()
    {
        try
        {
            AmongUsClient client = AmongUsClient.Instance;
            return client != null
                && client.GameState == InnerNetClient.GameStates.Started
                && ShipStatus.Instance == null;
        }
        catch { return false; }
    }

    internal static void Kill(MeetingHud hud)
    {
        try { if (hud != null) hud.Close(); } catch { }
        try { if (hud != null && hud.gameObject != null) UnityEngine.Object.Destroy(hud.gameObject); } catch { }

        AmethystEarlyMeeting.RestoreLocalMeeting();

        if (Time.unscaledTime - lastNote < 1f) return;
        lastNote = Time.unscaledTime;
        AmethystSecurityNotify.Fire("BlockedFakeMeeting");
    }
}

[HarmonyPatch(typeof(MeetingHud), "Start")]
internal static class AmethystFakeMeetingStartPatch
{
    public static bool Prefix(MeetingHud __instance)
    {
        if (!AmethystAntiFakeMeeting.On || !AmethystAntiFakeMeeting.Illegal())
        {
            AmethystRpcGuard.MarkMeetingOpened();
            return true;
        }

        AmethystAntiFakeMeeting.Kill(__instance);
        return false;
    }
}

[HarmonyPatch(typeof(MeetingHud), "Close")]
internal static class AmethystMeetingClosePatch
{
    public static void Postfix()
    {
        AmethystRpcGuard.ClearMeetingOpened();
        AmethystRpcGuard.ClearRapidSabotage();
    }
}

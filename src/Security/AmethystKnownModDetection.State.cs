using System;
using System.Collections.Generic;
using Hazel;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystKnownModDetection
{
    internal static void Reset()
    {
        DetectedMods.Clear();
        Claimed.Clear();
        UnknownHits.Clear();
    }

    internal static void Forget(byte id)
    {
        try { DetectedMods.Remove(id); } catch { }
        try { Claimed.Remove(id); } catch { }
        try
        {
            for (int unknownCall = 0; unknownCall < 256; unknownCall++)
                UnknownHits.Remove((id << 8) | unknownCall);
        }
        catch { }
    }

    internal static string GetDetectedModName(PlayerControl player)
    {
        if (player == null) return null;
        if (DetectedMods.TryGetValue(player.PlayerId, out var dict) && dict != null && dict.Count > 0)
        {
            var names = new List<string>(dict);
            return string.Join("+", names);
        }
        return null;
    }

    internal static void Observe(PlayerControl sender, byte callId, MessageReader reader)
    {
        try
        {
            if (AmethystConfig.ForeignModDetect == null || !AmethystConfig.ForeignModDetect.Value) return;
            if (AmongUsClient.Instance == null) return;
            if (sender == null || sender == PlayerControl.LocalPlayer) return;
            if (sender.Data == null) return;

            CheckRpc(sender, callId, reader);
        }
        catch { }
    }
}

using System.Collections.Generic;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystMeetingDepartures
{
    private static readonly Dictionary<byte, int> Clients = new Dictionary<byte, int>();
    private static int _hudId;

    private static void Bind(MeetingHud hud)
    {
        if (hud == null) return;
        int instance = hud.GetInstanceID();
        if (instance == _hudId) return;
        Clear();
        _hudId = instance;
    }

    private static int ClientIdFromGameData(byte id)
    {
        try
        {
            GameData data = GameData.Instance;
            NetworkedPlayerInfo info = data != null ? data.GetPlayerById(id) : null;
            return info != null ? info.ClientId : 0;
        }
        catch { return 0; }
    }

    internal static bool IsDeparted(MeetingHud hud, byte id)
        => hud != null && hud.GetInstanceID() == _hudId && Clients.ContainsKey(id);

    internal static string LabelFor(byte id)
    {
        if (!Clients.TryGetValue(id, out int clientId)) return null;
        if (AmethystConfig.ShowLeftPlayers == null || !AmethystConfig.ShowLeftPlayers.Value) return null;
        if (clientId < 0) clientId = ClientIdFromGameData(id);
        return "<color=#6B6B6B>" + AmethystText.T(AmethystDisconnect.ReasonKey(id, clientId)) + "</color>";
    }

    internal static void Capture(MeetingHud hud, PlayerControl player, DisconnectReasons reason)
    {
        if (hud == null || player == null) return;
        Bind(hud);
        byte id = player.PlayerId;
        if (Clients.ContainsKey(id)) return;
        int clientId = -1;
        try { clientId = player.OwnerId; } catch { }
        Clients.Add(id, clientId);
    }

    internal static void Tick(MeetingHud hud)
    {
        if (hud == null || hud.playerStates == null) return;
        Bind(hud);
        AmethystMeetingScan.Refresh(hud);

        var states = hud.playerStates;
        int n = AmethystMeetingScan.Count;
        for (int i = 0; i < n; i++)
        {
            PlayerVoteArea area = states[i];
            if (area == null) continue;
            byte id = (byte)AmethystMeetingScan.IdAt(i);
            if (!Clients.ContainsKey(id) && !AmethystMeetingScan.GoneAt(i)) continue;
            Apply(area);
        }
    }

    private static void Apply(PlayerVoteArea area)
    {
        if (area == null) return;
        try
        {
            GameObject go = area.gameObject;
            if (go == null) return;
            if (!go.activeSelf) go.SetActive(true);

            if (!area.AmDead) area.SetDead(true);

            if (area.Buttons != null && area.Buttons.activeSelf) area.Buttons.SetActive(false);
            if (area.ThumbsDown != null && area.ThumbsDown.gameObject.activeSelf)
                area.ThumbsDown.gameObject.SetActive(false);

            Transform basePlate = area.transform.Find("votePlayerBase");
            if (basePlate != null && basePlate.gameObject.activeSelf) basePlate.gameObject.SetActive(false);
            Transform xBorder = area.transform.Find("deadX_border");
            if (xBorder != null && xBorder.gameObject.activeSelf) xBorder.gameObject.SetActive(false);

            area.ClearForResults();

            if (area.NameText != null && !area.NameText.enabled) area.NameText.enabled = true;

            Transform label = area.transform.Find("AmethystMeetingInfo_TMP");
            if (label == null) return;
            if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);
            TextMeshPro text = label.GetComponent<TextMeshPro>();
            if (text != null && !text.enabled && LabelFor(area.PlayerId.Value) != null) text.enabled = true;
        }
        catch { }
    }

    internal static int Signature(MeetingHud hud)
    {
        if (hud == null || hud.GetInstanceID() != _hudId) return 0;
        int value = Clients.Count;
        foreach (byte id in Clients.Keys)
            value = unchecked(value * 31 + id);
        return value;
    }

    internal static void Clear()
    {
        Clients.Clear();
        _hudId = 0;
    }
}

[HarmonyPatch(typeof(MeetingHud), "HandleDisconnectedPlayerVoteArea")]
internal static class AmethystMeetingDepartureCapturePatch
{
    private static void Prefix(MeetingHud __instance, [HarmonyArgument(0)] PlayerControl player,
        [HarmonyArgument(1)] DisconnectReasons reason)
    {
        try { AmethystMeetingDepartures.Capture(__instance, player, reason); }
        catch (System.Exception ex) { AmethystPlugin.Logger?.LogWarning("[MeetingDeparture] " + ex.Message); }
    }

    private static void Postfix(MeetingHud __instance)
    {
        try { AmethystMeetingDepartures.Tick(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(MeetingHud), "Update")]
internal static class AmethystMeetingDepartureTickPatch
{
    private static void Postfix(MeetingHud __instance)
    {
        try { AmethystMeetingDepartures.Tick(__instance); }
        catch { }
    }
}

[HarmonyPatch(typeof(MeetingHud), "OnDestroy")]
internal static class AmethystMeetingDepartureCleanupPatch
{
    private static void Finalizer() => AmethystMeetingDepartures.Clear();
}

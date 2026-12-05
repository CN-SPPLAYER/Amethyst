using System;
using System.Collections.Generic;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystRejoinGuard
{
    private const float Window = 60f;
    private const int Limit = 5;

    private sealed class Trail
    {
        internal float LeftAt = -1f;
        internal readonly List<float> Back = new List<float>(Limit + 2);
    }

    private static readonly Dictionary<string, Trail> Trails = new Dictionary<string, Trail>(StringComparer.Ordinal);

    private static int _gameId;
    private static bool _hasGameId;

    internal static bool Enabled => AmethystConfig.RejoinGuardOn != null && AmethystConfig.RejoinGuardOn.Value;

    internal static void OnJoined(ClientData data)
    {
        try
        {
            AmongUsClient client = AmongUsClient.Instance;
            if (client == null) return;
            SyncGameId(client);

            if (!Enabled) return;
            if (!client.AmHost) return;
            if (LobbyBehaviour.Instance == null) return;
            if (data == null) return;
            if (data.Id == client.ClientId || data.Id == client.HostId) return;

            string key = KeyOf(data);
            if (key == null) return;
            if (!Trails.TryGetValue(key, out Trail trail)) return;

            float now = Time.unscaledTime;
            if (trail.LeftAt < 0f) return;
            if (now - trail.LeftAt > Window)
            {
                trail.LeftAt = -1f;
                trail.Back.Clear();
                return;
            }

            trail.LeftAt = -1f;
            Prune(trail, now);
            trail.Back.Add(now);
            if (trail.Back.Count <= Limit) return;

            Trails.Remove(key);
            Act(client, data);
        }
        catch { }
    }

    internal static void OnLeft(ClientData data, DisconnectReasons reason)
    {
        try
        {
            AmongUsClient client = AmongUsClient.Instance;
            if (client == null) return;
            SyncGameId(client);

            if (!Enabled) return;
            if (!client.AmHost) return;
            if (LobbyBehaviour.Instance == null) return;
            if (reason == DisconnectReasons.ClientTimeout) return;
            if (data == null) return;
            if (data.Id == client.ClientId || data.Id == client.HostId) return;

            string key = KeyOf(data);
            if (key == null) return;
            if (!Trails.TryGetValue(key, out Trail trail))
            {
                trail = new Trail();
                Trails[key] = trail;
            }

            trail.LeftAt = Time.unscaledTime;
        }
        catch { }
    }

    private static void Act(AmongUsClient client, ClientData target)
    {
        string name = AmethystAccess.SafeName(target);
        string reason = AmethystText.T("RejoinGuardAction");

        try { AmethystDisconnect.RecordAction(target.Id, true, reason, name); } catch { }

        AmethystToast.Push(AmethystText.T("RejoinGuard"), AmethystNotifyText.Body(name, reason), 5f, AmethystNotifyKind.Danger);
        AmethystEventLog.Add(name + " " + reason, AmethystNotifyKind.Danger, AmethystEventCat.Join);

        client.KickPlayer(target.Id, true);
    }

    private static void SyncGameId(AmongUsClient client)
    {
        int id = client.GameId;
        if (_hasGameId && id == _gameId) return;
        _gameId = id;
        _hasGameId = true;
        Trails.Clear();
    }

    private static string KeyOf(ClientData c)
    {
        string puid = null;
        try { puid = (c.ProductUserId ?? string.Empty).Trim(); } catch { }
        if (!string.IsNullOrEmpty(puid)) return "p:" + puid;

        string fc = null;
        try { fc = (c.FriendCode ?? string.Empty).Trim(); } catch { }
        return string.IsNullOrEmpty(fc) ? null : "f:" + fc;
    }

    private static void Prune(Trail trail, float now)
    {
        if (trail.Back.Count == 0) return;
        int keep = 0;
        for (int i = 0; i < trail.Back.Count; i++)
        {
            if (now - trail.Back[i] > Window) continue;
            trail.Back[keep++] = trail.Back[i];
        }
        if (keep < trail.Back.Count) trail.Back.RemoveRange(keep, trail.Back.Count - keep);
    }
}

[HarmonyPatch(typeof(AmongUsClient), "OnPlayerJoined")]
internal static class AmethystRejoinGuardJoinPatch
{
    private static void Postfix([HarmonyArgument(0)] ClientData client)
    {
        try { AmethystRejoinGuard.OnJoined(client); } catch { }
    }
}

[HarmonyPatch(typeof(AmongUsClient), "OnPlayerLeft")]
internal static class AmethystRejoinGuardLeftPatch
{
    private static void Postfix([HarmonyArgument(0)] ClientData data, [HarmonyArgument(1)] DisconnectReasons reason)
    {
        try { AmethystRejoinGuard.OnLeft(data, reason); } catch { }
    }
}

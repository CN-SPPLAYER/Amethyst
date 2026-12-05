using System.Collections;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static class AmethystAutoRejoin
{
    private static int _gameId;
    private static string _regionName = string.Empty;
    private static string _pingServer = string.Empty;
    private static int _generation;
    private static bool _armed;
    private static bool _scheduled;

    internal static bool FeatureOn => AmethystConfig.AutoRejoinLobby != null && AmethystConfig.AutoRejoinLobby.Value;

    internal static void Arm(int gameId)
    {
        if (gameId == 0 || gameId == -1) return;

        SnapshotRegion(out string name, out string ping);
        _gameId = gameId;
        _regionName = name;
        _pingServer = ping;
        _armed = true;
        _scheduled = false;
        _generation++;
    }

    internal static void Cancel()
    {
        _armed = false;
        _scheduled = false;
        _gameId = 0;
        _regionName = string.Empty;
        _pingServer = string.Empty;
        _generation++;
    }

    internal static void CancelIfArmed()
    {
        if (_armed) Cancel();
    }

    internal static void OnDisconnected(AmongUsClient client)
    {
        if (!_armed || _scheduled) return;
        if (client == null || client != AmongUsClient.Instance) return;

        _scheduled = true;
        client.StartCoroutine(Rejoin(client, _generation).WrapToIl2Cpp());
    }

    private static IEnumerator Rejoin(AmongUsClient client, int generation)
    {
        yield return new WaitForSecondsRealtime(0.5f);

        if (!_armed || generation != _generation) yield break;

        if (client == null
            || client != AmongUsClient.Instance
            || !FeatureOn
            || client.AmConnected
            || client.isConnecting
            || client.mode != MatchMakerModes.None
            || client.GameState == InnerNetClient.GameStates.Joined
            || client.GameState == InnerNetClient.GameStates.Started)
        {
            Cancel();
            yield break;
        }

        SnapshotRegion(out string name, out string ping);
        if (!string.Equals(name, _regionName) || !string.Equals(ping, _pingServer))
        {
            Cancel();
            yield break;
        }

        EOSManager eos = EOSManager.Instance;
        if (eos == null || !eos.loginFlowFinished)
        {
            Cancel();
            yield break;
        }

        int gameId = _gameId;
        Cancel();
        client.StartCoroutine(client.CoFindGameInfoFromCodeAndJoin(gameId));
    }

    private static void SnapshotRegion(out string name, out string ping)
    {
        name = string.Empty;
        ping = string.Empty;

        try
        {
            ServerManager manager = ServerManager.Instance;
            IRegionInfo region = manager != null ? manager.CurrentRegion : null;
            if (region == null) return;
            name = region.Name ?? string.Empty;
            ping = region.PingServer ?? string.Empty;
        }
        catch
        {
            name = string.Empty;
            ping = string.Empty;
        }
    }
}

[HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.DisconnectInternal))]
internal static class AmethystAutoRejoinDisconnectPatch
{
    private static void Prefix(InnerNetClient __instance, DisconnectReasons reason)
    {
        try
        {
            if (reason != DisconnectReasons.ClientTimeout
                && reason != DisconnectReasons.Custom
                && reason != DisconnectReasons.Error
                && reason != DisconnectReasons.Unknown) return;
            if (!AmethystAutoRejoin.FeatureOn) return;

            AmongUsClient client = __instance != null ? __instance.TryCast<AmongUsClient>() : null;
            if (client == null || client != AmongUsClient.Instance) return;
            if (client.GameState != InnerNetClient.GameStates.Joined) return;
            if (client.NetworkMode != NetworkModes.OnlineGame) return;
            if (client.IsGameStarted) return;
            if (LobbyBehaviour.Instance == null) return;
            if (client.AmHost) return;
            if (client.mode != MatchMakerModes.Client) return;

            AmethystAutoRejoin.Arm(client.GameId);
        }
        catch
        {
            AmethystAutoRejoin.CancelIfArmed();
        }
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnDisconnected))]
internal static class AmethystAutoRejoinDisconnectedPatch
{
    private static void Postfix(AmongUsClient __instance)
    {
        try
        {
            AmethystAutoRejoin.OnDisconnected(__instance);
        }
        catch
        {
            AmethystAutoRejoin.Cancel();
        }
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
internal static class AmethystAutoRejoinJoinedPatch
{
    private static void Postfix()
    {
        AmethystAutoRejoin.Cancel();
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoFindGameInfoFromCodeAndJoin))]
internal static class AmethystAutoRejoinFindPatch
{
    private static void Prefix()
    {
        AmethystAutoRejoin.CancelIfArmed();
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoJoinOnlinePublicGame))]
internal static class AmethystAutoRejoinPublicPatch
{
    private static void Prefix()
    {
        AmethystAutoRejoin.CancelIfArmed();
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoJoinOnlineGameFromCode))]
internal static class AmethystAutoRejoinFromCodePatch
{
    private static void Prefix()
    {
        AmethystAutoRejoin.CancelIfArmed();
    }
}

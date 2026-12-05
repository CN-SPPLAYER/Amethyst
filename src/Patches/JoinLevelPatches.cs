using System.Collections.Generic;
using Hazel;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystJoinLevels
{
    private const uint MaxRaw = 9999u;
    private const float StableSeconds = 1.5f;

    private static readonly Dictionary<byte, uint> ByPlayerId = new Dictionary<byte, uint>();
    private static readonly Dictionary<int, uint> ByClientId = new Dictionary<int, uint>();
    private static readonly Dictionary<byte, (uint Raw, float Since)> Settled = new Dictionary<byte, (uint, float)>();

    private static bool ValidRaw(uint raw) => raw != uint.MaxValue && raw <= MaxRaw;

    internal static void Reset()
    {
        ByPlayerId.Clear();
        ByClientId.Clear();
        Settled.Clear();
    }

    internal static void Remember(PlayerControl player, uint raw)
    {
        if (player == null || raw == 0u || !ValidRaw(raw)) return;
        try { ByPlayerId[player.PlayerId] = raw; } catch { }
        try
        {
            ClientData c = AmongUsClient.Instance != null ? AmongUsClient.Instance.GetClientFromCharacter(player) : null;
            if (c != null && c.Id >= 0) ByClientId[c.Id] = raw;
        }
        catch { }
    }

    internal static void RememberRpc(PlayerControl player, uint raw) => Remember(player, raw);

    internal static void RememberClient(int clientId, uint raw)
    {
        if (clientId < 0 || raw == 0u || !ValidRaw(raw)) return;
        ByClientId[clientId] = raw;
    }

    internal static void RememberCurrent(PlayerControl player)
    {
        try
        {
            if (player == null || player.Data == null || player.Data.IsIncomplete) return;
            uint raw = player.Data.PlayerLevel;
            if (raw == 0u || !ValidRaw(raw)) return;
            Remember(player, raw);
            Track(player.PlayerId, raw);
        }
        catch { }
    }

    internal static bool TryGet(int clientId, out uint raw)
    {
        raw = 0u;
        return clientId >= 0 && ByClientId.TryGetValue(clientId, out raw) && raw > 0u;
    }

    private static void Track(byte playerId, uint raw)
    {
        if (Settled.TryGetValue(playerId, out var seen) && seen.Raw == raw) return;
        Settled[playerId] = (raw, Time.realtimeSinceStartup);
    }

    private static bool Stable(byte playerId, uint raw)
    {
        if (!Settled.TryGetValue(playerId, out var seen) || seen.Raw != raw)
        {
            Settled[playerId] = (raw, Time.realtimeSinceStartup);
            return false;
        }
        return Time.realtimeSinceStartup - seen.Since >= StableSeconds;
    }

    private static bool TryCache(PlayerControl player, out uint raw)
    {
        raw = 0u;
        if (player == null) return false;
        try { if (ByPlayerId.TryGetValue(player.PlayerId, out raw) && raw > 0u) return true; } catch { }
        try
        {
            ClientData c = AmongUsClient.Instance != null ? AmongUsClient.Instance.GetClientFromCharacter(player) : null;
            if (c != null && ByClientId.TryGetValue(c.Id, out raw) && raw > 0u) return true;
        }
        catch { }
        return false;
    }

    internal static bool TryRaw(int clientId, PlayerControl pc, out uint raw)
    {
        raw = 0u;
        try
        {
            if (pc != null && pc.Data != null && !pc.Data.IsIncomplete)
            {
                uint live = pc.Data.PlayerLevel;
                if (live != 0u && ValidRaw(live))
                {
                    raw = live;
                    Remember(pc, live);
                    return true;
                }
            }
        }
        catch { }

        if (TryCache(pc, out raw)) return true;
        if (clientId >= 0 && ByClientId.TryGetValue(clientId, out raw) && raw > 0u) return true;

        raw = 0u;
        return false;
    }

    internal static string Display(int clientId, PlayerControl pc)
        => TryRaw(clientId, pc, out uint raw) ? (raw + 1u).ToString() : "?";

    internal static string Display(PlayerControl pc)
    {
        int id = -1;
        try { if (pc != null) id = pc.OwnerId; } catch { }
        return Display(id, pc);
    }

    internal static string Display(ClientData c)
    {
        if (c == null) return "?";
        if (c.Character != null)
        {
            string viaChar = Display(c.Id, c.Character);
            if (viaChar != "?") return viaChar;
        }
        if (TryGet(c.Id, out uint raw)) return (raw + 1u).ToString();
        try
        {
            uint live = c.PlayerLevel;
            if (live != 0u && ValidRaw(live)) return (live + 1u).ToString();
        }
        catch { }
        return "?";
    }

    internal static bool TryLevel(int clientId, PlayerControl pc, out int level)
    {
        level = 0;
        if (pc == null || pc.Data == null || pc.Data.IsIncomplete) return false;

        uint live = pc.Data.PlayerLevel;
        if (live == 0u || !ValidRaw(live)) return false;

        byte playerId = pc.PlayerId;
        if (!Stable(playerId, live)) return false;

        ClientData c = null;
        try
        {
            if (AmongUsClient.Instance != null)
                c = clientId >= 0 ? AmongUsClient.Instance.FindClientById(clientId) : AmongUsClient.Instance.GetClientFromCharacter(pc);
        }
        catch { }

        bool reportedKnown = false;
        if (c != null)
        {
            uint reported = c.PlayerLevel;
            if (reported != 0u && ValidRaw(reported))
            {
                if (reported != live) return false;
                reportedKnown = true;
            }
        }

        if (live > 1000u && !reportedKnown) return false;

        Remember(pc, live);
        level = (int)(live + 1u);
        return true;
    }

    internal static void Inspect(InnerNetClient net, MessageReader reader)
    {
        if (net == null || reader == null || reader.Tag != 1 || !net.AmHost) return;

        MessageReader copy = null;
        MessageReader plat = null;
        try
        {
            copy = MessageReader.Get(reader);
            int gameId = copy.ReadInt32();
            if (gameId != net.GameId) return;
            int clientId = copy.ReadInt32();
            if (clientId == net.ClientId) return;

            copy.ReadInt32();
            copy.ReadString();
            plat = copy.ReadMessage();
            int platformId = plat.Tag;
            plat.ReadString();
            if (platformId == 4 || platformId == 9) plat.ReadUInt64();
            else if (platformId == 10) plat.ReadUInt64();

            uint level = copy.ReadPackedUInt32();
            if (level == 0u || !ValidRaw(level)) return;
            RememberClient(clientId, level);
        }
        catch { }
        finally
        {
            try { plat?.Recycle(); } catch { }
            try { copy?.Recycle(); } catch { }
        }
    }
}

[HarmonyPatch(typeof(InnerNetClient), "HandleMessage")]
internal static class AmethystJoinLevelPatch
{
    [HarmonyPriority(Priority.First)]
    public static void Prefix(InnerNetClient __instance, [HarmonyArgument(0)] MessageReader reader)
    {
        try { AmethystJoinLevels.Inspect(__instance, reader); }
        catch { }
    }
}

[HarmonyPatch(typeof(PlayerControl), "HandleRpc")]
internal static class AmethystLevelRpcPatch
{
    public static void Postfix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (callId != 38 || __instance == null || reader == null) return;
        MessageReader copy = null;
        try
        {
            copy = MessageReader.Get(reader);
            uint raw = copy.ReadPackedUInt32();
            AmethystJoinLevels.RememberRpc(__instance, raw);
        }
        catch { }
        finally { try { copy?.Recycle(); } catch { } }
    }
}

[HarmonyPatch(typeof(PlayerControl), "SetLevel")]
internal static class AmethystLevelSetPatch
{
    public static void Postfix(PlayerControl __instance, [HarmonyArgument(0)] uint level)
    {
        if (__instance == null || level == 0u) return;
        try { AmethystJoinLevels.Remember(__instance, level); } catch { }
    }
}

[HarmonyPatch(typeof(NetworkedPlayerInfo), "Deserialize")]
internal static class AmethystLevelInfoPatch
{
    public static void Postfix(NetworkedPlayerInfo __instance)
    {
        if (__instance == null) return;
        try
        {
            if (__instance.IsIncomplete) return;
            uint raw = __instance.PlayerLevel;
            if (raw == 0u || raw == uint.MaxValue || raw > 9999u) return;
            int clientId = __instance.ClientId;
            if (clientId < 0) return;
            AmethystJoinLevels.RememberClient(clientId, raw);
        }
        catch { }
    }
}

[HarmonyPatch(typeof(AmongUsClient), "OnGameJoined")]
internal static class AmethystJoinLevelResetPatch
{
    private static void Postfix() => AmethystJoinLevels.Reset();
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnDisconnected))]
internal static class AmethystJoinLevelLeftPatch
{
    private static void Postfix() => AmethystJoinLevels.Reset();
}

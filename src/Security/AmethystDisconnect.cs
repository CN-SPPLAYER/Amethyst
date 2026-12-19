using System.Collections.Generic;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static class AmethystDisconnect
{
    private static readonly Dictionary<int, DisconnectReasons> Reasons = new Dictionary<int, DisconnectReasons>();

    private static readonly Dictionary<int, DisconnectReasons> PlayerReasons = new Dictionary<int, DisconnectReasons>();

    private struct OurAction
    {
        internal bool Ban;
        internal bool Ours;
        internal string Reason;
        internal string PlayerName;
        internal bool Shown;
        internal float At;
    }

    private static readonly Dictionary<int, OurAction> OurActions = new Dictionary<int, OurAction>();

    private static readonly HashSet<int> AnnouncedLeaves = new HashSet<int>();

    private const float ActionTtl = 90f;

    private const float SuppressWindow = 1.5f;

    private static float NotificationSuppressAt = -1f;

    internal static void Record(PlayerControl player, DisconnectReasons reason)
    {
        try { if (player != null) SetReason(Reasons, player.OwnerId, reason); } catch { }
        try { if (player != null) SetReason(PlayerReasons, player.PlayerId, reason); } catch { }
    }

    private static bool IsGeneric(DisconnectReasons reason)
        => reason == DisconnectReasons.ExitGame || reason == DisconnectReasons.Unknown;

    private static void SetReason(Dictionary<int, DisconnectReasons> map, int key, DisconnectReasons reason)
    {
        if (map.TryGetValue(key, out DisconnectReasons old) && !IsGeneric(old) && IsGeneric(reason)) return;
        map[key] = reason;
    }

    internal static DisconnectReasons GetByPlayerId(byte playerId)
        => PlayerReasons.TryGetValue(playerId, out DisconnectReasons r) ? r : DisconnectReasons.Unknown;

    internal static void RecordById(int clientId, DisconnectReasons reason)
    {
        try { if (clientId >= 0) SetReason(Reasons, clientId, reason); } catch { }
    }

    internal static DisconnectReasons Get(int clientId)
        => Reasons.TryGetValue(clientId, out DisconnectReasons r) ? r : DisconnectReasons.Unknown;

    internal static void RecordAction(int clientId, bool ban, string reason, string playerName = null)
    {
        try
        {
            if (clientId < 0) return;
            PruneExpired();
            OurActions[clientId] = new OurAction
            {
                Ban = ban,
                Ours = true,
                Reason = reason ?? string.Empty,
                PlayerName = playerName ?? string.Empty,
                Shown = false,
                At = Time.realtimeSinceStartup,
            };
        }
        catch { }
    }

    internal static void RecordManualAction(int clientId, bool ban)
    {
        try
        {
            if (clientId < 0) return;
            PruneExpired();
            float now = Time.realtimeSinceStartup;
            if (OurActions.TryGetValue(clientId, out OurAction existing) && now - existing.At <= ActionTtl) return;
            OurActions[clientId] = new OurAction
            {
                Ban = ban,
                Ours = false,
                Reason = string.Empty,
                PlayerName = string.Empty,
                Shown = false,
                At = now,
            };
        }
        catch { }
    }

    internal static bool TryGetAction(int clientId, out bool ban, out string reason, out bool ours)
    {
        if (OurActions.TryGetValue(clientId, out OurAction a))
        {
            if (Time.realtimeSinceStartup - a.At > ActionTtl)
            {
                OurActions.Remove(clientId);
            }
            else
            {
                ban = a.Ban;
                reason = a.Reason;
                ours = a.Ours;
                return true;
            }
        }
        ban = false; reason = null; ours = false; return false;
    }

    internal static void OnPlayerDisconnected(PlayerControl player)
    {
        try
        {
            if (player == null) return;

            int clientId = player.OwnerId;
            string name = AmethystNameColor.Strip(player.Data != null ? player.Data.PlayerName : null).Trim();

            if (OurActions.TryGetValue(clientId, out OurAction action))
            {
                if (action.Shown || Time.realtimeSinceStartup - action.At > ActionTtl) return;

                if (name.Length == 0) name = (action.PlayerName ?? string.Empty).Trim();

                action.Shown = true;
                OurActions[clientId] = action;

                if (PushCustomMessage(name, action.Ban, action.Ours ? action.Reason : string.Empty))
                    NotificationSuppressAt = Time.realtimeSinceStartup;
                return;
            }

            if (AmethystConfig.ShowLeftPlayers == null || !AmethystConfig.ShowLeftPlayers.Value) return;

            DisconnectReasons reason = GetByPlayerId(player.PlayerId);
            if (reason == DisconnectReasons.Unknown) reason = Get(clientId);
            if (IsGeneric(reason)) return;

            if (PushReasonMessage(name, AmethystText.T(ReasonKeyFor(reason))))
                NotificationSuppressAt = Time.realtimeSinceStartup;
        }
        catch { }
    }

    internal static string ReasonKey(byte playerId, int clientId)
    {
        try
        {
            if (TryGetAction(clientId, out bool ban, out _, out bool ours))
                return ban ? (ours ? "LeaveReasonModBan" : "LeaveReasonBanned")
                           : (ours ? "LeaveReasonModKick" : "LeaveReasonKicked");

            DisconnectReasons reason = GetByPlayerId(playerId);
            if (reason == DisconnectReasons.Unknown) reason = Get(clientId);
            return ReasonKeyFor(reason);
        }
        catch { }
        return "MeetingLeftPlayer";
    }

    private static string ReasonKeyFor(DisconnectReasons reason)
    {
        switch (reason)
        {
            case DisconnectReasons.ExitGame: return "LeaveReasonQuit";
            case DisconnectReasons.Kicked: return "LeaveReasonKicked";
            case DisconnectReasons.Banned: return "LeaveReasonBanned";
            case DisconnectReasons.Hacking: return "LeaveReasonCheater";
            case DisconnectReasons.ClientTimeout: return "LeaveReasonTimeout";
        }
        return "MeetingLeftPlayer";
    }

    internal static bool PushReasonMessage(string playerName, string text)
    {
        try
        {
            string who = (playerName ?? string.Empty).Trim();
            string body = (text ?? string.Empty).Trim();
            if (body.Length == 0) return false;

            string full = who.Length == 0 ? body : $"{who} {body}";

            HudManager hud = HudManager.Instance;
            if (hud == null || hud.Notifier == null) return false;
            hud.Notifier.AddDisconnectMessage(full);
            return true;
        }
        catch { return false; }
    }

    internal static bool ConsumeNotificationSuppression()
    {
        try
        {
            if (NotificationSuppressAt < 0f) return false;
            bool pending = Time.realtimeSinceStartup - NotificationSuppressAt <= SuppressWindow;
            NotificationSuppressAt = -1f;
            return pending;
        }
        catch { NotificationSuppressAt = -1f; return false; }
    }

    private static void PruneExpired()
    {
        if (OurActions.Count == 0) return;
        float now = Time.realtimeSinceStartup;
        List<int> dead = null;
        foreach (var kv in OurActions)
        {
            if (now - kv.Value.At <= ActionTtl) continue;
            (dead ??= new List<int>()).Add(kv.Key);
        }
        if (dead == null) return;
        for (int i = 0; i < dead.Count; i++) OurActions.Remove(dead[i]);
    }

    internal static bool MarkLeaveAnnounced(int clientId) => AnnouncedLeaves.Add(clientId);

    internal static string ActorName()
    {
        try
        {
            AmongUsClient client = AmongUsClient.Instance;
            if (client != null && client.AmHost)
            {
                PlayerControl local = PlayerControl.LocalPlayer;
                if (local != null && local.Data != null)
                    return AmethystNameColor.Strip(local.Data.PlayerName).Trim();
            }

            if (client != null)
            {
                ClientData host = client.GetHost();
                if (host != null && host.Character != null && host.Character.Data != null)
                    return AmethystNameColor.Strip(host.Character.Data.PlayerName).Trim();
            }
        }
        catch { }
        return string.Empty;
    }

    internal static string ActionPhrase(bool ban, string reason)
    {
        try
        {
            string detail = (reason ?? string.Empty).Trim();
            string head = AmethystText.T(ban ? "BannedByUs" : "KickedByUs", ActorName(), detail);
            if (detail.Length == 0) head = head.TrimEnd(' ', ':', '：', '（', '）', '(', ')');
            return head;
        }
        catch { return string.Empty; }
    }

    internal static bool PushCustomMessage(string playerName, bool ban, string reason)
    {
        try
        {
            string who = (playerName ?? string.Empty).Trim();
            string head = ActionPhrase(ban, reason);
            string full = who.Length == 0 ? head : $"{who} {head}";
            if (full.Trim().Length == 0) return false;

            HudManager hud = HudManager.Instance;
            if (hud == null || hud.Notifier == null) return false;
            hud.Notifier.AddDisconnectMessage(full);
            return true;
        }
        catch { return false; }
    }

    internal static void ForgetClient(int clientId)
    {
        try
        {
            if (clientId < 0) return;
            Reasons.Remove(clientId);
            OurActions.Remove(clientId);
            AnnouncedLeaves.Remove(clientId);
        }
        catch { }
    }

    internal static void ForgetPlayer(int playerId)
    {
        try
        {
            if (playerId >= 0) PlayerReasons.Remove(playerId);
        }
        catch { }
    }

    internal static void Clear()
    {
        Reasons.Clear();
        PlayerReasons.Clear();
        OurActions.Clear();
        AnnouncedLeaves.Clear();
        NotificationSuppressAt = -1f;
    }
}

[HarmonyPatch(typeof(GameData), "HandleDisconnect", new[] { typeof(PlayerControl), typeof(DisconnectReasons) })]
internal static class AmethystDisconnectHandlePatch
{
    private static void Prefix(PlayerControl player, DisconnectReasons reason)
    {
        try { if (player != null) AmethystAccess.ForgetViolations(player.OwnerId); } catch { }
        AmethystDisconnect.Record(player, reason);
        AmethystDisconnect.OnPlayerDisconnected(player);
    }
}

[HarmonyPatch(typeof(InnerNetClient), "KickPlayer")]
internal static class AmethystDisconnectKickPatch
{
    private static void Prefix(InnerNetClient __instance, int clientId, bool ban)
    {
        try
        {
            if (__instance == null || !__instance.AmHost) return;
            if (clientId < 0 || clientId == __instance.ClientId || clientId == __instance.HostId) return;
            AmethystDisconnect.RecordManualAction(clientId, ban);
        }
        catch { }
    }
}

[HarmonyPatch(typeof(AmongUsClient), "OnPlayerLeft")]
internal static class AmethystDisconnectLeftPatch
{
    private static void Postfix(ClientData data, DisconnectReasons reason)
    {
        try { if (data != null) AmethystDisconnect.RecordById(data.Id, reason); } catch { }
    }
}

[HarmonyPatch(typeof(AmongUsClient), "OnPlayerJoined")]
internal static class AmethystDisconnectJoinPatch
{
    private static void Prefix([HarmonyArgument(0)] ClientData data)
    {
        try { if (data != null) AmethystDisconnect.ForgetClient(data.Id); } catch { }
    }
}

[HarmonyPatch(typeof(GameData), "AddPlayer")]
internal static class AmethystDisconnectAddPlayerPatch
{
    private static void Postfix([HarmonyArgument(0)] PlayerControl player, NetworkedPlayerInfo __result)
    {
        try
        {
            int playerId = __result != null ? __result.PlayerId : (player != null ? player.PlayerId : -1);
            AmethystDisconnect.ForgetPlayer(playerId);
        }
        catch { }
    }
}

[HarmonyPatch(typeof(GameData), "ShowNotification")]
internal static class AmethystShowNotificationGuard
{
    static bool Prefix([HarmonyArgument(0)] string playerName, [HarmonyArgument(1)] DisconnectReasons reason)
    {
        try { return !AmethystDisconnect.ConsumeNotificationSuppression(); }
        catch { return true; }
    }
}

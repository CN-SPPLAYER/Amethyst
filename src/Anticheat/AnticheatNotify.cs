using System;

namespace Amethyst.Anticheat;

internal static class AnticheatNotify
{
    internal static void Send(PlayerControl player, string reason, int count, int threshold, bool punished, Anticheat.Punishments action)
    {
        string title = AmethystText.T("AcNotifyTitle");
        string name = PlayerName(player);
        string reasonText = TranslateReason(reason);
        string body = punished
            ? AmethystText.T("AcNotifyBodyAction", name, reasonText, count, threshold, ActionText(action))
            : AmethystText.T("AcNotifyBody", name, reasonText, count, threshold);

        Push(title, body, punished ? AmethystNotifyKind.Danger : AmethystNotifyKind.Warning);
    }

    internal static void SendAnonymous(string reason)
    {
        string title = AmethystText.T("AcNotifyTitle");
        string body = AmethystText.T("AcNotifyAnonymous", TranslateReason(reason));
        Push(title, body, AmethystNotifyKind.Danger);
    }

    private static void Push(string title, string body, AmethystNotifyKind kind)
    {
        try { AmethystToast.Push(title, body, 10f, kind); } catch { }
        try { AmethystEventLog.Add(title + ": " + body, kind); } catch { }
        AmethystPlugin.Logger?.LogWarning("[Anticheat] " + body);
    }

    private static string PlayerName(PlayerControl player)
    {
        try
        {
            if (player != null && player.Data != null && !string.IsNullOrEmpty(player.Data.PlayerName))
                return player.Data.PlayerName;
        }
        catch (Exception)
        {
        }

        return "?";
    }

    private static string ActionText(Anticheat.Punishments action)
    {
        return action switch
        {
            Anticheat.Punishments.Kick => AmethystText.T("Kick"),
            Anticheat.Punishments.ErrorKick => AmethystText.T("ErrorKick"),
            Anticheat.Punishments.Ban => AmethystText.T("Ban"),
            _ => string.Empty
        };
    }

    internal static string TranslateReason(string reason)
    {
        if (string.IsNullOrEmpty(reason)) return AmethystText.T("AcReasonGeneric");

        string text = reason.ToLowerInvariant();

        if (text.Contains("crash exploit")) return AmethystText.T("AcReasonCrash");
        if (text.Contains("kick exploit")) return AmethystText.T("AcReasonKick");
        if (text.Contains("votekick") || text.Contains("vote-kick")) return AmethystText.T("AcReasonVote");
        if (text.Contains("clientready")) return AmethystText.T("AcReasonClientReady");
        if (text.Contains("scenechange") || text.Contains("scene change") || text.Contains("tutorial")) return AmethystText.T("AcReasonScene");
        if (text.Contains("despawn")) return AmethystText.T("AcReasonDespawn");
        if (text.Contains("spoofed platform")) return AmethystText.T("AcReasonSpoof");
        if (text.Contains("ladder")) return AmethystText.T("AcReasonLadder");
        if (text.Contains("close doors") || text.Contains("doors")) return AmethystText.T("AcReasonDoors");
        if (text.Contains("playanimation") || text.Contains("animation")) return AmethystText.T("AcReasonAnimation");
        if (text.Contains("setscanner") || text.Contains("scanner") || text.Contains("scan")) return AmethystText.T("AcReasonScan");
        if (text.Contains("setstartcounter") || text.Contains("start counter")) return AmethystText.T("AcReasonStart");
        if (text.Contains("setcolor") || text.Contains("color")) return AmethystText.T("AcReasonColor");
        if (text.Contains("setlevel") || text.Contains("level")) return AmethystText.T("AcReasonLevel");
        if (text.Contains("setname") || text.Contains("name")) return AmethystText.T("AcReasonName");
        if (text.Contains("task")) return AmethystText.T("AcReasonTask");
        if (text.Contains("vent")) return AmethystText.T("AcReasonVent");
        if (text.Contains("exiled")) return AmethystText.T("AcReasonExiled");
        if (text.Contains("meeting") || text.Contains("report")) return AmethystText.T("AcReasonReport");
        if (text.Contains("snapto") || text.Contains("snap")) return AmethystText.T("AcReasonSnap");
        if (text.Contains("system") || text.Contains("sabotage") || text.Contains("reactor") || text.Contains("switch") || text.Contains("lifesupp") || text.Contains("mushroom")) return AmethystText.T("AcReasonSystem");
        if (text.Contains("platform")) return AmethystText.T("AcReasonPlatform");

        return AmethystText.T("AcReasonGeneric");
    }
}

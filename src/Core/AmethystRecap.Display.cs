using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static partial class AmethystRecap
{
    private const float MaxNameEm = 18f;

    private static string ReasonKey(GameOverReason r)
    {
        switch (r)
        {
            case GameOverReason.CrewmatesByVote: return "RecapReasonVoteOut";
            case GameOverReason.CrewmatesByTask: return "RecapReasonTasks";
            case GameOverReason.ImpostorsByVote: return "RecapReasonCrewVotedOut";
            case GameOverReason.ImpostorsByKill: return "RecapReasonKills";
            case GameOverReason.ImpostorsBySabotage: return "RecapReasonSabotage";
            case GameOverReason.ImpostorDisconnect: return "RecapReasonImpDisconnect";
            case GameOverReason.CrewmateDisconnect: return "RecapReasonCrewDisconnect";
            case GameOverReason.HideAndSeek_CrewmatesByTimer: return "RecapReasonHsTimer";
            case GameOverReason.HideAndSeek_ImpostorsByKills: return "RecapReasonHsKills";
            default: return null;
        }
    }

    internal static List<(bool Winner, int ColorId, string[] Cells)> Rows()
    {
        var rows = new List<(bool, int, string[])>(_entries.Count);
        _entries.Sort(CompareForDisplay);
        foreach (var entry in _entries)
        {
            if (entry == null) continue;
            string faction = Tint(entry.Impostor ? "RecapImpFaction" : "RecapCrewFaction", entry.Impostor ? "#FF8898" : "#87E4DB");
            rows.Add((entry.Winner, entry.ColorId, new[]
            {
                FitName(entry), faction, RoleText(entry), entry.ProgressText ?? string.Empty,
                StatusText(entry), DeathText(entry)
            }));
        }
        return rows;
    }

    internal static void MatchWinners()
    {
        var winners = EndGameResult.CachedWinners;
        if (winners == null || winners.Count == 0) return;

        var used = new HashSet<byte>();
        for (int i = 0; i < winners.Count; i++)
        {
            CachedPlayerData data = winners[i];
            if (data == null) continue;

            int colorId = data.Outfit != null ? data.Outfit.ColorId : -1;
            string name = StripTags(data.PlayerName ?? string.Empty).Trim();

            for (int j = 0; j < _entries.Count; j++)
            {
                RecapEntry e = _entries[j];
                if (e == null || used.Contains(e.PlayerId)) continue;
                if (e.ColorId != colorId) continue;
                if (!string.Equals(StripTags(e.Name ?? string.Empty).Trim(), name, StringComparison.Ordinal)) continue;

                e.Winner = true;
                used.Add(e.PlayerId);
                break;
            }
        }
    }

    internal static string WinnerRole(string name, int colorId, HashSet<byte> used)
    {
        foreach (RecapEntry e in _entries)
        {
            if (used.Contains(e.PlayerId) || e.ColorId != colorId || StripTags(e.Name) != StripTags(name)) continue;
            used.Add(e.PlayerId);
            return !string.IsNullOrEmpty(e.RoleAliveText) ? e.RoleAliveText : e.RoleDeadText;
        }
        return string.Empty;
    }

    private static string RoleText(RecapEntry e)
    {
        string alive = e.RoleAliveText;
        string dead = e.RoleDeadText;

        if (!string.IsNullOrEmpty(alive) && !string.IsNullOrEmpty(dead) && !string.Equals(alive, dead, StringComparison.Ordinal))
            return alive + " → " + dead;

        return string.IsNullOrEmpty(alive) ? dead : alive;
    }

    private static int CompareForDisplay(RecapEntry a, RecapEntry b)
    {
        int c = b.Winner.CompareTo(a.Winner);
        if (c != 0) return c;
        c = a.Disconnected.CompareTo(b.Disconnected);
        if (c != 0) return c;
        c = a.Dead.CompareTo(b.Dead);
        if (c != 0) return c;
        c = b.Impostor.CompareTo(a.Impostor);
        if (c != 0) return c;
        return a.PlayerId.CompareTo(b.PlayerId);
    }

    private static string FitName(RecapEntry e)
    {
        string name = string.IsNullOrEmpty(e.Name) ? ("#" + e.PlayerId) : e.Name;
        name = name.Replace('<', '\u2039').Replace('>', '\u203A').Trim();

        return Truncate(name, MaxNameEm);
    }

    private static string Truncate(string text, float maxEm)
    {
        if (string.IsNullOrEmpty(text)) return text;

        float used = 0f;
        int cut = 0;
        for (int i = 0; i < text.Length; i++)
        {
            float w = CharEm(text[i]);
            if (used + w > maxEm) break;
            used += w;
            cut = i + 1;
        }

        if (cut >= text.Length) return text;
        if (cut > 0 && char.IsLowSurrogate(text[cut])) cut--;
        return text.Substring(0, cut) + "…";
    }

    private static float CharEm(char c) => c < 0x1100 ? 0.55f : 1f;

    private static string StatusText(RecapEntry e)
    {
        try
        {
            if (e.Dead || e.Disconnected) return Tint("RecapDead", "#FF8898");
            return Tint("RecapAlive", "#71E4BC");
        }
        catch { return string.Empty; }
    }

    private static string DeathText(RecapEntry e)
    {
        if (!e.Dead) return string.Empty;

        try
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                RecapEntry judge = _entries[i];
                if (judge == null || judge.JudgedId != e.PlayerId) continue;

                string judgeName = AmethystColors.Name(
                    string.IsNullOrEmpty(judge.Name) ? ("#" + judge.PlayerId) : judge.Name, judge.ColorId);
                return $"<color=#CECDFD>{AmethystText.T("RecapJudge")}</color> {judgeName}";
            }

            switch (e.Death)
            {
                case RecapDeath.Kill:
                    string killer = e.KillerId != byte.MaxValue && _byId.TryGetValue(e.KillerId, out RecapEntry k) && k != null
                        ? AmethystColors.Name(string.IsNullOrEmpty(k.Name) ? ("#" + k.PlayerId) : k.Name, k.ColorId)
                        : "?";
                    return $"<color=#FF1919>{AmethystText.T("RecapKilledBy")}</color> {killer}";

                case RecapDeath.Exile:
                    return Tint("RecapExiled", "#BEA5FF");

                case RecapDeath.Disconnect:
                    return Tint("RecapDisconnected", "#838383");

                default:
                    return string.Empty;
            }
        }
        catch { return string.Empty; }
    }

    private static string Tint(string key, string hex)
        => $"<color={hex}>{AmethystText.T(key)}</color>";

    internal static string StripTags(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0) return s;
        var sb = new StringBuilder(s.Length);
        bool inTag = false;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '<') { inTag = true; continue; }
            if (c == '>') { inTag = false; continue; }
            if (!inTag) sb.Append(c);
        }
        return sb.ToString();
    }
}

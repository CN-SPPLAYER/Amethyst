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


    internal static List<string> Rows()
    {
        var rows = new List<string>();
        _entries.Sort(CompareForDisplay);

        int count = _entries.Count;
        if (count == 0) return rows;

        var names = new List<string>(count);
        var progress = new List<string>(count);
        var status = new List<string>(count);
        var roles = new List<string>(count);
        var deaths = new List<string>(count);
        var winners = new List<bool>(count);

        float nameEm = 0f;
        float progressEm = 0f;
        float statusEm = 0f;
        float roleEm = 0f;
        bool anyWinner = false;

        for (int i = 0; i < count; i++)
        {
            RecapEntry e = _entries[i];
            if (e == null) continue;

            string faction = Tint(e.Impostor ? "RecapImpFaction" : "RecapCrewFaction", e.Impostor ? "#FF1919" : "#8CFFFF");
            string cell = faction + "  " + AmethystColors.Name(FitName(e, faction), e.ColorId);
            string progressText = e.ProgressText ?? string.Empty;
            string statusText = StatusText(e);
            string roleText = RoleText(e);
            string deathText = DeathText(e);

            names.Add(cell);
            progress.Add(progressText);
            status.Add(statusText);
            roles.Add(roleText);
            deaths.Add(deathText);
            winners.Add(e.Winner);
            if (e.Winner) anyWinner = true;

            nameEm = Mathf.Max(nameEm, TaggedWidth(cell));
            progressEm = Mathf.Max(progressEm, TaggedWidth(progressText));
            statusEm = Mathf.Max(statusEm, TaggedWidth(statusText));
            roleEm = Mathf.Max(roleEm, TaggedWidth(roleText));
        }

        if (names.Count == 0) return rows;

        float namePos = anyWinner ? 1.6f : 0f;
        float progressPos = namePos + nameEm + 1.2f;
        float statusPos = progressPos + progressEm + 1.2f;
        float rolePos = statusPos + statusEm + 1.2f;
        float deathPos = rolePos + roleEm + 1.2f;

        string star = "<color=#" + ColorUtility.ToHtmlStringRGB(AmethystStyle.Current.Accent) + ">★</color>";
        var sb = new StringBuilder(192);

        for (int i = 0; i < names.Count; i++)
        {
            sb.Clear();

            if (winners[i]) sb.Append(star);
            if (anyWinner) sb.Append(Pos(namePos));
            sb.Append(names[i]);

            if (progress[i].Length > 0) sb.Append(Pos(progressPos)).Append(progress[i]);
            if (status[i].Length > 0) sb.Append(Pos(statusPos)).Append(status[i]);
            if (roles[i].Length > 0) sb.Append(Pos(rolePos)).Append(roles[i]);
            if (deaths[i].Length > 0) sb.Append(Pos(deathPos)).Append(deaths[i]);

            rows.Add(sb.ToString());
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


    private static string FitName(RecapEntry e, string faction)
    {
        string name = string.IsNullOrEmpty(e.Name) ? ("#" + e.PlayerId) : e.Name;
        name = name.Replace('<', '\u2039').Replace('>', '\u203A').Trim();

        float room = MaxNameEm - TaggedWidth(faction) - 2f;
        if (room < 3f) room = 3f;
        return Truncate(name, room);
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


    private static float TaggedWidth(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0f;

        string plain = StripTags(text);
        float width = 0f;
        for (int i = 0; i < plain.Length; i++) width += CharEm(plain[i]);
        return width;
    }


    private static float CharEm(char c) => c < 0x1100 ? 0.55f : 1f;


    private static string Pos(float em)
        => "<pos=" + em.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "em>";


    private static string StatusText(RecapEntry e)
    {
        try
        {
            if (e.Dead || e.Disconnected) return Tint("RecapDead", "#FF0600");
            return Tint("RecapAlive", "#80FF00");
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
                    return Tint("RecapExiled", "#6B2FBB");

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


    internal static string PlainText()
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(ResultFaction))
            sb.Append(AmethystText.T("RecapGameResult")).Append(": ").Append(StripTags(ResultFaction)).Append('\n');
        if (!string.IsNullOrEmpty(ResultReason))
            sb.Append(AmethystText.T("RecapWinReason")).Append(": ").Append(StripTags(ResultReason)).Append('\n');

        List<string> rows = Rows();
        for (int i = 0; i < rows.Count; i++)
            sb.Append(StripTags(rows[i])).Append('\n');

        return sb.ToString();
    }


    private static string StripTags(string s)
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

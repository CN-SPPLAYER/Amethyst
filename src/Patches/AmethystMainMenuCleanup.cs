using System.Globalization;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(VersionShower), "Start")]
internal static class AmethystVersionShowerPatch
{
    private static void Postfix(VersionShower __instance)
    {
        AmethystVersionLine.ApplyOnce(__instance);
    }
}

internal static class AmethystVersionLine
{
    private const float VersionScale = 0.9f;

    private static Transform _scaledText;
    private static Vector3 _baseScale;
    private static float _baseFont;

    internal static void ApplyOnce(VersionShower shower)
    {
        if (shower == null) return;
        try
        {
            TMP_Text text = shower.text;
            if (text == null) return;

            string line = Build();
            if (!string.IsNullOrEmpty(line))
            {
                text.text = line;
                ApplyScale(text);
                text.ForceMeshUpdate();
            }
        }
        catch { }
    }

    private static void ApplyScale(TMP_Text text)
    {
        try
        {
            Transform t = text.transform;
            if (_scaledText == null || _scaledText != t)
            {
                _scaledText = t;
                _baseScale = t.localScale;
                _baseFont = text.fontSize;
            }

            if (text.enableAutoSizing)
            {
                Vector3 want = _baseScale * VersionScale;
                if ((t.localScale - want).sqrMagnitude > 1e-6f) t.localScale = want;
                return;
            }

            float size = _baseFont * VersionScale;
            if (Mathf.Abs(text.fontSize - size) > 0.01f) text.fontSize = size;
        }
        catch (System.Exception)
        {
            _scaledText = null;
        }
    }

    private static string Build()
    {
        string platform = Platform();
        string version = Version();
        string build = BuildNumber();

        var sb = new StringBuilder(64);
        sb.Append("Among Us");
        if (!string.IsNullOrEmpty(platform)) sb.Append(' ').Append(platform);
        if (!string.IsNullOrEmpty(version)) sb.Append(' ').Append(version);
        if (!string.IsNullOrEmpty(build)) sb.Append(" build(").Append(build).Append(')');
        return sb.ToString();
    }

    private static string BuildNumber()
    {
        try
        {
            int n = Constants.pipelineBuildNumber;
            if (n > 0) return n.ToString(CultureInfo.InvariantCulture);
        }
        catch { }

        try
        {
            string extra = Constants.extraBuildVersionInfo;
            if (!string.IsNullOrEmpty(extra))
            {
                int start = -1;
                for (int i = 0; i < extra.Length; i++)
                {
                    if (char.IsDigit(extra[i])) { start = i; break; }
                }
                if (start >= 0)
                {
                    int end = start;
                    while (end < extra.Length && char.IsDigit(extra[end])) end++;
                    return extra.Substring(start, end - start);
                }
            }
        }
        catch { }

        try
        {
            string v = Application.version;
            if (!string.IsNullOrEmpty(v))
            {
                int idx = v.LastIndexOf('.');
                if (idx >= 0 && idx + 1 < v.Length)
                {
                    string tail = v.Substring(idx + 1);
                    bool allDigits = true;
                    for (int i = 0; i < tail.Length; i++)
                    {
                        if (!char.IsDigit(tail[i])) { allDigits = false; break; }
                    }
                    if (allDigits && tail.Length > 0) return tail;
                }
            }
        }
        catch { }

        return null;
    }

    private static string Platform()
    {
        try
        {
            try
            {
                Platforms p = Platforms.Unknown;
                var pd = Constants.GetPlatformData();
                if (pd != null) p = pd.Platform;
                else p = Constants.GetPlatformType();

                string name = MapPlatform(p);
                if (!string.IsNullOrEmpty(name)) return name;
            }
            catch { }

            try { string s = Constants.GetCurrentPlatformName(); if (NameOk(s)) return s.Trim(); } catch { }
            try { string s = Constants.GetPlatformName(); if (NameOk(s)) return s.Trim(); } catch { }
            try { string s = Constants.GetPurchasingPlatformType(); if (NameOk(s)) return s.Trim(); } catch { }
            return null;
        }
        catch { return null; }
    }

    private static bool NameOk(string s)
        => !string.IsNullOrWhiteSpace(s)
           && !s.Trim().Equals("TESTNAME", System.StringComparison.OrdinalIgnoreCase);

    private static string MapPlatform(Platforms platform)
    {
        return platform switch
        {
            Platforms.StandaloneSteamPC => "Steam",
            Platforms.StandaloneEpicPC => "Epic Games",
            Platforms.StandaloneWin10 => "Microsoft Store",
            Platforms.StandaloneMac => "Mac OS",
            Platforms.StandaloneItch => "Itch.io",
            Platforms.Xbox => "Xbox",
            Platforms.Playstation => "Playstation",
            Platforms.Switch => "Switch",
            Platforms.Android => "Android",
            Platforms.IPhone => "IPhone",
            (Platforms)112 => "Starlight", 
            _ => null,
        };
    }

    private static string Version()
    {
        try
        {
            try
            {
                var rd = ReferenceDataManager.Instance?.Refdata;
                string v = rd?.userFacingVersion;
                if (!string.IsNullOrWhiteSpace(v))
                {
                    v = v.Trim();
                    return (v[0] == 'v' || v[0] == 'V') ? v : "v" + v;
                }
            }
            catch { }

            try
            {
                string v = Application.version;
                if (!string.IsNullOrWhiteSpace(v))
                {
                    v = v.Trim();
                    if (!LooksLikeDate(v)) return StripBuildSuffix(v);
                }
            }
            catch { }

            return null;
        }
        catch { return null; }
    }

    private static string StripBuildSuffix(string v)
    {
        int end = v.Length;
        while (end > 1 && !char.IsDigit(v[end - 1])) end--;
        return end == 0 ? null : v.Substring(0, end);
    }

    private static bool LooksLikeDate(string s)
    {
        try
        {
            string[] parts = s.Split('.');
            if (parts.Length != 3) return false;
            if (parts[0].Length != 4) return false;
            if (parts[1].Length < 1 || parts[1].Length > 2) return false;
            if (parts[2].Length < 1 || parts[2].Length > 2) return false;

            for (int i = 0; i < 3; i++)
                for (int j = 0; j < parts[i].Length; j++)
                    if (!char.IsDigit(parts[i][j])) return false;

            int month = int.Parse(parts[1], CultureInfo.InvariantCulture);
            int day = int.Parse(parts[2], CultureInfo.InvariantCulture);
            return month >= 1 && month <= 12 && day >= 1 && day <= 31;
        }
        catch { return false; }
    }
}

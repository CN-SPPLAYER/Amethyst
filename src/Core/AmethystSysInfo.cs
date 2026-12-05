using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Amethyst;

internal static class AmethystSysInfo
{
    private static string _os, _game, _bepInEx, _mods;
    private static bool _osDone, _gameDone, _bepInExDone, _modsDone;

    internal static string Os()
    {
        if (!_osDone) { _os = CalcOs(); _osDone = true; }
        return _os;
    }

    internal static string Game()
    {
        if (!_gameDone) { _game = CalcGame(); _gameDone = true; }
        return _game;
    }

    internal static string BepInExVersion()
    {
        if (!_bepInExDone) { _bepInEx = CalcBepInEx(); _bepInExDone = true; }
        return _bepInEx;
    }

    internal static string ModCount()
    {
        if (!_modsDone) { _mods = CalcModCount(); _modsDone = true; }
        return _mods;
    }

    private static string CalcOs()
    {
        try
        {
            Version v = Environment.OSVersion.Version;
            string name = WindowsName(v);
            if (!string.IsNullOrEmpty(name))
            {
                string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString();
                return name + " (" + arch + ")";
            }
        }
        catch { }

        try
        {
            string desc = System.Runtime.InteropServices.RuntimeInformation.OSDescription;
            if (!string.IsNullOrEmpty(desc))
            {
                if (desc.StartsWith("Microsoft ", StringComparison.Ordinal)) desc = desc.Substring("Microsoft ".Length);
                string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString();
                return desc + " (" + arch + ")";
            }
        }
        catch { }

        try { return Environment.OSVersion.VersionString; } catch { }
        return "—";
    }

    private static readonly int[] Win11Builds = { 22000, 22621, 22631, 26100, 26200 };
    private static readonly string[] Win11Names = { "21H2", "22H2", "23H2", "24H2", "25H2" };
    private static readonly int[] Win10Builds = { 10240, 10586, 14393, 15063, 16299, 17134, 17763, 18362, 18363, 19041, 19042, 19043, 19044, 19045 };
    private static readonly string[] Win10Names = { "1507", "1511", "1607", "1703", "1709", "1803", "1809", "1903", "1909", "2004", "20H2", "21H1", "21H2", "22H2" };

    private static string WindowsName(Version v)
    {
        if (v == null) return null;
        if (v.Major == 10)
        {
            if (v.Build >= 22000) return Joined("Windows 11", ReleaseOf(Win11Builds, Win11Names, v.Build));
            return Joined("Windows 10", ReleaseOf(Win10Builds, Win10Names, v.Build));
        }
        if (v.Major == 6 && v.Minor == 3) return "Windows 8.1";
        if (v.Major == 6 && v.Minor == 2) return "Windows 8";
        if (v.Major == 6 && v.Minor == 1) return "Windows 7";
        return null;
    }

    private static string Joined(string name, string release)
    {
        return string.IsNullOrEmpty(release) ? name : name + " " + release;
    }

    private static string ReleaseOf(int[] builds, string[] names, int build)
    {
        string name = null;
        for (int i = 0; i < builds.Length; i++)
        {
            if (build >= builds[i]) name = names[i];
        }
        return name;
    }

    private static string CalcGame()
    {
        try
        {
            string v = Application.version;
            if (!string.IsNullOrEmpty(v)) return v;
        }
        catch { }
        return "—";
    }

    private static string CalcBepInEx()
    {
        string v = PathsProp("DisplayBepInExVersion");
        if (string.IsNullOrEmpty(v)) v = PathsProp("BepInExVersion");
        if (!string.IsNullOrEmpty(v)) return v;

        try { return typeof(BepInEx.Paths).Assembly.GetName().Version.ToString(); } catch { }
        return "—";
    }

    private static string PathsProp(string name)
    {
        try
        {
            PropertyInfo p = typeof(BepInEx.Paths).GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            object v = p != null ? p.GetValue(null, null) : null;
            string s = v != null ? v.ToString() : null;
            return string.IsNullOrEmpty(s) ? null : s;
        }
        catch { return null; }
    }

    private static string CalcModCount()
    {
        
        try
        {
            var chain = BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance;
            if (chain != null && chain.Plugins != null) return chain.Plugins.Count.ToString();
        }
        catch { }

        try
        {
            string dir = BepInEx.Paths.PluginPath;
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                return Directory.GetFiles(dir, "*.dll", SearchOption.AllDirectories).Length.ToString();
        }
        catch { }

        return "—";
    }
}

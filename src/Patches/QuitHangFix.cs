using System;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class QuitHangFix
{
    internal static bool IsQuitting { get; private set; }

    internal static void OnQuitCommitted()
    {
        IsQuitting = true;
    }
}

[HarmonyPatch(typeof(Application), nameof(Application.Quit), new Type[] { })]
internal static class QuitHangFixPatch
{
    [HarmonyPriority(Priority.First)]
    private static bool Prefix()
    {
        QuitHangFix.OnQuitCommitted();

        if (AmethystPlatform.IsAndroid) return true;

        try
        {
            Process.GetCurrentProcess().Kill();
        }
        catch (Exception)
        {
            return true;
        }

        return false;
    }
}

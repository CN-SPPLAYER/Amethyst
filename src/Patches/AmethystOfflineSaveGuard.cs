using AmongUs.Data;
using HarmonyLib;

namespace Amethyst.Patches;

internal static class AmethystOfflineSaveGuard
{
    private static bool _offline;

    internal static bool Skip => _offline;

    [HarmonyPatch(typeof(EOSManager), nameof(EOSManager.ContinueInOfflineMode))]
    [HarmonyPrefix]
    private static void Prefix()
    {
        _offline = true;
    }

    [HarmonyPatch(typeof(EOSManager), nameof(EOSManager.ContinueInOfflineMode))]
    [HarmonyPostfix]
    private static void Postfix()
    {
        _offline = false;
    }
}

[HarmonyPatch(typeof(AbstractSaveData), nameof(AbstractSaveData.ForceSave))]
internal static class AmethystOfflineSaveGuardForcePatch
{
    private static bool Prefix()
    {
        return !AmethystOfflineSaveGuard.Skip;
    }
}

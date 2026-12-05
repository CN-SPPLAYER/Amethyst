using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(IGameOptionsExtensions), nameof(IGameOptionsExtensions.GetAdjustedNumImpostors))]
internal static class AmethystForceImpostor
{
    private static bool Prefix(IGameOptions gameOptions, int playerCount, ref int __result)
    {
        try
        {
            if (gameOptions == null) return true;
            if (playerCount >= 4) return true;
            if (playerCount < 1) return true;

            int configured = gameOptions.NumImpostors;
            int limited = Mathf.Min(configured, playerCount - 1);
            __result = Mathf.Max(1, limited);
            return false;
        }
        catch { return true; }
    }
}

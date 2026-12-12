using System;
using Amethyst.Api;
using HarmonyLib;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystDeadVoteReveal
{
    [HarmonyPatch(typeof(LogicOptionsNormal), "GetAnonymousVotes")]
    [HarmonyPostfix]
    private static void GetAnonymousVotes_Postfix(ref bool __result)
    {
        try
        {
            if (!AmethystApi.LocalIsFreeSoul) return;
            if (!AmethystConfig.ShowVotedForWhom.Value) return;

            __result = false;
        }
        catch (Exception)
        {
            return;
        }
    }
}

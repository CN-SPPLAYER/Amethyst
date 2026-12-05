using System;
using AmongUs.GameOptions;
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
            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null) return;

            var data = local.Data;
            if (data == null || !data.IsDead) return;

            RoleTypes role = data.RoleType;
            if (role == RoleTypes.GuardianAngel || role == RoleTypes.SpiritGuide) return;

            if (!AmethystConfig.ShowVotedForWhom.Value) return;

            __result = false;
        }
        catch (Exception)
        {
            return;
        }
    }
}

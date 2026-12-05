using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(Vent), nameof(Vent.SetOutline))]
internal static class AmethystVentRoleColor
{
    private static void Postfix(Vent __instance, bool on, bool mainTarget)
    {
        try
        {
            if (!AmethystRoleColors.Enabled) return;
            if (__instance == null) return;

            SpriteRenderer rend = __instance.myRend;
            if (rend == null) return;

            var material = rend.material;
            if (material == null) return;

            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return;

            var role = local.Data.Role;
            if (role == null) return;
            if (!role.CanVent) return;

            Color color = AmethystRoleColors.ColorOf(role.Role);

            material.SetFloat("_Outline", on ? 1f : 0f);
            material.SetColor("_OutlineColor", color);
            material.SetColor("_AddColor", mainTarget ? color : Color.clear);
        }
        catch { return; }
    }
}

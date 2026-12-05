using HarmonyLib;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(PrivacyPolicyScreen), nameof(PrivacyPolicyScreen.Show))]
internal static class AmethystSkipPrivacyPolicy
{
    private static void Postfix(PrivacyPolicyScreen __instance)
    {
        try { if (__instance != null) __instance.gameObject.SetActive(false); } catch { }
    }
}

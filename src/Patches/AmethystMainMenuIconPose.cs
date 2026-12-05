using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(MainMenuManager), "Awake")]
internal static class AmethystMainMenuIconPosePatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        try
        {
            if (__instance == null || __instance.mainButtons == null) return;

            for (int i = 0; i < __instance.mainButtons.Count; i++)
            {
                PassiveButton button = __instance.mainButtons[i];
                if (button == null || button.activeSprites == null) continue;

                Transform icon = button.activeSprites.transform.Find("Icon");
                if (icon == null) continue;

                bool rotate = button.name != "Inventory Button";

                if (rotate) icon.localEulerAngles -= new Vector3(0f, 0f, 10f);
                icon.localScale += new Vector3(0.12f, 0.12f, 0f);

                AspectPosition anchor = icon.GetComponent<AspectPosition>();
                if (anchor != null)
                {
                    anchor.DistanceFromEdge += new Vector3(-0.02f, 0.1f, 0f);
                    anchor.AdjustPosition();
                }
                else
                {
                    icon.localPosition += new Vector3(-0.02f, 0.1f, 0f);
                }
            }
        }
        catch { }
    }
}

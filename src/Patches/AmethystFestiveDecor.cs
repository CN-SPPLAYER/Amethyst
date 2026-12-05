using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystFestiveDecor
{
    private const int HalloweenMonth = 10;
    private const int AnniversaryMonth = 6;

    private static int Mode()
    {
        if (AmethystConfig.FestiveDecor == null) return 0;
        return Mathf.Clamp(AmethystConfig.FestiveDecor.Value, 0, 2);
    }

    [HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
    [HarmonyPostfix]
    private static void ShipStatusStartPostfix(ShipStatus __instance)
    {
        if (__instance == null) return;
        Scan(__instance.transform, Mode());
    }

    [HarmonyPatch(typeof(MapDecor), nameof(MapDecor.Awake))]
    [HarmonyPostfix]
    private static void MapDecorAwakePostfix(MapDecor __instance)
    {
        if (__instance == null) return;
        Scan(__instance.transform, Mode());
    }

    internal static void ApplyLive()
    {
        int mode = Mode();

        ShipStatus ship = null;
        try { ship = ShipStatus.Instance; }
        catch { }

        if (ship != null)
        {
            Transform root = null;
            try { root = ship.transform; }
            catch { }

            Scan(root, mode);
        }

        MapDecor[] decors = null;
        try { decors = UnityEngine.Object.FindObjectsOfType<MapDecor>(true); }
        catch { }
        if (decors == null) return;

        for (int i = 0; i < decors.Length; i++)
        {
            try
            {
                MapDecor decor = decors[i];
                if (decor == null) continue;

                Scan(decor.transform, mode);
            }
            catch { }
        }
    }

    private static void Scan(Transform root, int mode)
    {
        if (root == null) return;

        DateHide[] hides = null;
        try { hides = root.GetComponentsInChildren<DateHide>(true); }
        catch { }
        if (hides == null) return;

        for (int i = 0; i < hides.Length; i++)
        {
            DateHide hide = hides[i];
            if (hide == null) continue;

            try
            {
                int month = hide.MonthStart;
                if (month != HalloweenMonth && month != AnniversaryMonth) continue;

                bool want = mode == 1 && month == HalloweenMonth || mode == 2 && month == AnniversaryMonth;

                GameObject go = hide.gameObject;
                if (go == null || go.activeSelf == want) continue;

                go.SetActive(want);
            }
            catch { }
        }
    }
}

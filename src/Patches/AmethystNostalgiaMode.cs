using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystBodyShape
{
    private const float NativeNameYWithoutHat = 0.8f;
    private const float NativeNameYWithHat = 1.0f;
    private const float NativeNameZ = -0.5f;

    private static readonly HashSet<int> RewiredBodies = new HashSet<int>();

    private static int _lastShape = -1;

    internal static int Value => AmethystConfig.BodyShape != null ? AmethystConfig.BodyShape.Value : 0;

    internal static bool Classic => Value == 1;
    internal static bool Horse => Value == 2;
    internal static bool Long => Value == 3;

    internal static void Apply()
    {
        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return;

            int shape = Value;
            bool longNow = shape == 3;
            bool normal = shape == 0;
            bool wasLong = _lastShape == 3 || AnyLongBodyActive();
            _lastShape = shape;

            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null || pc.MyPhysics == null) continue;

                try
                {
                    pc.MyPhysics.SetBodyType(pc.BodyType);
                }
                catch { }

                if (longNow)
                {
                    EnableLongBody(pc);
                    continue;
                }

                try
                {
                    LongBoiPlayerBody body = pc.GetComponent<LongBoiPlayerBody>();
                    if (body != null)
                    {
                        body.StopAllCoroutines();
                        body.ShouldLongAround = false;
                        body.enabled = false;
                        if (body.headSprite != null) body.headSprite.gameObject.SetActive(false);
                        if (body.neckSprite != null) body.neckSprite.gameObject.SetActive(false);
                        if (body.foregroundNeckSprite != null) body.foregroundNeckSprite.gameObject.SetActive(false);
                    }
                }
                catch { }

                try
                {
                    CosmeticsLayer cos = pc.cosmetics;
                    if (cos == null) continue;

                    cos.SetHatVisorVisible(true);
                    cos.AdjustCosmeticRotations(0f);

                    if (normal && cos.currentBodySprite != null && cos.currentBodySprite.BodySprite != null)
                        cos.currentBodySprite.BodySprite.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

                    if (wasLong) RestoreNamePosition(pc, cos);
                }
                catch { }
            }
        }
        catch (Exception error)
        {
            AmethystPlugin.Logger?.LogWarning("[BodyShape] refresh failed: " + error.Message);
        }
    }

    private static bool AnyLongBodyActive()
    {
        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return false;

            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null) continue;
                LongBoiPlayerBody body = pc.GetComponent<LongBoiPlayerBody>();
                if (body != null && body.ShouldLongAround) return true;
            }
        }
        catch { }
        return false;
    }

    private static void EnableLongBody(PlayerControl pc)
    {
        LongBoiPlayerBody body = pc.GetComponent<LongBoiPlayerBody>();
        if (body == null) return;

        EnsureLongBodyRewired(body);
        body.enabled = true;
        body.ShouldLongAround = true;
        if (body.headSprite != null) body.headSprite.gameObject.SetActive(true);
        if (body.neckSprite != null) body.neckSprite.gameObject.SetActive(true);
        if (body.foregroundNeckSprite != null) body.foregroundNeckSprite.gameObject.SetActive(true);
        if (body.hideCosmeticsQC && body.cosmeticLayer != null) body.cosmeticLayer.SetHatVisorVisible(false);

        PlayerControl owner = body.myPlayerControl;
        if (owner != null && owner.Data != null && owner.Data.DefaultOutfit != null)
        {
            body.StopAllCoroutines();
            body.SetHeightFromColor(owner.Data.DefaultOutfit.ColorId);
        }
    }

    internal static void EnsureLongBodyRewired(LongBoiPlayerBody body)
    {
        if (body == null) return;
        int id = body.GetInstanceID();
        if (RewiredBodies.Contains(id)) return;

        CosmeticsLayer layer = body.cosmeticLayer;
        if (layer == null) return;

        layer.OnSetBodyAsGhost += (Action)body.SetPoolableGhost;
        layer.OnColorChange += (Action<int>)body.SetHeightFromColor;
        layer.OnCosmeticSet += (Action<string, int, CosmeticsLayer.CosmeticKind>)body.OnCosmeticSet;
        body.gameObject.layer = 8;
        RewiredBodies.Add(id);
    }

    private static void RestoreNamePosition(PlayerControl pc, CosmeticsLayer cos)
    {
        string hatId = null;
        try
        {
            if (pc.CurrentOutfit != null) hatId = pc.CurrentOutfit.HatId;
            else if (pc.Data != null && pc.Data.DefaultOutfit != null) hatId = pc.Data.DefaultOutfit.HatId;
        }
        catch { }

        if (string.IsNullOrEmpty(hatId))
        {
            try { if (cos.hat != null && cos.hat.Hat != null) hatId = cos.hat.Hat.ProductId; } catch { }
        }

        float y = string.IsNullOrEmpty(hatId) ? NativeNameYWithoutHat : NativeNameYWithHat;
        cos.SetNamePosition(new Vector3(0f, y, NativeNameZ));
    }
}

[HarmonyPatch(typeof(NormalGameManager), nameof(NormalGameManager.GetBodyType))]
internal static class AmethystBodyShapeNormalPatch
{
    private static void Postfix(ref PlayerBodyTypes __result)
    {
        if (AmethystBodyShape.Horse) { __result = PlayerBodyTypes.Horse; return; }
        if (AmethystBodyShape.Long) { __result = PlayerBodyTypes.Long; return; }
        if (AmethystBodyShape.Classic) __result = PlayerBodyTypes.Classic;
    }
}

[HarmonyPatch(typeof(HideAndSeekManager), nameof(HideAndSeekManager.GetBodyType))]
internal static class AmethystBodyShapeHnSPatch
{
    private static void Postfix(PlayerControl player, ref PlayerBodyTypes __result)
    {
        bool impostor = false;
        try { impostor = player != null && player.Data != null && player.Data.Role != null && player.Data.Role.IsImpostor; } catch { }

        if (AmethystBodyShape.Horse)
        {
            __result = impostor ? PlayerBodyTypes.Seeker : PlayerBodyTypes.Horse;
            return;
        }

        if (AmethystBodyShape.Long)
        {
            __result = impostor ? PlayerBodyTypes.LongSeeker : PlayerBodyTypes.Long;
            return;
        }

        if (AmethystBodyShape.Classic)
        {
            __result = impostor ? PlayerBodyTypes.Seeker : PlayerBodyTypes.Classic;
        }
    }
}

[HarmonyPatch(typeof(LongBoiPlayerBody))]
internal static class AmethystLongBodyPatches
{
    [HarmonyPatch(nameof(LongBoiPlayerBody.Awake))]
    [HarmonyPrefix]
    private static bool Awake_Prefix(LongBoiPlayerBody __instance)
    {
        if (!AmethystBodyShape.Long) return false;

        try { AmethystBodyShape.EnsureLongBodyRewired(__instance); }
        catch { }

        return false;
    }

    [HarmonyPatch(nameof(LongBoiPlayerBody.Start))]
    [HarmonyPrefix]
    private static bool Start_Prefix(LongBoiPlayerBody __instance)
    {
        if (!AmethystBodyShape.Long)
        {
            try
            {
                __instance.ShouldLongAround = false;
                if (__instance.headSprite != null) __instance.headSprite.gameObject.SetActive(false);
                if (__instance.neckSprite != null) __instance.neckSprite.gameObject.SetActive(false);
                if (__instance.foregroundNeckSprite != null) __instance.foregroundNeckSprite.gameObject.SetActive(false);
            }
            catch { }

            return false;
        }

        try
        {
            __instance.ShouldLongAround = true;
            if (__instance.hideCosmeticsQC) __instance.cosmeticLayer.SetHatVisorVisible(false);

            __instance.SetupNeckGrowth(false, false);

            if (__instance.isExiledPlayer)
            {
                ShipStatus ship = ShipStatus.Instance;
                if (ship == null || ship.Type != ShipStatus.MapType.Fungle) __instance.cosmeticLayer.AdjustCosmeticRotations(-17.75f);
            }

            if (!__instance.isPoolablePlayer) __instance.cosmeticLayer.ValidateCosmetics();

            if (__instance.myPlayerControl != null)
            {
                __instance.StopAllCoroutines();
                __instance.SetHeightFromColor(__instance.myPlayerControl.Data.DefaultOutfit.ColorId);
            }
        }
        catch { }

        return false;
    }

    [HarmonyPatch(nameof(LongBoiPlayerBody.SetHeightFromColor))]
    [HarmonyPrefix]
    private static bool SetHeightFromColor_Prefix(int colorIndex)
    {
        return !AmethystBodyShape.Long || colorIndex != byte.MaxValue;
    }

    [HarmonyPatch(nameof(LongBoiPlayerBody.SetHeighFromDistanceHnS))]
    [HarmonyPrefix]
    private static bool SetHeightFromDistance_Prefix(LongBoiPlayerBody __instance, ref float distance)
    {
        if (!AmethystBodyShape.Long) return true;

        try
        {
            __instance.targetHeight = distance / 10f + 0.5f;
            __instance.SetupNeckGrowth(true, false);
        }
        catch { }

        return false;
    }
}

[HarmonyPatch(typeof(HatManager), nameof(HatManager.CheckLongModeValidCosmetic))]
internal static class AmethystLongCosmeticPatch
{
    private static void Postfix(ref bool __result)
    {
        if (AmethystBodyShape.Long || AmethystBodyShape.Horse) __result = true;
    }
}

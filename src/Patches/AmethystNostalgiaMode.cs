using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystBodyShape
{
    internal const float NameY = 0f;

    private static readonly HashSet<int> NameTracked = new HashSet<int>();

    private static int _lastShape = -1;
    private static float _restoreUntil;
    private static float _nextSeed;

    internal static int Value => AmethystConfig.BodyShape != null ? AmethystConfig.BodyShape.Value : 0;

    internal static bool Classic => Value == 1;
    internal static bool Horse => Value == 2;
    internal static bool Long => Value == 3;

    internal static void Reset()
    {
        NameTracked.Clear();
    }

    internal static void Apply()
    {
        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return;

            bool longNow = Value == 3;
            bool normal = Value == 0;

            int shape = Value;
            int prev = _lastShape;
            if (prev == 3 && shape != 3) _restoreUntil = Time.unscaledTime + 5f;
            _lastShape = shape;

            bool keepBaseline = prev == 0 || prev == 1;
            for (int i = 0; i < all.Count; i++)
            {
                PlayerControl pc = all[i];
                if (pc == null || pc.MyPhysics == null) continue;

                if (longNow) SnapshotNameRaw(pc, keepBaseline);

                try
                {
                    pc.MyPhysics.SetBodyType(pc.BodyType);
                }
                catch { }

                if (longNow) continue;

                try
                {
                    LongBoiPlayerBody body = pc.GetComponent<LongBoiPlayerBody>();
                    if (body != null && !body.ShouldLongAround)
                    {
                        body.StopAllCoroutines();
                        body.enabled = false;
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

                    RestoreName(pc, cos);
                }
                catch { }
            }
        }
        catch (Exception error)
        {
            AmethystPlugin.Logger?.LogWarning("[BodyShape] refresh failed: " + error.Message);
        }
    }

    internal static void CaptureAll()
    {
        if (Value == 3) return;

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return;

            for (int i = 0; i < all.Count; i++) SnapshotName(all[i]);
        }
        catch { }
    }

    internal static void SnapshotName(PlayerControl pc)
    {
        if (pc == null) return;
        if (!IsPlainBody(pc)) return;
        NameTracked.Add(pc.GetInstanceID());
    }

    private static void TakeNamePose(PlayerControl pc)
    {
        SnapshotName(pc);
    }

    private static void SnapshotNameRaw(PlayerControl pc, bool allow)
    {
        if (!allow) return;
        if (pc == null) return;
        NameTracked.Add(pc.GetInstanceID());
    }

    private static bool IsPlainBody(PlayerControl pc)
    {
        try
        {
            PlayerBodyTypes type = pc.BodyType;
            return type != PlayerBodyTypes.Long && type != PlayerBodyTypes.LongSeeker
                && type != PlayerBodyTypes.Horse;
        }
        catch { return true; }
    }

    internal static void EnforceAll()
    {
        if (Value == 3) return;
        if (NameTracked.Count == 0) return;

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return;

            for (int i = 0; i < all.Count; i++) Enforce(all[i]);
        }
        catch { }
    }

    internal static void Enforce(PlayerControl pc)
    {
        if (pc == null) return;
        if (Value == 3) return;
        if (!IsPlainBody(pc)) return;
        if (!NameTracked.Contains(pc.GetInstanceID())) return;

        try
        {
            CosmeticsLayer cos = pc.cosmetics;
            if (cos != null) RestoreName(pc, cos);
        }
        catch { }
    }

    private static void RestoreName(PlayerControl pc, CosmeticsLayer cos)
    {
        Transform t = null;
        try { if (cos.nameText != null) t = cos.nameText.transform; } catch { t = null; }
        if (t == null) return;

        Vector3 pos = t.localPosition;
        if (Mathf.Abs(pos.x) > 1e-4f || Mathf.Abs(pos.y - NameY) > 1e-4f || Mathf.Abs(pos.z) > 1e-4f)
            t.localPosition = new Vector3(0f, NameY, 0f);

        Vector3 scl = t.localScale;
        if (Mathf.Abs(scl.x - 1f) > 1e-4f || Mathf.Abs(scl.y - 1f) > 1e-4f)
            t.localScale = Vector3.one;
    }

    internal static void Tick()
    {
        if (Value == 3) return;
        if (Time.unscaledTime < _nextSeed) return;
        _nextSeed = Time.unscaledTime + 1f;

        if (_lastShape == -1) _lastShape = Value;

        try
        {
            var all = PlayerControl.AllPlayerControls;
            if (all == null) return;

            for (int i = 0; i < all.Count; i++) SnapshotName(all[i]);
        }
        catch { }
    }

    internal static bool IsHnSSeeker(PlayerControl pc)
    {
        try
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.IsHideAndSeek()
                && pc.Data != null && pc.Data.Role != null && pc.Data.Role.IsImpostor;
        }
        catch { return false; }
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

        try
        {
            __instance.cosmeticLayer.OnSetBodyAsGhost += (Action)__instance.SetPoolableGhost;
            __instance.cosmeticLayer.OnColorChange += (Action<int>)__instance.SetHeightFromColor;
            __instance.cosmeticLayer.OnCosmeticSet += (Action<string, int, CosmeticsLayer.CosmeticKind>)__instance.OnCosmeticSet;
            __instance.gameObject.layer = 8;
        }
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

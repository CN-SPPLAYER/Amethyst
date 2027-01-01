using System;
using System.Collections.Generic;
using AmongUs.Data;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(MainMenuManager), "Start")]
internal static class AmethystOutfitPrefabCachePatch
{
    internal static PassiveButton ButtonPrefab;

    private static void Postfix(MainMenuManager __instance)
    {
        if (__instance == null || __instance.inventoryButton == null) return;
        try
        {
            if (ButtonPrefab != null) return;

            ButtonPrefab = UnityEngine.Object.Instantiate(__instance.inventoryButton);
            UnityEngine.Object.DontDestroyOnLoad(ButtonPrefab.gameObject);
            ButtonPrefab.transform.SetParent(null, false);
            ButtonPrefab.gameObject.SetActive(false);
        }
        catch (Exception ex)
        {
            AmethystPlugin.Logger?.LogWarning("[OutfitSaverUI] prefab cache failed: " + ex.Message);
        }
    }
}

[HarmonyPatch]
internal static class AmethystOutfitSaverUIPatch
{
    private sealed class PreviewState
    {
        internal PassiveButton Button;
        internal PoolablePlayer Preview;
        internal AmethystOutfitData Applied;
        internal bool Pending;
        internal int Retries;
        internal float StartedAt;
        internal float NextCheckAt;
        internal int Color = -1;
    }

    private static readonly List<PreviewState> _previews = new List<PreviewState>();
    private static PlayerTab _setupInstance;
    private static int _lastSelected = -1;

    private static readonly string[] _namesRu = { "Основной", "Наряд 1", "Наряд 2", "Наряд 3", "Наряд 4", "Наряд 5" };
    private static readonly string[] _namesEn = { "Main", "Outfit 1", "Outfit 2", "Outfit 3", "Outfit 4", "Outfit 5" };
    private static readonly string[] _namesZh = { "主服装", "服装一", "服装二", "服装三", "服装四", "服装五" };

    private static string[] Names => AmethystText.IsRussian ? _namesRu : (AmethystText.IsChinese ? _namesZh : _namesEn);

    private static void Log(Exception ex)
    {
        AmethystPlugin.Logger?.LogWarning("[OutfitSaverUI] " + ex.Message);
    }

    [HarmonyPatch(typeof(PlayerTab), "OnEnable")]
    [HarmonyPostfix]
    private static void PlayerTab_OnEnable_Postfix(PlayerTab __instance)
    {
        if (AmethystCompat.OtherOutfitSaver || !AmethystConfig.OutfitSaver.Value || __instance == null) return;
        try
        {
            if (_setupInstance != __instance || Stale())
            {
                Teardown();
                _setupInstance = __instance;
                _lastSelected = -1;
                SetupPresets(__instance);
                return;
            }

            SyncPresets();
            SyncAllColors();
        }
        catch (Exception ex)
        {
            Log(ex);
        }
    }

    private static bool Stale()
    {
        if (_setupInstance == null) return true;
        if (_previews.Count == 0) return true;
        for (int i = 0; i < _previews.Count; i++)
            if (_previews[i].Button != null) return false;
        return true;
    }

    private static void Teardown()
    {
        for (int i = 0; i < _previews.Count; i++)
        {
            PassiveButton b = _previews[i].Button;
            if (b == null) continue;
            try { if (b.gameObject != null) UnityEngine.Object.Destroy(b.gameObject); }
            catch (Exception ex) { Log(ex); }
        }
        _previews.Clear();
        _setupInstance = null;
        _lastSelected = -1;
    }

    private static int PreviewColor()
    {
        try
        {
            return DataManager.Player != null && DataManager.Player.Customization != null
                ? DataManager.Player.Customization.Color
                : 0;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static string ProductId(CosmeticData data)
    {
        try { return data != null ? data.ProductId : null; }
        catch (Exception) { return null; }
    }

    private static bool IsEmpty(string id, string emptyId)
    {
        return string.IsNullOrEmpty(id) || string.Equals(id, emptyId, StringComparison.Ordinal);
    }

    private static bool Matches(CosmeticData applied, string expected)
    {
        string actual = ProductId(applied);
        if (string.IsNullOrEmpty(expected)) expected = string.Empty;
        if (string.IsNullOrEmpty(actual)) actual = string.Empty;
        return string.Equals(actual, expected, StringComparison.Ordinal);
    }

    private static bool SameOutfit(AmethystOutfitData a, AmethystOutfitData b)
    {
        if (a == null || b == null) return false;
        return string.Equals(a.HatId, b.HatId, StringComparison.Ordinal)
            && string.Equals(a.PetId, b.PetId, StringComparison.Ordinal)
            && string.Equals(a.SkinId, b.SkinId, StringComparison.Ordinal)
            && string.Equals(a.VisorId, b.VisorId, StringComparison.Ordinal)
            && string.Equals(a.NamePlateId, b.NamePlateId, StringComparison.Ordinal);
    }

    private static bool HatReady(HatParent hat, string expected)
    {
        if (hat == null) return true;
        if (IsEmpty(expected, HatData.EmptyId))
            return hat.Hat == null || IsEmpty(ProductId(hat.Hat), HatData.EmptyId);
        return Matches(hat.Hat, expected) && hat.IsLoaded;
    }

    private static bool SkinReady(SkinLayer skin, string expected)
    {
        if (skin == null) return true;
        if (IsEmpty(expected, SkinData.EmptyId))
            return skin.data == null || IsEmpty(ProductId(skin.data), SkinData.EmptyId);
        return Matches(skin.data, expected) && skin.IsLoaded;
    }

    private static bool VisorReady(VisorLayer visor, string expected)
    {
        if (visor == null) return true;
        if (IsEmpty(expected, VisorData.EmptyId))
            return visor.visorData == null || IsEmpty(ProductId(visor.visorData), VisorData.EmptyId);
        return Matches(visor.visorData, expected) && visor.IsLoaded;
    }

    private static bool PetReady(CosmeticsLayer cosmetics, string expected)
    {
        PetBehaviour pet = cosmetics.CurrentPet;
        if (IsEmpty(expected, PetData.EmptyId))
            return pet == null || pet.Data == null || IsEmpty(ProductId(pet.Data), PetData.EmptyId);
        return pet != null && pet.Data != null && Matches(pet.Data, expected);
    }

    private static bool PreviewReady(PoolablePlayer preview, AmethystOutfitData data)
    {
        if (preview == null) return true;
        try
        {
            CosmeticsLayer cosmetics = preview.Cosmetics;
            if (cosmetics == null) return false;
            return HatReady(cosmetics.hat, data.HatId)
                && SkinReady(cosmetics.skin, data.SkinId)
                && VisorReady(cosmetics.visor, data.VisorId)
                && PetReady(cosmetics, data.PetId);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void SyncColor(PreviewState state, int color)
    {
        PoolablePlayer preview = state.Preview;
        if (preview == null) return;
        try
        {
            CosmeticsLayer cosmetics = preview.Cosmetics;
            if (cosmetics == null) return;
            if (cosmetics.ColorId != color) preview.SetBodyColor(color);
            cosmetics.SetSkinColor(color);
            cosmetics.SetHatColor(color);
            cosmetics.SetVisorColor(color);
            preview.SetPetColor(color);
            state.Color = color;
        }
        catch (Exception ex)
        {
            Log(ex);
        }
    }

    private static void SyncAllColors()
    {
        int color = PreviewColor();
        for (int i = 0; i < _previews.Count; i++)
        {
            PreviewState state = _previews[i];
            if (state.Preview == null) continue;
            if (state.Color != color) SyncColor(state, color);
        }
    }

    private static void ApplyPreview(PreviewState state, AmethystOutfitData data, int retries)
    {
        if (state == null || state.Preview == null || data == null) return;
        try
        {
            state.Preview.UpdateFromPlayerOutfit(data.ToPlayerOutfit(), PlayerMaterial.MaskType.None, false, true);
            state.Preview.ToggleName(false);
        }
        catch (Exception ex)
        {
            Log(ex);
            return;
        }

        state.Applied = data.Copy();
        state.Pending = true;
        state.Retries = retries;
        state.StartedAt = Time.unscaledTime;
        state.NextCheckAt = Time.unscaledTime + 0.05f;
        SyncColor(state, PreviewColor());
    }

    private static void SyncPresets()
    {
        var saver = AmethystOutfitSaver.Instance;
        if (saver == null) return;
        var presets = saver.Presets;
        if (presets == null) return;

        for (int i = 0; i < _previews.Count && i < presets.Count; i++)
        {
            PreviewState state = _previews[i];
            AmethystOutfitData data = presets[i];
            if (data == null) continue;
            if (state.Applied == null || !SameOutfit(state.Applied, data))
                ApplyPreview(state, data, 0);
        }
    }

    private static void VerifyPreview(PreviewState state, AmethystOutfitData data, int color)
    {
        float now = Time.unscaledTime;
        if (state.Pending && now >= state.NextCheckAt)
        {
            state.NextCheckAt = now + 0.1f;
            if (PreviewReady(state.Preview, data))
            {
                state.Pending = false;
                SyncColor(state, color);
                state.Color = -1;
            }
            else if (now - state.StartedAt > 3f && state.Retries < 1)
            {
                ApplyPreview(state, data, state.Retries + 1);
                return;
            }
        }

        if (state.Color != color) SyncColor(state, color);
    }

    private static void SetupPresets(PlayerTab tab)
    {
        var saver = AmethystOutfitSaver.Instance;
        if (saver == null) return;

        _previews.Clear();

        PassiveButton prefab = AmethystOutfitPrefabCachePatch.ButtonPrefab;
        if (prefab == null) return;
        if (prefab.gameObject == null) return;

        var presets = saver.Presets;
        if (presets == null) return;

        for (int i = 0; i < 6 && i < presets.Count; i++)
        {
            int idx = i;
            var data = presets[idx];

            Action onClick = () =>
            {
                if (!saver.CanInteract()) return;
                if (idx == saver.SelectedPreset) return;
                saver.ApplyPresetFromUI(idx);

                for (int b = 0; b < _previews.Count; b++)
                {
                    var button = _previews[b].Button;
                    if (button == null) continue;
                    if (b == idx) button.SetPassiveButtonHoverStateActive();
                    else button.SetPassiveButtonHoverStateInactive();
                }
                _lastSelected = idx;

                try
                {
                    if (tab.PlayerPreview != null)
                    {
                        if (PlayerControl.LocalPlayer != null) tab.PlayerPreview.UpdateFromLocalPlayer(PlayerMaterial.MaskType.None);
                        else tab.PlayerPreview.UpdateFromDataManager(PlayerMaterial.MaskType.None);
                    }
                }
                catch (Exception ex)
                {
                    Log(ex);
                }

                SyncPresets();
                SyncAllColors();
            };

            PassiveButton btn = CreatePresetButton(tab, Names[i], new Vector3(2.5f, 1.55f - i * 0.45f, 0f), out PoolablePlayer preview, onClick);

            var state = new PreviewState
            {
                Button = btn,
                Preview = preview
            };
            _previews.Add(state);

            if (preview != null) ApplyPreview(state, data, 0);
        }
    }

    private static PassiveButton CreatePresetButton(PlayerTab tab, string name, Vector3 pos, out PoolablePlayer preview, Action onClick)
    {
        preview = null;

        PassiveButton prefab = AmethystOutfitPrefabCachePatch.ButtonPrefab;
        if (prefab == null || tab == null) return null;

        try
        {
            var btn = UnityEngine.Object.Instantiate(prefab, tab.transform);
            if (btn == null) return null;

            btn.gameObject.SetActive(true);
            SetLayersBtn(btn.gameObject, "UI");
            btn.transform.localPosition = pos;
            btn.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);

            Deactivate(btn.transform.Find("Highlight/Icon"));
            Deactivate(btn.transform.Find("Inactive/Icon"));

            var hoverSprite = btn.activeSprites != null ? btn.activeSprites.GetComponent<SpriteRenderer>() : null;
            if (hoverSprite != null) hoverSprite.color = AmethystStyle.AccentHover;

            if (tab.PlayerPreview != null)
            {
                var clone = UnityEngine.Object.Instantiate(tab.PlayerPreview);
                clone.transform.SetParent(btn.transform);
                clone.transform.localPosition = new Vector3(-1.3f, 0.15f, -10f);
                clone.transform.localScale = Vector3.one * 0.45f;
                clone.ResetCosmetics();

                foreach (PetBehaviour pet in clone.GetComponentsInChildren<PetBehaviour>(true))
                    if (pet != null && pet.gameObject != null) pet.gameObject.SetActive(false);

                preview = clone;
            }

            btn.OnClick = new Button.ButtonClickedEvent();
            btn.OnClick.AddListener(onClick);

            foreach (var t in btn.GetComponentsInChildren<TextTranslatorTMP>(true))
                if (t != null) t.enabled = false;

            TextMeshPro textMesh = btn.GetComponentInChildren<TextMeshPro>();
            if (textMesh != null) textMesh.SetText(name);

            return btn;
        }
        catch (Exception ex)
        {
            Log(ex);
            return null;
        }
    }

    [HarmonyPatch(typeof(PlayerTab), "Update")]
    [HarmonyPrefix]
    private static void PlayerTab_Update_Prefix()
    {
        if (AmethystCompat.OtherOutfitSaver || !AmethystConfig.OutfitSaver.Value) return;
        try
        {
            var saver = AmethystOutfitSaver.Instance;
            if (saver == null) return;

            int sel = saver.SelectedPreset;
            if (sel != _lastSelected)
            {
                _lastSelected = sel;
                for (int i = 0; i < _previews.Count && i < 6; i++)
                {
                    var btn = _previews[i].Button;
                    if (btn == null) continue;
                    if (i == sel) btn.SetPassiveButtonHoverStateActive();
                    else btn.SetPassiveButtonHoverStateInactive();
                }
            }

            if (DataManager.Player == null || DataManager.Player.Customization == null) return;
            int color = PreviewColor();
            var presets = saver.Presets;
            if (presets == null) return;

            for (int i = 0; i < _previews.Count && i < presets.Count; i++)
            {
                PreviewState state = _previews[i];
                if (state.Preview == null) continue;
                AmethystOutfitData data = presets[i];
                if (data == null) continue;

                if (state.Applied == null || !SameOutfit(state.Applied, data))
                {
                    ApplyPreview(state, data, 0);
                    continue;
                }

                VerifyPreview(state, data, color);
            }
        }
        catch (Exception ex)
        {
            Log(ex);
        }
    }

    private static void SetLayersBtn(GameObject go, string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);
        if (layer == -1) return;
        Transform[] all = go.GetComponentsInChildren<Transform>(true);
        foreach (Transform c in all) c.gameObject.layer = layer;
    }

    private static void Deactivate(Transform t)
    {
        try
        {
            if (t != null && t.gameObject != null) t.gameObject.SetActive(false);
        }
        catch (Exception ex)
        {
            Log(ex);
        }
    }
}

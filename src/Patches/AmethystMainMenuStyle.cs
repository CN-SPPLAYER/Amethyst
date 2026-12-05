using System;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystMainMenuStyle
{
    internal static bool Enabled => AmethystConfig.MainMenuStyle != null && AmethystConfig.MainMenuStyle.Value;

    private static Color32 TierPrimary => TierColor(0f, 0.85f);
    private static Color32 TierSecondary => TierColor(0.10f, 0.80f);
    private static Color32 TierTertiary => TierColor(0.28f, 0.72f);

    private static Color32 TierColor(float darken, float alpha)
    {
        Color c = Color.Lerp(AmethystStyle.Accent, Color.black, darken);
        c.a = alpha;
        return c;
    }

    private static Color32 Hover(Color32 color)
    {
        Color c = Color.Lerp(color, Color.white, 0.18f);
        c.a = 1f;
        return c;
    }

    internal static Color32 TierPrimaryColor => TierPrimary;

    internal const float LeftPanelScale = 0.7f;
    private static Transform _scaledLeftPanel;
    private static Vector3 _leftPanelOriginalScale;
    private static SpriteRenderer _plate;
    private static bool _plateWasEnabled = true;

    private static MainMenuManager _menu;

    private static GameObject _divider;

    private static readonly PassiveButton[] ButtonOwner = new PassiveButton[8];
    private static readonly SpriteRenderer[] ButtonActive = new SpriteRenderer[8];
    private static readonly SpriteRenderer[] ButtonInactive = new SpriteRenderer[8];
    private static readonly GameObject[] ButtonActiveShine = new GameObject[8];
    private static readonly GameObject[] ButtonInactiveShine = new GameObject[8];

    internal static void Apply(MainMenuManager menu)
    {
        try
        {
            if (menu == null) return;

            bool rebind = menu != _menu;
            _menu = menu;

            if (!Enabled) { Restore(); return; }


            ScaleLeftPanel(menu, rebind);
            StyleButtons(menu, rebind);
            KeepDivider(rebind);
            DecorateRightPanel(rebind);
        }
        catch { }
    }

    internal static void ApplyLive(MainMenuManager menu)
    {
        try
        {
            if (!Enabled) { Restore(); return; }
            if (menu == null) menu = _menu;
            if (menu == null)
            {
                menu = UnityEngine.Object.FindObjectOfType<MainMenuManager>();
                _menu = menu;
            }
            if (menu == null)
            {
                return;
            }
            Apply(menu);
        }
        catch { }
    }

    private static void ScaleLeftPanel(MainMenuManager menu, bool rebind)
    {
        Transform panel = _scaledLeftPanel;

        if (rebind || panel == null)
        {
            Transform found = menu.playButton != null ? menu.playButton.transform.parent : null;
            while (found != null && found.name != "LeftPanel") found = found.parent;
            if (found == null) return;

            if (_scaledLeftPanel != found)
            {
                RestoreLeftPanelScale();
                _scaledLeftPanel = found;
                _leftPanelOriginalScale = found.localScale;
                found.localScale = Vector3.one * LeftPanelScale;
            }

            panel = _scaledLeftPanel;
        }

        if (panel == null) return;

        Vector3 scaled = Vector3.one * LeftPanelScale;
        if (panel.localScale != scaled) panel.localScale = scaled;

        HideLeftPlate(panel);
    }

    private static void HideLeftPlate(Transform panel)
    {
        try
        {
            if (panel == null) return;

            if (_plate == null || _plate.transform != panel)
            {
                RestoreLeftPlate();
                _plate = panel.GetComponent<SpriteRenderer>();
                if (_plate == null) return;
                _plateWasEnabled = _plate.enabled;
                _plate.enabled = false;
                return;
            }

            if (_plate.enabled) _plate.enabled = false;
        }
        catch (Exception)
        {
            _plate = null;
        }
    }

    private static void RestoreLeftPlate()
    {
        try
        {
            if (_plate != null) _plate.enabled = _plateWasEnabled;
        }
        catch (Exception)
        {
            _plate = null;
        }
        _plate = null;
    }

    private static void RestoreLeftPanelScale()
    {
        if (_scaledLeftPanel != null) _scaledLeftPanel.localScale = _leftPanelOriginalScale;
        _scaledLeftPanel = null;
    }

    private static GameObject FindDivider()
    {
        GameObject d = GameObject.Find("MainUI/AspectScaler/LeftPanel/Main Buttons/Divider");
        if (d == null) d = GameObject.Find("MainUI/AspectScaler/Main Buttons/Divider");
        return d;
    }

    private static void StyleButtons(MainMenuManager menu, bool rebind)
    {
        try
        {
            
            Sprite uniform = null;
            try { uniform = menu.quitButton?.activeSprites?.GetComponent<SpriteRenderer>()?.sprite; } catch { }

            if (rebind) ClearButtonCache();

            Tint(0, menu.playButton, TierPrimary, uniform);
            Tint(1, menu.inventoryButton, TierPrimary, uniform);
            Tint(2, menu.shopButton, TierPrimary, uniform);

            Tint(3, menu.newsButton, TierSecondary, uniform);
            Tint(4, menu.myAccountButton, TierSecondary, uniform);
            Tint(5, menu.settingsButton, TierSecondary, uniform);

            Tint(6, menu.creditsButton, TierTertiary, uniform);
            Tint(7, menu.quitButton, TierTertiary, uniform);
        }
        catch { }
    }

    private static void ClearButtonCache()
    {
        for (int i = 0; i < ButtonOwner.Length; i++)
        {
            ButtonOwner[i] = null;
            ButtonActive[i] = null;
            ButtonInactive[i] = null;
            ButtonActiveShine[i] = null;
            ButtonInactiveShine[i] = null;
        }
    }

    private static int Tint(int slot, PassiveButton button, Color32 color, Sprite uniform)
    {
        if (button == null) return 0;
        try
        {
            bool relink = ButtonOwner[slot] != button
                || (ButtonActive[slot] == null && button.activeSprites != null)
                || (ButtonInactive[slot] == null && button.inactiveSprites != null)
                || (ButtonActiveShine[slot] == null && button.activeSprites != null)
                || (ButtonInactiveShine[slot] == null && button.inactiveSprites != null);

            if (relink)
            {
                ButtonOwner[slot] = button;

                try { ButtonActive[slot] = button.activeSprites?.GetComponent<SpriteRenderer>(); } catch { }
                try { ButtonInactive[slot] = button.inactiveSprites?.GetComponent<SpriteRenderer>(); } catch { }
                try { ButtonActiveShine[slot] = button.activeSprites?.transform?.Find("Shine")?.gameObject; } catch { }
                try { ButtonInactiveShine[slot] = button.inactiveSprites?.transform?.Find("Shine")?.gameObject; } catch { }
            }

            GameObject shine = ButtonActiveShine[slot];
            if (shine != null && shine.activeSelf) shine.SetActive(false);
            shine = ButtonInactiveShine[slot];
            if (shine != null && shine.activeSelf) shine.SetActive(false);

            SpriteRenderer a = ButtonActive[slot];
            Color32 hover = Hover(color);
            if (a != null)
            {
                if (uniform != null && a.sprite != uniform) a.sprite = uniform;
                if (a.color != hover) a.color = hover;
            }

            SpriteRenderer i = ButtonInactive[slot];
            if (i != null)
            {
                if (uniform != null && i.sprite != uniform) i.sprite = uniform;
                if (i.color != color) i.color = color;
            }

            try { button.activeTextColor = Color.white; } catch { }
            try { button.inactiveTextColor = Color.white; } catch { }
            try { button.disabledTextColor = new Color(1f, 1f, 1f, 0.5f); } catch { }
            try { if (button.buttonText != null && button.buttonText.color != Color.white) button.buttonText.color = Color.white; } catch { }
            return 1;
        }
        catch { return 0; }
    }

    private static void KeepDivider(bool rebind)
    {
        try
        {
            if (rebind || _divider == null) _divider = FindDivider();
            if (_divider != null && !_divider.activeSelf) _divider.SetActive(true);
        }
        catch { }
    }

    private static void DecorateRightPanel(bool rebind)
    {
        try
        {
            if (AmethystMainMenuSlide.Panel == null) return;
            AmethystMainMenuSlide.EnsurePanelAppearance();
        }
        catch { }
    }

    internal static void Restore()
    {
        RestoreLeftPlate();
        RestoreLeftPanelScale();
    }
}

[HarmonyPatch(typeof(MainMenuManager), "Start")]
internal static class AmethystMainMenuStyleStartPatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        
        AmethystMainMenuStyle.Apply(__instance);
    }
}

[HarmonyPatch(typeof(MainMenuManager), "LateUpdate")]
internal static class AmethystMainMenuStyleUpdatePatch
{
    private static float _next;

    private static void Postfix(MainMenuManager __instance)
    {
        float now = Time.unscaledTime;
        if (now < _next) return;
        _next = now + 1f;
        AmethystMainMenuStyle.ApplyLive(__instance);
    }
}

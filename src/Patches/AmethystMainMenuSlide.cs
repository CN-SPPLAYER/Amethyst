using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystMainMenuSlide
{
    private enum PanelState { Hidden, Showing, Visible, Hiding }

    private static GameObject _panel;
    private static Transform _panelTransform;
    private static Vector3 _shownPos;
    private static bool _captured;
    private static PanelState _state = PanelState.Hidden;

    private static SpriteRenderer _plateRenderer;
    private static bool _aspectNeutralized;
    private static bool _shownOnce;
    private static MainMenuManager _menu;
    private static SpriteRenderer _tint;

    private const float HiddenOffsetX = 10f;
    private const float HiddenStopX = 9f;
    private const float ShowSpeed = 3f;
    private const float HideSpeed = 2f;
    private const float ArrivalTolerance = 0.03f;
    private const float PanelAlpha = 1f;

    private static readonly Color PanelPlate = new Color(1f, 0.78f, 0.9f, 1f);

    internal static GameObject Panel => _panel;

    internal static bool Captured => _captured && _panel != null;

    internal static void Capture(MainMenuManager menu)
    {
        try
        {
            if (menu == null) return;

            _menu = menu;

            Transform panel = FindRightPanel(menu);
            if (panel == null) return;

            if (_panelTransform != panel)
            {
                _panel = panel.gameObject;
                _panelTransform = panel;
                _shownPos = panel.localPosition;
                _captured = true;
                _state = PanelState.Hidden;
                _plateRenderer = null;
                _aspectNeutralized = false;
                _shownOnce = false;
            }

            if (!_captured) return;

            NeutralizeAspectPosition();
            EnsurePanelAppearance();
            AttachTint();

            if (_state == PanelState.Hidden)
                _panelTransform.localPosition = _shownPos + new Vector3(HiddenOffsetX, 0f, 0f);
        }
        catch { }
    }

    private static void AttachTint()
    {
        try
        {
            if (_tint != null && _tint.gameObject != null) return;
        }
        catch { }

        _tint = null;
        try
        {
            if (_panelTransform == null) return;

            SpriteRenderer tint = null;
            try { if (_menu != null) tint = _menu.screenTint; } catch { }
            if (tint == null)
            {
                GameObject go = GameObject.Find("MainUI/Tint");
                if (go != null) tint = go.GetComponent<SpriteRenderer>();
            }
            if (tint == null) return;

            AspectPosition ap = tint.GetComponent<AspectPosition>();
            if (ap != null)
            {
                ap.enabled = false;
                UnityEngine.Object.Destroy(ap);
            }

            Transform t = tint.transform;
            t.SetParent(_panelTransform);
            Vector3 lp = t.localPosition;
            t.localPosition = new Vector3(-0.0824f, 0.0513f, lp.z);
            t.localScale = Vector3.one;

            if (!tint.gameObject.activeSelf) tint.gameObject.SetActive(true);
            _tint = tint;
        }
        catch { }
    }

    internal static void Animate()
    {
        try
        {
            if (!_captured) return;

            Transform t = _panelTransform;
            if (t == null) return;
            if (_panel == null || !_panel.activeInHierarchy) return;

            EnsurePanelAppearance();

            bool showing = _state == PanelState.Showing || _state == PanelState.Visible;
            Vector3 pos = t.localPosition;
            Vector3 target = _shownPos + new Vector3(showing ? 0f : HiddenOffsetX, 0f, 0f);
            Vector3 next = Vector3.Lerp(pos, target, Time.deltaTime * (showing ? ShowSpeed : HideSpeed));

            if (showing)
            {
                if (pos.x > _shownPos.x + ArrivalTolerance) t.localPosition = next;
                else if (_state == PanelState.Showing) _state = PanelState.Visible;
            }
            else
            {
                if (pos.x < _shownPos.x + HiddenStopX) t.localPosition = next;
                else if (_state == PanelState.Hiding) _state = PanelState.Hidden;
            }
        }
        catch { }
    }

    internal static void EnsurePanelAppearance()
    {
        try
        {
            if (_panel == null) return;

            SpriteRenderer sr = _plateRenderer;
            if (sr == null || sr.gameObject != _panel)
            {
                sr = _panel.GetComponent<SpriteRenderer>();
                _plateRenderer = sr;
            }

            if (sr == null)
            {
                return;
            }

            if (!sr.enabled) sr.enabled = true;

            Color want = PanelPlate;
            want.a = PanelAlpha;
            if (sr.color != want) sr.color = want;
        }
        catch { }
    }

    internal static void Show()
    {
        try
        {
            if (!_captured || _panel == null) return;
            _shownOnce = true;
            if (_state == PanelState.Visible || _state == PanelState.Showing) return;
            _state = PanelState.Showing;
        }
        catch { }
    }

    internal static void Hide()
    {
        try
        {
            if (!_captured || _panel == null) return;
            if (!_shownOnce)
            {
                _state = PanelState.Hidden;
                return;
            }
            if (_state == PanelState.Hidden) return;
            _state = PanelState.Hiding;
        }
        catch { }
    }

    internal static void CloseAccountWindow()
    {
        try
        {
            AccountManager.Instance?.transform
                ?.FindChild("AccountTab/AccountWindow")?.gameObject.SetActive(false);
        }
        catch { }
    }

    internal static void Reset()
    {
        _captured = false;
        _panel = null;
        _panelTransform = null;
        _plateRenderer = null;
        _aspectNeutralized = false;
        _shownOnce = false;
        _state = PanelState.Hidden;
    }

    private static Transform FindRightPanel(MainMenuManager menu)
    {
        Transform root = null;
        Transform nested = null;

        try
        {
            GameObject go = GameObject.Find("RightPanel");
            if (go != null) root = go.transform;
        }
        catch { }

        try
        {
            if (menu != null) nested = menu.transform.Find("MainUI/AspectScaler/RightPanel");
        }
        catch { }

        if (HasSprite(root)) return root;
        if (HasSprite(nested)) return nested;
        if (root != null) return root;
        return nested;
    }

    private static bool HasSprite(Transform t)
    {
        try { return t != null && t.GetComponent<SpriteRenderer>() != null; }
        catch { return false; }
    }

    private static void NeutralizeAspectPosition()
    {
        try
        {
            if (_aspectNeutralized) return;
            if (_panelTransform == null) return;

            AspectPosition ap = _panelTransform.GetComponent<AspectPosition>();
            if (ap != null)
            {
                ap.enabled = false;
                UnityEngine.Object.Destroy(ap);
            }

            _aspectNeutralized = true;
        }
        catch { }
    }
}

[HarmonyPatch(typeof(MainMenuManager), "Awake")]
internal static class AmethystMainMenuSlideAwakePatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        AmethystMainMenuSlide.Reset();
        AmethystMainMenuSlide.Capture(__instance);
    }
}

[HarmonyPatch(typeof(MainMenuManager), "Start")]
internal static class AmethystMainMenuSlideStartPatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        AmethystMainMenuSlide.Capture(__instance);
    }
}

[HarmonyPatch(typeof(MainMenuManager), "LateUpdate")]
internal static class AmethystMainMenuSlideUpdatePatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        if (!AmethystMainMenuSlide.Captured)
            AmethystMainMenuSlide.Capture(__instance);

        AmethystMainMenuSlide.Animate();
    }
}

[HarmonyPatch(typeof(MainMenuManager), "OpenGameModeMenu")]
internal static class AmethystMainMenuSlideGameModePatch
{
    private static void Prefix() => AmethystMainMenuSlide.Show();
}

[HarmonyPatch(typeof(MainMenuManager), "OpenAccountMenu")]
internal static class AmethystMainMenuSlideAccountPatch
{
    private static void Prefix() => AmethystMainMenuSlide.Show();
}

[HarmonyPatch(typeof(MainMenuManager), "OpenCredits")]
internal static class AmethystMainMenuSlideCreditsPatch
{
    private static void Prefix() => AmethystMainMenuSlide.Show();
}

[HarmonyPatch(typeof(OptionsMenuBehaviour), "Open")]
[HarmonyPatch(typeof(AnnouncementPopUp), "Show")]
[HarmonyPriority(Priority.Last)]
internal static class AmethystCloseAccountWindowPatch
{
    private static void Prefix() => AmethystMainMenuSlide.CloseAccountWindow();
}

[HarmonyPatch(typeof(OptionsMenuBehaviour), "Open")]
internal static class AmethystMainMenuSlideSettingsPatch
{
    private static void Prefix() => AmethystMainMenuSlide.Hide();
}

[HarmonyPatch(typeof(AnnouncementPopUp), "Show")]
internal static class AmethystMainMenuSlideAnnouncementPatch
{
    private static void Prefix() => AmethystMainMenuSlide.Hide();
}

[HarmonyPatch(typeof(MainMenuManager), "TransitionToInventory")]
internal static class AmethystMainMenuSlideInventoryPatch
{
    private static void Prefix() => AmethystMainMenuSlide.Hide();
}

[HarmonyPatch(typeof(MainMenuManager), "TransitionToShop")]
internal static class AmethystMainMenuSlideShopPatch
{
    private static void Prefix() => AmethystMainMenuSlide.Hide();
}

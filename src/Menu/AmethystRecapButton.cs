using System;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst;

internal static class AmethystRecapButton
{
    private static readonly Vector3 Pos = new Vector3(-4.5f, 2.6f, -14f);
    private static readonly Vector2 BtnScale = new Vector2(1.5f, 0.5f);
    private static readonly Color LabelColor = new Color(0.96f, 0.94f, 1f, 1f);
    private const float FontSize = 2f;

    private static PassiveButton _base;
    private static PassiveButton _live;
    private static Transform _liveParent;
    private static bool _lastVisible;

    internal static bool IsActive
    {
        get { try { return _live != null && _live.gameObject != null; } catch { return false; } }
    }

    internal static void SetBase(PassiveButton src)
    {
        try
        {
            if (_base != null && _base.gameObject != null) return;
            if (src == null) return;

            var holder = new GameObject("AmethystRecapButtonHolder");
            UnityEngine.Object.DontDestroyOnLoad(holder);

            _base = UnityEngine.Object.Instantiate(src, holder.transform);
            _base.name = "AmethystRecapButtonBase";
            UnityEngine.Object.DontDestroyOnLoad(_base.gameObject);
            _base.gameObject.SetActive(false);

            var aspect = _base.GetComponent<AspectPosition>();
            if (aspect != null) UnityEngine.Object.Destroy(aspect);
            var col = _base.GetComponent<BoxCollider2D>();
            if (col != null) col.offset = Vector2.zero;
            _base.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        }
        catch { }
    }

    internal static void Tick()
    {
        try
        {
            if (!AmethystRecap.CanUse || !AmethystRecap.HasData) { DestroyLive(); return; }
            if (_base == null || _base.gameObject == null) return;

            Transform parent = CurrentParent();
            if (parent == null) { DestroyLive(); return; }

            if (_live == null || _live.gameObject == null || _liveParent != parent)
            {
                DestroyLive();
                _live = Create(parent);
                _liveParent = parent;
                _lastVisible = AmethystRecapWindow.IsOpen;
                if (_live != null && _live.gameObject != null) _live.gameObject.SetActive(true);
                AmethystRecapWindow.Refresh();
                return;
            }

            if (_lastVisible != AmethystRecapWindow.IsOpen)
            {
                _lastVisible = AmethystRecapWindow.IsOpen;
                SetLabel(_live);
            }

            Position(_live);
            AmethystRecapWindow.Refresh();
        }
        catch { }
    }

    private static void DestroyLive()
    {
        AmethystRecapWindow.Detach();
        try { if (_live != null && _live.gameObject != null) UnityEngine.Object.Destroy(_live.gameObject); } catch { }
        _live = null;
        _liveParent = null;
    }

    private static Transform CurrentParent()
    {
        try
        {
            if (LobbyBehaviour.Instance != null)
            {
                if (HudManager.Instance != null) return HudManager.Instance.transform;
                return LobbyBehaviour.Instance.transform;
            }
        }
        catch { }
        return null;
    }

    private static void Position(PassiveButton button)
    {
        float ratio = Screen.height > 0 ? (float)Screen.width / Screen.height / (16f / 9f) : 1f;
        var position = new Vector3(Pos.x * ratio, Pos.y, -1f);
        if (button.transform.localPosition != position) button.transform.localPosition = position;
    }

    private static string Label() => AmethystText.T(AmethystRecapWindow.IsOpen ? "RecapHide" : "RecapShow");

    private static void SetLabel(PassiveButton b)
    {
        try
        {
            var t = b?.transform.Find("FontPlacer/Text_TMP")?.GetComponent<TextMeshPro>();
            if (t != null) t.text = Label();
        }
        catch { }
    }

    private static PassiveButton Create(Transform parent)
    {
        PassiveButton b = null;
        try
        {
            b = UnityEngine.Object.Instantiate(_base, parent);
            b.name = "RecapToggleButton";

            var aspect = b.GetComponent<AspectPosition>();
            if (aspect != null) UnityEngine.Object.Destroy(aspect);
            Position(b);

            b.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            b.OnClick.AddListener((UnityEngine.Events.UnityAction)(() =>
            {
                try { AmethystRecapWindow.ToggleVisible(); } catch { }
                SetLabel(b);
                AmethystRecapWindow.Refresh();
            }));

            var label = b.transform.Find("FontPlacer/Text_TMP")?.GetComponent<TextMeshPro>();
            if (label == null) throw new InvalidOperationException();
            var normalSprite = b.inactiveSprites?.GetComponent<SpriteRenderer>();
            var hoverSprite = b.activeSprites?.GetComponent<SpriteRenderer>();
            var col = b.GetComponent<BoxCollider2D>();

            if (label != null)
            {
                var translator = label.GetComponent<TextTranslatorTMP>();
                if (translator != null) UnityEngine.Object.Destroy(translator);

                var container = label.transform.parent;
                if (container != null)
                {
                    var ca = container.GetComponent<AspectPosition>();
                    if (ca != null) UnityEngine.Object.Destroy(ca);
                    Vector3 cp = container.localPosition;
                    container.localPosition = new Vector3(0f, cp.y, cp.z);
                }

                var ta = label.GetComponent<AspectPosition>();
                if (ta != null) UnityEngine.Object.Destroy(ta);
                Vector3 tp = label.transform.localPosition;
                label.transform.localPosition = new Vector3(0f, tp.y, tp.z);
                label.horizontalAlignment = HorizontalAlignmentOptions.Center;

                label.text = Label();
                label.fontSize = label.fontSizeMin = label.fontSizeMax = FontSize;
                label.enableWordWrapping = false;
            }

            if (normalSprite != null && hoverSprite != null)
            {
                normalSprite.color = AmethystStyle.Current.Accent;
                hoverSprite.color = AmethystStyle.Current.Accent;
            }

            if (label != null) label.color = LabelColor;
            b.inactiveTextColor = LabelColor;
            b.activeTextColor = LabelColor;
            b.selectedTextColor = LabelColor;

            var rollover = b.GetComponent<ButtonRolloverHandler>();
            if (rollover == null) rollover = b.gameObject.AddComponent<ButtonRolloverHandler>();
            if (rollover != null)
            {
                rollover.Target = hoverSprite != null ? hoverSprite : normalSprite;
                rollover.OutColor = AmethystStyle.Current.Accent;
                rollover.OverColor = AmethystStyle.Current.Accent;
                if (rollover.TargetText != null) rollover.TargetText.color = LabelColor;
            }

            if (col != null)
            {
                col.offset = Vector2.zero;
                col.size = BtnScale;
            }

            if (normalSprite != null) normalSprite.size = BtnScale;
            if (hoverSprite != null) hoverSprite.size = BtnScale;

            AmethystRecapWindow.Attach(b.transform, label);
            SetLabel(b);

            return b;
        }
        catch
        {
            AmethystRecapWindow.Detach();
            try { if (b != null && b.gameObject != null) UnityEngine.Object.Destroy(b.gameObject); } catch { }
            return null;
        }
    }
}

[HarmonyPatch(typeof(MainMenuManager), "Start")]
internal static class AmethystRecapButtonStartPatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        AmethystRecapButton.SetBase(__instance.quitButton);
    }
}

using System;
using Amethyst.Modules;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Amethyst;

internal static class AmethystBanListPage
{
    private static GameObject _root;
    private static readonly List<GameObject> Rows = new List<GameObject>();
    private static ToggleButtonBehaviour _modeFC;
    private static ToggleButtonBehaviour _modePuid;
    private static bool _puidMode;
    private static bool _open;
    private static readonly List<Vector3> RowBase = new List<Vector3>();
    private static float _scroll;

    internal static void Open()
    {
        if (_open) return;
        _open = true;
        _scroll = 0f;

        AmethystClientOptionItem.SetHidden(true);

        if (_root == null) Build();

        _root.SetActive(true);
        Refresh();
    }

    internal static void Close()
    {
        if (!_open) return;
        _open = false;

        if (_root != null) _root.SetActive(false);

        AmethystClientOptionItem.SetHidden(false);
        AmethystClientOptionItem.RefreshAll();
    }

    private static void Build()
    {
        _root = new GameObject("AmethystBanListPage");
        _root.transform.SetParent(AmethystClientOptionsTabPatch.ContentParent.transform, false);
        _root.transform.localPosition = Vector3.zero;
        _root.transform.localScale = Vector3.one;

        MakeLabel(AmethystText.T("BanListManage"), new Vector3(0f, 1.75f, 0f));

        _modeFC = MakeButton(AmethystText.T("BanByFriendCode"), new Vector3(-1.3f, 1.27f, 0f), () =>
        {
            _puidMode = false;
            RefreshMode();
        });

        _modePuid = MakeButton(AmethystText.T("BanByPuid"), new Vector3(1.3f, 1.27f, 0f), () =>
        {
            _puidMode = true;
            RefreshMode();
        });

        MakeButton(AmethystText.T("BanAddClipboard"), new Vector3(0f, 0.79f, 0f), AddFromClipboard);
        MakeButton(AmethystText.T("BanExit"), new Vector3(0f, -1.75f, 0f), Close);
    }

    private static void Refresh()
    {
        RefreshMode();

        for (int i = 0; i < Rows.Count; i++)
        {
            if (Rows[i] != null) UnityEngine.Object.Destroy(Rows[i]);
        }

        Rows.Clear();
        RowBase.Clear();

        IReadOnlyList<AccessEntry> entries = AmethystAccess.AllBanEntries();

        if (entries == null || entries.Count == 0)
        {
            ToggleButtonBehaviour empty = Spawn("Empty", new Vector3(0f, 0.31f, 0f));
            SetText(empty, AmethystText.T("BanEmpty"));
            SetInactive(empty);
            Rows.Add(empty.gameObject);
            RowBase.Add(empty.transform.localPosition);
            return;
        }

        int shown = Mathf.Min(entries.Count, 4);

        for (int i = 0; i < shown; i++)
        {
            AccessEntry entry = entries[i];
            float y = 0.31f - 0.46f * i;

            string name = string.IsNullOrWhiteSpace(entry.Name) ? AmethystText.T("BanUnknown") : entry.Name;
            string code = string.IsNullOrWhiteSpace(entry.Code) ? "-" : entry.Code;
            string puid = string.IsNullOrWhiteSpace(entry.Puid) ? "-" : entry.Puid;

            ToggleButtonBehaviour row = Spawn("Row" + i, new Vector3(-0.1f, y, 0f));
            SetText(row, name + "   " + code + "   " + puid);

            if (row.Background != null) row.Background.enabled = false;

            Transform highlight = row.transform.Find("ButtonHighlight");
            if (highlight != null)
            {
                SpriteRenderer highlightRenderer = highlight.GetComponent<SpriteRenderer>();
                if (highlightRenderer != null) highlightRenderer.enabled = false;
            }

            if (row.Text != null)
            {
                row.Text.fontSize = 1.5f;
                row.Text.enableWordWrapping = false;
                row.Text.overflowMode = TextOverflowModes.Ellipsis;
                row.Text.alignment = TextAlignmentOptions.Left;
            }

            SetInactive(row);
            Rows.Add(row.gameObject);
            RowBase.Add(row.transform.localPosition);

            string key = !string.IsNullOrWhiteSpace(entry.Code) ? entry.Code : entry.Puid;

            ToggleButtonBehaviour remove = Spawn("Remove" + i, new Vector3(2.0f, y, 0f));
            SetText(remove, "X");
            SquareButton(remove, 0.42f);
            Bind(remove, () =>
            {
                AmethystAccess.RemoveAnyBan(key);
                Refresh();
            });
            Rows.Add(remove.gameObject);
            RowBase.Add(remove.transform.localPosition);
        }

        if (entries.Count > shown)
        {
            ToggleButtonBehaviour more = Spawn("More", new Vector3(0f, 0.31f - 0.46f * shown, 0f));
            SetText(more, "+" + (entries.Count - shown));
            SetInactive(more);
            Rows.Add(more.gameObject);
            RowBase.Add(more.transform.localPosition);
        }

        ApplyScroll();
    }

    private static void RefreshMode()
    {
        if (_modeFC != null && _modeFC.Background != null)
            _modeFC.Background.color = _puidMode ? AmethystStyle.ToggleOff : AmethystStyle.AccentOn;

        if (_modePuid != null && _modePuid.Background != null)
            _modePuid.Background.color = _puidMode ? AmethystStyle.AccentOn : AmethystStyle.ToggleOff;
    }

    private static ToggleButtonBehaviour Spawn(string name, Vector3 position)
    {
        ToggleButtonBehaviour toggle = UnityEngine.Object.Instantiate(AmethystClientOptionsTabPatch.Template, _root.transform);
        toggle.name = name;
        toggle.gameObject.SetActive(true);
        toggle.transform.localPosition = position;
        toggle.transform.localScale = Vector3.one;

        try
        {
            var translators = toggle.GetComponentsInChildren<TextTranslatorTMP>(true);
            if (translators != null)
            {
                for (int i = 0; i < translators.Length; i++)
                    if (translators[i] != null) UnityEngine.Object.Destroy(translators[i]);
            }
        }
        catch { }

        try
        {
            ButtonRolloverHandler rollover = toggle.GetComponent<ButtonRolloverHandler>();
            if (rollover != null)
            {
                rollover.OverColor = AmethystStyle.AccentHover;
                rollover.OutColor = Color.white;
            }
        }
        catch { }

        return toggle;
    }

    private static void MakeLabel(string text, Vector3 position)
    {
        ToggleButtonBehaviour toggle = Spawn("Label", position);
        SetText(toggle, text);
        SetInactive(toggle);

        if (toggle.Background != null) toggle.Background.enabled = false;
    }

    private static ToggleButtonBehaviour MakeButton(string text, Vector3 position, Action action)
    {
        ToggleButtonBehaviour toggle = Spawn("Button", position);
        SetText(toggle, text);
        Bind(toggle, action);
        return toggle;
    }

    private static void SetText(ToggleButtonBehaviour toggle, string text)
    {
        if (toggle == null) return;

        try
        {
            if (toggle.Text != null)
            {
                toggle.Text.text = text;
                toggle.Text.color = Color.white;
            }
        }
        catch { }
    }

    private static void SquareButton(ToggleButtonBehaviour toggle, float size)
    {
        if (toggle == null) return;

        Transform background = toggle.transform.Find("Background");
        if (background != null)
        {
            SpriteRenderer renderer = background.GetComponent<SpriteRenderer>();
            if (renderer != null && renderer.sprite != null)
            {
                renderer.drawMode = SpriteDrawMode.Simple;

                Vector3 ext = renderer.sprite.bounds.size;
                if (ext.x > 0.001f && ext.y > 0.001f)
                {
                    Vector3 scale = new Vector3(size / ext.x, size / ext.y, 1f);
                    background.localScale = scale;

                    Transform highlight = toggle.transform.Find("ButtonHighlight");
                    if (highlight != null)
                    {
                        SpriteRenderer highlightRenderer = highlight.GetComponent<SpriteRenderer>();
                        if (highlightRenderer != null) highlightRenderer.drawMode = SpriteDrawMode.Simple;
                        highlight.localScale = scale;
                    }
                }
            }
        }

        if (toggle.Text != null)
        {
            toggle.Text.alignment = TextAlignmentOptions.Center;
            toggle.Text.fontSize = 1.9f;

            Transform textTransform = toggle.Text.transform;
            Vector3 textPosition = textTransform.localPosition;
            textTransform.localPosition = new Vector3(0f, 0f, textPosition.z - 1f);

            RectTransform textRect = toggle.Text.rectTransform;
            if (textRect != null) textRect.sizeDelta = new Vector2(size, size);
        }
    }

    private static void SetInactive(ToggleButtonBehaviour toggle)
    {
        if (toggle == null) return;

        try
        {
            PassiveButton button = toggle.GetComponent<PassiveButton>();
            if (button != null)
            {
                button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                button.enabled = false;
            }
        }
        catch { }
    }

    private static void Bind(ToggleButtonBehaviour toggle, Action action)
    {
        if (toggle == null) return;

        try
        {
            PassiveButton button = toggle.GetComponent<PassiveButton>();
            if (button != null)
            {
                button.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
                if (action != null) button.OnClick.AddListener((Action)action);
            }
        }
        catch { }
    }

    internal static void Tick()
    {
        if (!_open) return;

        float wheel = Input.mouseScrollDelta.y;
        if (Mathf.Abs(wheel) < 0.01f) return;

        int count = AmethystAccess.BanEntries != null ? AmethystAccess.BanEntries.Count : 0;
        float max = Mathf.Max(0f, (count - 4) * 0.46f);

        _scroll = Mathf.Clamp(_scroll - wheel * 0.46f, 0f, max);
        ApplyScroll();
    }

    private static void ApplyScroll()
    {
        for (int i = 0; i < Rows.Count; i++)
        {
            GameObject row = Rows[i];
            if (row == null || i >= RowBase.Count) continue;

            Transform tr = row.transform;
            Vector3 position = tr.localPosition;
            tr.localPosition = new Vector3(position.x, RowBase[i].y + _scroll, position.z);
        }
    }

    private static void AddFromClipboard()
    {
        string raw = string.Empty;

        try { raw = GUIUtility.systemCopyBuffer ?? string.Empty; } catch { }
        raw = raw.Trim();

        if (raw.Length == 0)
        {
            AmethystToast.Push(AmethystText.T("BanListManage"), AmethystText.T("BanClipboardEmpty"), 2f, AmethystNotifyKind.Warning);
            return;
        }

        if (_puidMode) AmethystAccess.AddBan(string.Empty, string.Empty, raw);
        else AmethystAccess.AddBan(string.Empty, raw, string.Empty);

        Refresh();
        AmethystToast.Push(AmethystText.T("BanListManage"), AmethystText.T("BanAdded"), 2f, AmethystNotifyKind.Success);
    }
}

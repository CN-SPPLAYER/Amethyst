using System;
using System.Collections.Generic;
using System.Text;
using AmongUs.Data;
using TMPro;
using UnityEngine;

namespace Amethyst;

internal static class AmethystRecapWindow
{
    private const float FontSize = 1.25f;
    private const float PadX = 0.4f;
    private const float PadY = 0.5f;
    private const int PanelTextureSize = 256;
    private const int PanelRadius = 30;

    private static readonly Vector3 Offset = new Vector3(1.7f, -0.4f, -1f);
    private static readonly Vector3 PanelScale = new Vector3(1.2f, 1.2f, 1f);

    private static bool _visible;

    private static TextMeshPro _text;
    private static SpriteRenderer _back;
    private static Sprite _backSprite;

    private static string _textCache;
    private static int _versionCache = int.MinValue;
    private static int _langCache = -1;
    private static bool _streamerCache;

    private static Vector3 _backScale;
    private static Vector3 _backPos;

    internal static bool IsOpen => _visible && _text != null;

    internal static void Show() => _visible = true;

    internal static void Hide() => _visible = false;

    internal static void ToggleVisible()
    {
        if (_visible || _text != null) _visible = !_visible;
    }

    internal static bool CopyToClipboard()
    {
        try
        {
            if (!AmethystRecap.HasData) return false;

            string body = BuildBody(StreamerMode());
            string plain = StripTags(body);
            if (string.IsNullOrEmpty(plain)) return false;

            GUIUtility.systemCopyBuffer = plain;
            return true;
        }
        catch { return false; }
    }

    private static string StripTags(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var sb = new StringBuilder(value.Length);
        bool inTag = false;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (c == '<') { inTag = true; continue; }
            if (c == '>')
            {
                if (inTag) { inTag = false; continue; }
            }
            if (!inTag) sb.Append(c);
        }
        return sb.ToString();
    }

    internal static void Attach(Transform parent, TextMeshPro source)
    {
        Detach();

        TextMeshPro text = null;
        try
        {
            if (parent == null || source == null) return;

            text = UnityEngine.Object.Instantiate(source, parent);
            text.name = "AmethystRecapText";
            text.gameObject.layer = source.gameObject.layer;

            var translator = text.GetComponent<TextTranslatorTMP>();
            if (translator != null) UnityEngine.Object.Destroy(translator);
            var aspect = text.GetComponent<AspectPosition>();
            if (aspect != null) UnityEngine.Object.Destroy(aspect);

            RectTransform rect = text.rectTransform;
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0f, 1f);
                rect.sizeDelta = new Vector2(1f, 1f);
            }

            text.transform.localPosition = Offset;
            text.transform.localRotation = Quaternion.identity;
            text.transform.localScale = PanelScale;

            text.fontSize = text.fontSizeMin = text.fontSizeMax = FontSize;
            text.enableAutoSizing = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.richText = true;
            text.fontStyle = FontStyles.Bold;
            text.color = AmethystStyle.Current.Text;
            text.SetOutlineColor(Color.black);
            text.SetOutlineThickness(0.15f);
            text.text = string.Empty;
            text.gameObject.SetActive(false);

            var backObject = new GameObject("AmethystRecapBack");
            backObject.layer = text.gameObject.layer;
            backObject.transform.SetParent(text.transform, false);
            backObject.transform.localRotation = Quaternion.identity;
            backObject.transform.localPosition = new Vector3(0f, 0f, 2f);
            var back = backObject.AddComponent<SpriteRenderer>();
            back.sprite = PanelSprite();
            back.color = Color.white;
            backObject.SetActive(false);

            _text = text;
            _back = back;
            _textCache = null;
            _versionCache = int.MinValue;
            _langCache = -1;
            _backScale = Vector3.zero;
            _backPos = Vector3.zero;
        }
        catch
        {
            if (text != null && text.gameObject != null) UnityEngine.Object.Destroy(text.gameObject);

            _text = null;
            _back = null;
        }
    }

    internal static void Detach()
    {
        if (_text != null && _text.gameObject != null) UnityEngine.Object.Destroy(_text.gameObject);

        _text = null;
        _back = null;
        _textCache = null;
        _versionCache = int.MinValue;
        _langCache = -1;
    }

    internal static void Refresh()
    {
        try
        {
            if (_text == null || _text.gameObject == null) return;

            if (!_visible || !AmethystRecap.CanUse)
            {
                SetPanelActive(false);
                return;
            }

            SetPanelActive(true);

            bool streamer = StreamerMode();
            int lang = LangKey();
            int version = AmethystRecap.Version;
            if (version != _versionCache || lang != _langCache || streamer != _streamerCache || _textCache == null)
            {
                _versionCache = version;
                _langCache = lang;
                _streamerCache = streamer;

                string body = BuildBody(streamer);
                if (!string.Equals(body, _textCache, StringComparison.Ordinal))
                {
                    _textCache = body;
                    _text.text = body;
                    _text.ForceMeshUpdate();
                }
            }

            LayoutBack();
        }
        catch { SetPanelActive(false); }
    }

    private static void SetPanelActive(bool active)
    {
        try
        {
            if (_text != null && _text.gameObject != null && _text.gameObject.activeSelf != active)
                _text.gameObject.SetActive(active);
        }
        catch { }
    }

    private static void LayoutBack()
    {
        if (_back == null || _back.gameObject == null || _text == null || _text.gameObject == null) return;

        Sprite sprite = _back.sprite;
        if (sprite == null) return;

        Bounds bounds = _text.textBounds;
        Vector3 size = bounds.size;
        if (size.x <= 0f || size.y <= 0f) return;

        Vector3 spriteSize = sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

        Vector3 scale = new Vector3((size.x + PadX) / spriteSize.x, (size.y + PadY) / spriteSize.y, 1f);
        if (scale != _backScale)
        {
            _backScale = scale;
            _back.transform.localScale = scale;
        }

        Vector3 pos = new Vector3(bounds.center.x, bounds.center.y, 2f);
        if (pos != _backPos)
        {
            _backPos = pos;
            _back.transform.localPosition = pos;
        }

        if (!_back.gameObject.activeSelf) _back.gameObject.SetActive(true);
    }

    private static string BuildBody(bool streamer)
    {
        var sb = new StringBuilder(640);
        AmethystPalette palette = AmethystStyle.Current;
        string accent = Hex(palette.Accent);
        string muted = Hex(palette.Muted);

        sb.Append("<color=").Append(accent).Append('>').Append(AmethystText.T("RecapInfo")).Append("</color>");

        string faction = AmethystRecap.ResultFaction;
        if (!string.IsNullOrEmpty(faction))
        {
            sb.Append("  <color=")
                .Append(AmethystRecap.ResultCrew ? "#8CFFFF" : "#FF1919")
                .Append('>')
                .Append(faction)
                .Append("</color>");
        }

        string server = AmethystRecap.ResultServer;
        string code = AmethystRecap.ResultRoomCode;
        if (streamer && !string.IsNullOrEmpty(code)) code = new string('*', code.Length);

        if (!string.IsNullOrEmpty(server) || !string.IsNullOrEmpty(code))
        {
            sb.Append('\n');
            if (!string.IsNullOrEmpty(server))
                sb.Append("<color=").Append(muted).Append('>').Append(server).Append("</color>");
            if (!string.IsNullOrEmpty(server) && !string.IsNullOrEmpty(code)) sb.Append("  ");
            if (!string.IsNullOrEmpty(code))
                sb.Append("<color=").Append(accent).Append('>').Append(code).Append("</color>");
        }

        string reason = AmethystRecap.ResultReason;
        if (!string.IsNullOrEmpty(reason))
        {
            sb.Append('\n')
                .Append("<color=").Append(muted).Append('>')
                .Append(AmethystText.T("RecapWinReason"))
                .Append("</color> ")
                .Append(reason);
        }

        sb.Append('\n');

        List<string> rows = AmethystRecap.Rows();
        if (rows.Count == 0)
        {
            sb.Append("<color=").Append(muted).Append('>').Append(AmethystText.T("RecapNoData")).Append("</color>");
            return sb.ToString();
        }

        for (int i = 0; i < rows.Count; i++)
        {
            if (i > 0) sb.Append('\n');
            sb.Append(rows[i]);
        }

        return sb.ToString();
    }

    private static bool StreamerMode()
    {
        try
        {
            return DataManager.Settings != null
                && DataManager.Settings.Gameplay != null
                && DataManager.Settings.Gameplay.StreamerMode;
        }
        catch { return false; }
    }

    private static int LangKey()
    {
        try
        {
            if (AmethystText.IsChinese) return 2;
            if (AmethystText.IsRussian) return 1;
            return 0;
        }
        catch { return 0; }
    }

    private static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

    private static Sprite PanelSprite()
    {
        if (_backSprite != null) return _backSprite;

        AmethystPalette palette = AmethystStyle.Current;
        Color top = palette.Window;
        Color bottom = palette.Panel;
        Color edge = palette.Accent;

        var texture = new Texture2D(PanelTextureSize, PanelTextureSize, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        var pixels = new Color32[PanelTextureSize * PanelTextureSize];
        for (int y = 0; y < PanelTextureSize; y++)
        {
            Color row = Color.Lerp(bottom, top, (float)y / (PanelTextureSize - 1));
            for (int x = 0; x < PanelTextureSize; x++)
            {
                float sx = x + 0.5f;
                float sy = y + 0.5f;
                float dx = sx < PanelRadius ? PanelRadius - sx : (sx > PanelTextureSize - PanelRadius ? sx - (PanelTextureSize - PanelRadius) : 0f);
                float dy = sy < PanelRadius ? PanelRadius - sy : (sy > PanelTextureSize - PanelRadius ? sy - (PanelTextureSize - PanelRadius) : 0f);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(PanelRadius - dist + 0.5f);
                if (alpha <= 0f)
                {
                    pixels[y * PanelTextureSize + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float inner = Mathf.Clamp01((PanelRadius - dist) / 2.5f);
                Color color = Color.Lerp(row, edge, 1f - inner);
                color.a = alpha * 0.97f;
                pixels[y * PanelTextureSize + x] = color;
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        _backSprite = Sprite.Create(texture, new Rect(0f, 0f, PanelTextureSize, PanelTextureSize), new Vector2(0.5f, 0.5f), 100f);
        return _backSprite;
    }
}

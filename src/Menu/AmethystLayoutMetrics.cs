using System;
using System.Collections.Generic;
using UnityEngine;

namespace Amethyst;

internal static class AmethystLayoutMetrics
{
    private static readonly Dictionary<string, float> Cache = new Dictionary<string, float>();

    internal static float TextHeight(GUIStyle style, string text, float width)
    {
        if (style == null) return 0f;
        if (width <= 0f) return Mathf.Ceil(style.lineHeight);

        int fontId = 0;
        try
        {
            if (style.font != null) fontId = style.font.GetInstanceID();
        }
        catch (Exception)
        {
            fontId = 0;
        }

        string body = text ?? string.Empty;
        string key = style.GetHashCode().ToString() + "|" + fontId + "|" + style.fontSize + "|"
                     + (int)style.fontStyle + "|" + style.wordWrap + "|" + width.ToString("0.##") + "|" + body;

        if (Cache.TryGetValue(key, out float cached)) return cached;

        float value;
        try
        {
            value = Mathf.Ceil(style.CalcHeight(new GUIContent(body), width) + 2f);
        }
        catch (Exception)
        {
            value = Mathf.Ceil(style.lineHeight);
        }

        if (Cache.Count > 4096) Cache.Clear();
        Cache[key] = value;
        return value;
    }

    internal static float LineHeight(GUIStyle style)
        => style == null ? 0f : Mathf.Ceil(style.lineHeight);

    internal static float ExtraLineHeight(GUIStyle style)
        => style == null ? 0f : Mathf.Max(0f, Mathf.Ceil(style.lineHeight - style.fontSize));
}

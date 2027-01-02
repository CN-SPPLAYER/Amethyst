using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Amethyst;

internal static class AmethystGlassStyle
{
    private static readonly Dictionary<int, GUIStyle> FrostStyles = new();
    private static readonly Dictionary<int, Texture2D> FrostTextures = new();

    internal static bool Enabled => AmethystConfig.LiquidGlassUi != null && AmethystConfig.LiquidGlassUi.Value;
    internal static Color Ink => new Color(0.04f, 0.075f, 0.11f);

    private static GUIStyle FrostStyle(int radius)
    {
        radius = Mathf.Clamp(radius, 3, 32);
        if (FrostStyles.TryGetValue(radius, out GUIStyle style) && style != null) return style;
        Texture2D texture = FrostTexture(radius);
        style = new GUIStyle { normal = { background = texture } };
        style.border = AmethystStyle.Offset(radius, radius, radius, radius);
        FrostStyles[radius] = style;
        return style;
    }

    private static Texture2D FrostTexture(int radius)
    {
        if (FrostTextures.TryGetValue(radius, out Texture2D cached) && cached != null) return cached;
        int size = radius * 2 + 128;
        var random = new System.Random(73421 + radius * 97);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            float py = y + 0.5f;
            float dy = py < radius ? radius - py : (py > size - radius ? py - (size - radius) : 0f);
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float dx = px < radius ? radius - px : (px > size - radius ? px - (size - radius) : 0f);
                float alpha = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                int grain = random.Next(5, 24);
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(grain / 255f * alpha) * 255f);
                pixels[y * size + x] = new Color32(218, 237, 255, a);
            }
        }
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        FrostTextures[radius] = texture;
        return texture;
    }

    internal static void Frost(Rect r, int radius, float strength)
    {
        if (r.width <= 2f || r.height <= 2f) return;
        Color previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, previous.a * Mathf.Clamp01(strength));
        GUI.Box(r, GUIContent.none, FrostStyle(radius));
        GUI.color = previous;
    }

    internal static void Sheen(Rect r, int radius, float strength)
    {
        float width = r.width - radius * 2f - 2f;
        if (width <= 2f || r.height <= 4f) return;
        int rows = Mathf.Clamp(Mathf.RoundToInt(r.height * 0.14f), 4, 18);
        for (int i = 0; i < rows; i++)
        {
            float t = (float)i / rows;
            AmethystStyle.Fill(new Rect(r.x + radius + 1f, r.y + 1f + i, width, 1f), new Color(0.80f, 0.93f, 1f, strength * 0.065f * (1f - t)));
        }
        float foot = Mathf.Min(radius, r.height * 0.25f);
        AmethystStyle.Fill(new Rect(r.x + radius, r.yMax - foot, width, 1f), new Color(0.72f, 0.90f, 1f, strength * 0.035f));
    }

    internal static void Shadow(Rect r, int radius, float alpha = 0.30f)
    {
        AmethystStyle.FillRounded(new Rect(r.x, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, alpha), radius);
    }

    internal static void Border(Rect r, int radius, Color color)
    {
        AmethystStyle.StrokeRounded(new Rect(r.x + 0.5f, r.y + 0.5f, r.width - 1f, r.height - 1f), color, radius, 1);
    }

    internal static void Panel(Rect r, int radius, float alpha = 0.60f, float sheen = 0.9f, bool shadow = false)
    {
        if (r.width <= 2f || r.height <= 2f) return;
        if (shadow) Shadow(r, radius);
        AmethystStyle.FillRounded(r, new Color(Ink.r, Ink.g, Ink.b, alpha), radius);
        Frost(r, radius, 0.26f);
        Sheen(r, radius, sheen);
        Border(r, radius, new Color(0.84f, 0.94f, 1f, 0.20f));
    }

    internal static void Card(Rect r, bool hover)
    {
        if (r.width <= 2f || r.height <= 2f) return;
        Color accent = AmethystStyle.Current.Accent;
        AmethystStyle.FillRounded(r, new Color(0.025f, 0.050f, 0.085f, 0.42f), 14);
        Color baseColor = Color.Lerp(Ink, accent, hover ? 0.12f : 0.035f);
        baseColor.a = hover ? 0.56f : 0.50f;
        AmethystStyle.FillRounded(r, baseColor, 14);
        Frost(r, 14, 0.45f);
        Sheen(r, 14, hover ? 1.2f : 0.9f);
        Border(r, 14, new Color(0.82f, 0.94f, 1f, hover ? 0.32f : 0.19f));
        if (hover)
            AmethystStyle.FillRounded(new Rect(r.x + 14f, r.y + 1f, r.width - 28f, 1.5f), new Color(0.88f, 0.97f, 1f, 0.32f), 1);
    }

    internal static void Window(Rect r, int radius, bool shaderBackdrop)
    {
        if (!shaderBackdrop)
        {
            Shadow(r, radius, 0.34f);
            AmethystStyle.FillRounded(r, new Color(Ink.r, Ink.g, Ink.b, 0.86f), radius);
            Frost(r, radius, 0.50f);
        }
        else
        {
            Frost(r, radius, 0.34f);
        }
        Sheen(r, radius, 1.1f);
        Border(r, radius, new Color(0.82f, 0.94f, 1f, 0.28f));
        AmethystStyle.StrokeRounded(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), new Color(0.76f, 0.90f, 1f, 0.09f), Mathf.Max(3, radius - 1), 1);
    }

    internal static void Inset(Rect r, int radius)
    {
        AmethystStyle.FillRounded(r, new Color(0.025f, 0.055f, 0.093f, 0.32f), radius);
        Frost(r, radius, 0.26f);
        Border(r, radius, new Color(0.82f, 0.93f, 1f, 0.10f));
    }

    internal static void Highlight(Rect r, int radius, Color accent)
    {
        AmethystStyle.FillRounded(r, new Color(accent.r, accent.g, accent.b, 0.14f), radius);
        AmethystStyle.FillRounded(new Rect(r.x + 4f, r.y + 2f, r.width - 8f, 1f), new Color(0.88f, 0.95f, 1f, 0.22f), 1);
        Border(r, radius, new Color(accent.r, accent.g, accent.b, 0.42f));
    }

    internal static void Control(Rect r, int radius, Color accent, float strength, bool hover)
    {
        Color baseColor = Color.Lerp(Ink, accent, 0.16f + 0.30f * Mathf.Clamp01(strength) + (hover ? 0.10f : 0f));
        baseColor.a = 0.46f + 0.28f * Mathf.Clamp01(strength);
        AmethystStyle.FillRounded(r, baseColor, radius);
        Frost(r, radius, 0.36f);
        Sheen(r, radius, hover ? 1.1f : 0.65f);
        Border(r, radius, new Color(0.82f, 0.94f, 1f, hover ? 0.38f : 0.18f));
    }
}

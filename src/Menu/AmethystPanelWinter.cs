using System;
using UnityEngine;

namespace Amethyst;

internal static class AmethystPanelWinter
{
    private const int Count = 36;
    private struct Flake
    {
        internal float X;
        internal float Y;
        internal float Size;
        internal float Speed;
        internal float Alpha;
        internal float Sway;
        internal float Frequency;
        internal float Phase;
    }

    private static Flake[] flakes;
    private static int lastFrame = -1;
    private static Texture2D flakeTexture;
    private static Texture2D driftTexture;
    private static GUIStyle flakeStyle;
    private static GUIStyle driftStyle;
    private static bool wasEnabled = true;

    internal static bool Enabled => AmethystConfig.PanelWinterEffect != null && AmethystConfig.PanelWinterEffect.Value;

    internal static void Reset()
    {
        flakes = null;
        lastFrame = -1;
    }

    private static void Ensure()
    {
        if (flakes != null && flakeStyle != null && driftStyle != null) return;
        var random = new System.Random(48152);
        flakes = new Flake[Count];
        for (int i = 0; i < Count; i++)
        {
            int layer = i % 3;
            flakes[i] = new Flake
            {
                X = (float)random.NextDouble(),
                Y = (float)random.NextDouble(),
                Size = 2.8f + layer * 1.55f + (float)random.NextDouble() * 1.25f,
                Speed = 0.055f + layer * 0.042f + (float)random.NextDouble() * 0.03f,
                Alpha = 0.42f + layer * 0.14f + (float)random.NextDouble() * 0.12f,
                Sway = 0.008f + (float)random.NextDouble() * 0.012f,
                Frequency = 0.6f + (float)random.NextDouble() * 1.1f,
                Phase = (float)random.NextDouble() * 7f
            };
        }

        if (flakeTexture == null)
        {
            const int size = 32;
            flakeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / (size * 0.5f));
                    float soft = d * d * (3f - 2f * d);
                    float core = Mathf.Clamp01(d * 2.4f);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(soft * 0.55f + core * 0.45f) * 255f);
                    pixels[y * size + x] = new Color32(232, 246, 255, a);
                }
            }
            flakeTexture.SetPixels32(pixels);
            flakeTexture.Apply(false, true);
            flakeStyle = new GUIStyle { normal = { background = flakeTexture } };
        }

        if (driftTexture == null)
        {
            const int width = 256;
            const int height = 32;
            driftTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float h = y / (float)(height - 1);
                for (int x = 0; x < width; x++)
                {
                    float edge = Mathf.Clamp01(Mathf.Min(x, width - 1 - x) / 22f);
                    float wave = 0.38f + 0.17f * Mathf.Sin(x * 0.075f) + 0.12f * Mathf.Sin(x * 0.19f + 1.8f) + 0.06f * Mathf.Sin(x * 0.51f);
                    float body = Mathf.Clamp01((wave - h) * 6f);
                    float grains = 0.82f + 0.18f * Mathf.Sin(x * 1.37f + y * 2.11f);
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(body * edge * grains * 0.68f) * 255f);
                    pixels[y * width + x] = new Color32(224, 241, 255, a);
                }
            }
            driftTexture.SetPixels32(pixels);
            driftTexture.Apply(false, true);
            driftStyle = new GUIStyle { normal = { background = driftTexture } };
        }
    }

    private static bool InsideRounded(float x, float y, float width, float height, float radius, float margin)
    {
        float r = Mathf.Max(1f, radius - margin);
        x -= margin;
        y -= margin;
        width -= margin * 2f;
        height -= margin * 2f;
        if (x < 0f || y < 0f || x > width || y > height) return false;
        float cx = x < r ? r - x : (x > width - r ? x - (width - r) : 0f);
        float cy = y < r ? r - y : (y > height - r ? y - (height - r) : 0f);
        return cx * cx + cy * cy <= r * r;
    }

    internal static void Draw(Rect area, int radius)
    {
        if (!Enabled)
        {
            if (!wasEnabled) return;
            wasEnabled = false;
            Reset();
            return;
        }
        if (!wasEnabled)
        {
            wasEnabled = true;
            Reset();
        }
        if (Event.current?.type != EventType.Repaint || area.width <= 24f || area.height <= 24f) return;
        Ensure();

        float now = Time.unscaledTime;
        if (lastFrame != Time.frameCount)
        {
            lastFrame = Time.frameCount;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (dt > 0f)
            {
                for (int i = 0; i < flakes.Length; i++)
                {
                    Flake flake = flakes[i];
                    flake.Y += flake.Speed * dt;
                    flake.X += (Mathf.Sin(now * flake.Frequency + flake.Phase) * flake.Sway + 0.005f) * dt;
                    if (flake.Y > 1.04f)
                    {
                        flake.Y = -0.04f;
                        flake.X = UnityEngine.Random.value;
                    }
                    if (flake.X < -0.04f) flake.X = 1.04f;
                    if (flake.X > 1.04f) flake.X = -0.04f;
                    flakes[i] = flake;
                }
            }
        }

        Color previous = GUI.color;
        float fade = previous.a;
        int bands = 24;
        float bandHeight = Mathf.Min(58f, area.height * 0.14f);
        float bandWidth = area.width - radius * 2f - 4f;
        if (bandWidth > 4f)
        {
            float step = bandHeight / bands;
            for (int i = 0; i < bands; i++)
            {
                float t = i / (float)bands;
                AmethystStyle.Fill(new Rect(area.x + radius + 2f, area.y + 2f + i * step, bandWidth, step + 0.5f), new Color(0.66f, 0.84f, 1f, 0.050f * (1f - t)));
            }
        }

        float inset = radius + 2f;
        Rect drift = new(area.x + inset, area.yMax - 17f, area.width - inset * 2f, 17f);
        if (drift.width > 20f)
        {
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.Box(drift, GUIContent.none, driftStyle);
        }

        for (int i = 0; i < flakes.Length; i++)
        {
            Flake flake = flakes[i];
            float x = area.x + flake.X * area.width;
            float y = area.y + flake.Y * area.height;
            if (!InsideRounded(x - area.x, y - area.y, area.width, area.height, radius, 3f)) continue;
            float twinkle = 0.74f + 0.26f * Mathf.Sin(now * 1.7f + flake.Phase);
            GUI.color = new Color(0.92f, 0.97f, 1f, Mathf.Clamp01(flake.Alpha * twinkle) * fade);
            float s = flake.Size;
            GUI.Box(new Rect(x - s * 0.5f, y - s * 0.5f, s, s), GUIContent.none, flakeStyle);
        }
        GUI.color = previous;
    }

    internal static void Rim(Rect r, int radius)
    {
        if (!Enabled) return;
        AmethystStyle.StrokeRounded(new Rect(r.x + 0.5f, r.y + 0.5f, r.width - 1f, r.height - 1f), new Color(0.76f, 0.91f, 1f, 0.17f), radius, 1);
        if (r.width > radius * 2f + 6f)
            AmethystStyle.Fill(new Rect(r.x + radius + 2f, r.y + 1f, r.width - radius * 2f - 4f, 1f), new Color(0.88f, 0.97f, 1f, 0.25f));
    }
}

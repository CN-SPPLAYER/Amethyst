using System;
using System.Collections.Generic;
using System.IO;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Amethyst.Patches;

internal static class AmethystLoadingScreen
{
    private const float ScreenFadeSeconds = 0.1f;
    private const float RotateSeconds = 4.5f;
    private static readonly string[] Maps = { "Skeld", "MiraHQ", "Polus", "Dleks", "Airship", "Fungle" };
    private static readonly List<string> Files = new();
    private static Texture2D current, previous, shade, progressGradient, progressShine;
    private static GUIStyle layer, label, progressLayer;
    private static string map, status;
    private static float changedAt, progress;
    private static float fadeInAt = -1f, fadeOutAt = -1f, fadeOutOpacity;
    private static bool enabled;

    internal static void Open()
    {
        enabled = true;
        map = null;
        progress = 0f;
        LoadDeck();
    }

    private static void LoadDeck()
    {
        ClearImages();
        const string prefix = "Amethyst.Resources.LoadingImages.Common.";
        foreach (string resource in typeof(AmethystLoadingScreen).Assembly.GetManifestResourceNames())
            if (resource.StartsWith(prefix, StringComparison.Ordinal)) Files.Add(resource);
        for (int i = Files.Count - 1; i > 0; i--)
        {
            int j = System.Random.Shared.Next(i + 1);
            string swap = Files[i];
            Files[i] = Files[j];
            Files[j] = swap;
        }
    }

    internal static bool Update(float percent, string text)
    {
        if (!enabled) return false;
        try
        {
            int id = AmethystGameState.MapId();
            if (AmethystFreeplayDleksPatch.FreeplayDleks && AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay) id = 3;
            string selected = id >= 0 && id < Maps.Length ? Maps[id] : "";
            if (selected != map)
            {
                map = selected;
                if (progressGradient != null) Object.Destroy(progressGradient);
                progressGradient = null;
            }
            float now = Time.realtimeSinceStartup;
            if (previous != null && now - changedAt >= AmethystMainMenuArt.FadeTime)
            {
                Object.Destroy(previous);
                previous = null;
            }
            if (Files.Count > 0 && (current == null || now - changedAt >= RotateSeconds))
                NextImage();
            float target = Mathf.Clamp01(percent / 100f);
            if (target >= 1f || target - progress <= 0.001f)
                progress = Mathf.Max(progress, target);
            else
                progress = Mathf.Lerp(progress, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
            status = text;
            return current != null;
        }
        catch (Exception error)
        {
            Close();
            AmethystPlugin.Logger.LogWarning(error.Message);
            return false;
        }
    }

    private static void NextImage()
    {
        if (Files.Count == 0) return;
        string path = Files[0];
        Files.RemoveAt(0);
        Texture2D image = null;
        try
        {
            byte[] bytes = AmethystExternalResources.LoadBytes(path, path);
            if (bytes == null || bytes.Length == 0) throw new InvalidDataException("Missing image data");
            image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(image, bytes, true)) throw new InvalidDataException("Invalid image");
            image.hideFlags = HideFlags.HideAndDontSave;
            image.wrapMode = TextureWrapMode.Clamp;
            image.filterMode = FilterMode.Bilinear;
            previous = current;
            current = image;
            changedAt = Time.realtimeSinceStartup;
        }
        catch (Exception error)
        {
            if (image != null) Object.Destroy(image);
            AmethystPlugin.Logger.LogWarning($"[Loading] {Path.GetFileName(path)}: {error.Message}");
        }
    }

    private static void ClearImages()
    {
        Files.Clear();
        if (current != null) Object.Destroy(current);
        if (previous != null) Object.Destroy(previous);
        previous = current = null;
    }

    internal static void Close()
    {
        enabled = false;
        fadeInAt = fadeOutAt = -1f;
        ClearImages();
        if (shade != null) Object.Destroy(shade);
        if (progressGradient != null) Object.Destroy(progressGradient);
        if (progressShine != null) Object.Destroy(progressShine);
        shade = null;
        progressGradient = progressShine = null;
        layer = label = progressLayer = null;
    }

    internal static void FadeOut()
    {
        if (current == null || fadeInAt < 0f)
        {
            Close();
            return;
        }

        fadeOutAt = Time.realtimeSinceStartup;
        fadeOutOpacity = Opacity(fadeOutAt, fadeInAt);
    }

    private static float Opacity(float now, float startedAt) => Mathf.Clamp01((now - startedAt) / ScreenFadeSeconds);

    private static void DrawImage(Texture2D image, float opacity)
    {
        float scale = Mathf.Max((float)Screen.width / image.width, (float)Screen.height / image.height);
        float width = image.width * scale, height = image.height * scale;
        layer.normal.background = image;
        GUI.color = new Color(1, 1, 1, opacity);
        GUI.Box(new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height), GUIContent.none, layer);
    }

    private static Texture2D CreateProgressTexture(Color start, Color end, bool shine)
    {
        var texture = new Texture2D(128, 1, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int i = 0; i < texture.width; i++)
        {
            float t = i / (texture.width - 1f);
            texture.SetPixel(i, 0, shine ? new Color(1f, 1f, 1f, .68f * Mathf.Sin(t * Mathf.PI)) : Color.Lerp(start, end, t));
        }
        texture.Apply(false, true);
        return texture;
    }

    private static Color MapAccent() => map switch
    {
        "Skeld" or "Dleks" => new Color32(146, 184, 169, 255),
        "MiraHQ" => new Color32(255, 141, 101, 255),
        "Polus" => new Color32(177, 163, 232, 255),
        "Airship" => new Color32(255, 91, 92, 255),
        "Fungle" => new Color32(255, 107, 168, 255),
        _ => new Color32(194, 163, 255, 255)
    };

    private static void DrawStatus(Rect area, float now, float scale, Color accent)
    {
        var content = new GUIContent(status ?? string.Empty);
        label.normal.textColor = Color.Lerp(Color.white, accent, .35f);
        GUI.Label(area, content, label);

        float textWidth = Mathf.Min(area.width, label.CalcSize(content).x);
        float bandWidth = 38f * scale;
        float bandRight = (now % 2.2f) / 2.2f * (textWidth + bandWidth);
        Color tint = GUI.color;
        label.normal.textColor = Color.white;
        for (int segment = 0; segment < 8; segment++)
        {
            float step = bandWidth / 8f;
            float start = bandRight - bandWidth + segment * step;
            float left = Mathf.Max(0f, start);
            float right = Mathf.Min(textWidth, start + step);
            if (right <= left) continue;
            float alpha = Mathf.Sin((segment + .5f) * Mathf.PI / 8f);
            GUI.color = new Color(tint.r, tint.g, tint.b, tint.a * alpha);
            GUI.BeginGroup(new Rect(area.x + left, area.y, right - left, area.height));
            try { GUI.Label(new Rect(-left, 0f, area.width, area.height), content, label); }
            finally { GUI.EndGroup(); }
        }
        GUI.color = tint;
    }

    private static void DrawProgress(Rect track, float now, float scale, Color accent)
    {
        float inset = 4f * scale;
        AmethystStyle.FillRounded(new Rect(track.x - inset, track.y - inset, track.width + 2f * inset, track.height + 2f * inset), new Color(.035f, .045f, .095f, .78f), 8);
        Color rail = accent;
        rail.a = .24f;
        AmethystStyle.FillRounded(track, rail, 4);
        float length = track.width * progress;
        if (length <= 0f) return;

        float tip = track.x + length;
        var filled = new Rect(track.x, track.y, length, track.height);
        Color glow = accent;
        glow.a = .20f;
        AmethystStyle.FillRounded(new Rect(track.x, track.y - 2 * scale, length, track.height + 4 * scale), glow, 6);

        progressLayer ??= new GUIStyle();
        progressGradient ??= CreateProgressTexture(Color.Lerp(accent, new Color(.09f, .06f, .23f), .42f), Color.Lerp(accent, Color.white, .46f), false);
        progressShine ??= CreateProgressTexture(Color.clear, Color.clear, true);
        progressLayer.normal.background = progressGradient;
        GUI.Box(filled, GUIContent.none, progressLayer);

        float shineWidth = Mathf.Min(150 * scale, length);
        float shineEnd = (now % 1.7f) / 1.7f * (length + shineWidth);
        progressLayer.normal.background = progressShine;
        GUI.BeginGroup(filled);
        try { GUI.Box(new Rect(shineEnd - shineWidth, 0f, shineWidth, track.height), GUIContent.none, progressLayer); }
        finally { GUI.EndGroup(); }

        float tipWidth = Mathf.Min(8 * scale, length);
        AmethystStyle.FillRounded(new Rect(tip - tipWidth, track.y - scale, tipWidth, track.height + 2 * scale), new Color(.87f, .99f, 1f), 4);
    }

    internal static void DrawGui()
    {
        if (!enabled || Event.current?.type != EventType.Repaint) return;
        if (AmongUsClient.Instance == null || (fadeOutAt < 0f && !AmethystBetterLoadingPatch.Active))
        {
            Close();
            return;
        }
        if (current == null) return;
        float now = Time.realtimeSinceStartup;
        if (fadeInAt < 0f) fadeInAt = now;
        float opacity = fadeOutAt < 0f ? Opacity(now, fadeInAt) : fadeOutOpacity * (1f - Opacity(now, fadeOutAt));
        if (opacity <= 0f)
        {
            if (fadeOutAt >= 0f) Close();
            return;
        }
        int depth = GUI.depth;
        try
        {
            GUI.depth = -13000;
            GUI.matrix = Matrix4x4.identity;
            Color tint = new(1f, 1f, 1f, opacity);
            GUI.color = tint;
            layer ??= new GUIStyle();
            label ??= new GUIStyle(GUI.skin.label) { wordWrap = false };
            if (shade == null)
            {
                shade = new Texture2D(1, 128, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < 128; i++)
                {
                    float t = Mathf.Clamp01(1f - i / 62f);
                    shade.SetPixel(0, i, new Color(.025f, .018f, .075f, .96f * t * (2 - t)));
                }
                shade.Apply(false, true);
            }
            float w = Screen.width, h = Screen.height;
            Rect screen = new(0, 0, w, h);
            AmethystStyle.Fill(screen, Color.black);
            float imageTime = fadeOutAt < 0f ? now : fadeOutAt;
            float blend = previous == null ? 1f : Mathf.Clamp01((imageTime - changedAt) / AmethystMainMenuArt.FadeTime);
            if (previous != null) DrawImage(previous, opacity * (1f - blend));
            DrawImage(current, opacity * blend);
            GUI.color = tint;
            layer.normal.background = shade;
            GUI.Box(screen, GUIContent.none, layer);
            float unit = Mathf.Min(w / 1440f, h / 900f);
            float x = w * .065f, width = w - 2 * x, y = h - 78 * unit;
            Color accent = MapAccent();
            label.alignment = TextAnchor.MiddleLeft;
            label.normal.textColor = accent;
            label.fontSize = Mathf.RoundToInt(16 * unit);
            GUI.Label(new Rect(x, y - 141 * unit, width, 30 * unit), "A M E T H Y S T", label);
            label.fontSize = Mathf.RoundToInt(48 * unit);
            GUI.Label(new Rect(x, y - 112 * unit, width * .7f, 62 * unit), map switch
            {
                "Skeld" => "The Skeld", "MiraHQ" => "MIRA HQ", "Dleks" => "ehT dlekS",
                "Airship" => "The Airship", "Fungle" => "The Fungle", "" => "Among Us", _ => map
            }, label);
            label.fontSize = Mathf.RoundToInt(21 * unit);
            DrawStatus(new Rect(x, y - 48 * unit, width * .78f, 36 * unit), imageTime, unit, accent);
            label.alignment = TextAnchor.MiddleRight;
            label.fontSize = Mathf.RoundToInt(54 * unit);
            GUI.Label(new Rect(x, y - 85 * unit, width, 76 * unit), $"{Mathf.FloorToInt(progress * 100)}%", label);
            DrawProgress(new Rect(x, y, width, 5 * unit), imageTime, unit, accent);
        }
        catch (Exception error)
        {
            Close();
            AmethystPlugin.Logger.LogWarning(error.Message);
        }
        finally { GUI.depth = depth; }
    }
}

using System;
using System.Text;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystLoadingTips
{
    private const float SwapSeconds = 5f;
    private const float FadeSeconds = 0.5f;
    private const int MaxCharsPerLine = 100;

    private static readonly string[] Tips =
    {
        "AmethystTip1",
        "AmethystTip2",
        "AmethystTip3",
        "AmethystTip4",
        "AmethystTip5",
        "AmethystTip6",
        "AmethystTip7",
        "AmethystTip8",
        "AmethystTip9",
    };

    private enum Fade
    {
        None,
        Out,
        In,
    }

    private static TextMeshPro _text;
    private static string _current;
    private static float _lastShownAt = -999f;
    private static int _lastIndex = -1;
    private static Fade _fade;
    private static float _fadeStart;
    private static bool _wasVisible;
    private static Camera _cam;

    private static readonly int[] Shown = new int[Tips.Length];
    private static int Rotations;

    internal static void Tick()
    {
        try
        {
            TickInner();
        }
        catch
        {
            Hide();
        }
    }

    internal static void Hide()
    {
        _fade = Fade.None;

        try
        {
            TextMeshPro text = _text;
            if (text == null) return;
            if (text.gameObject == null)
            {
                _text = null;
                return;
            }

            text.enabled = false;
            ApplyColor(text, 1f);
        }
        catch
        {
            _text = null;
        }
    }

    private static void TickInner()
    {
        if (!Visible())
        {
            _wasVisible = false;
            Hide();
            return;
        }

        bool entered = !_wasVisible;
        _wasVisible = true;

        TextMeshPro text = Live();
        if (text == null)
        {
            text = Create();
            if (text == null) return;
            entered = true;
        }

        if (!text.enabled) text.enabled = true;

        Place(text);

        float now = Time.unscaledTime;

        if (entered && !string.IsNullOrEmpty(_current))
        {
            ApplyColor(text, 1f);
            _fade = Fade.None;
            _lastShownAt = now;
            return;
        }

        if (_fade == Fade.Out)
        {
            float t = Mathf.Clamp01((now - _fadeStart) / FadeSeconds);
            ApplyColor(text, 1f - t);
            if (t < 1f) return;

            string tip = Pick(out int index);
            if (string.IsNullOrEmpty(tip))
            {
                _lastShownAt = now;
                _fadeStart = now;
                _fade = Fade.In;
                ApplyColor(text, 0f);
                return;
            }

            Display(text, tip, index, now);
            return;
        }

        if (_fade == Fade.In)
        {
            float t = Mathf.Clamp01((now - _fadeStart) / FadeSeconds);
            ApplyColor(text, t);
            if (t >= 1f) _fade = Fade.None;
            return;
        }

        if (string.IsNullOrEmpty(_current) || now - _lastShownAt >= SwapSeconds - FadeSeconds)
        {
            if (string.IsNullOrEmpty(_current))
            {
                string first = Pick(out int firstIndex);
                if (string.IsNullOrEmpty(first))
                {
                    Hide();
                    return;
                }

                Display(text, first, firstIndex, now);
                return;
            }

            _fadeStart = now;
            _fade = Fade.Out;
        }
    }

    private static bool Visible()
    {
        if (MeetingHud.Instance != null) return false;
        if (AmethystBetterLoadingPatch.Active) return true;
        return ExileController.Instance != null;
    }

    private static TextMeshPro Create()
    {
        try
        {
            HudManager hud = HudManager.Instance;
            if (hud == null) return null;

            Transform source = hud.transform.Find("SimpleTextLabels/PingTrackerTMP");
            if (source == null) return null;

            TextMeshPro template = source.GetComponent<TextMeshPro>();
            if (template == null) return null;

            TextMeshPro clone = UnityEngine.Object.Instantiate(template);
            if (clone == null) return null;

            clone.name = "AmethystTipText";
            clone.transform.SetParent(null, true);
            UnityEngine.Object.DontDestroyOnLoad(clone.gameObject);

            TextTranslatorTMP translator = clone.GetComponent<TextTranslatorTMP>();
            if (translator != null) UnityEngine.Object.Destroy(translator);

            AspectPosition aspect = clone.GetComponent<AspectPosition>();
            if (aspect != null) UnityEngine.Object.Destroy(aspect);

            UnityEngine.MonoBehaviour[] behaviours = clone.GetComponents<UnityEngine.MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                UnityEngine.MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null) continue;
                if (behaviour is TextMeshPro) continue;
                UnityEngine.Object.Destroy(behaviour);
            }

            float size = template.fontSize;
            if (size <= 0f) size = 2f;
            clone.enableAutoSizing = false;
            clone.fontSize = size;
            clone.fontSizeMin = size;
            clone.fontSizeMax = size;
            clone.fontStyle = FontStyles.Bold;
            clone.alignment = TextAlignmentOptions.Top;
            clone.richText = true;
            clone.enableWordWrapping = false;
            clone.overflowMode = TextOverflowModes.Overflow;
            clone.outlineColor = Color.black;
            clone.outlineWidth = 0.15f;
            clone.text = string.Empty;
            clone.enabled = false;

            _text = clone;
            _current = null;
            _lastIndex = -1;
            _lastShownAt = -999f;
            _fade = Fade.None;
            _fadeStart = 0f;

            ApplyColor(clone, 1f);

            return clone;
        }
        catch
        {
            _text = null;
            return null;
        }
    }

    private static void Place(TextMeshPro text)
    {
        Camera camera = null;

        try
        {
            HudManager hud = HudManager.Instance;
            if (hud != null && hud.PlayerCam != null) camera = hud.PlayerCam.GetComponent<Camera>();
        }
        catch
        {
            camera = null;
        }

        if (camera == null) camera = Camera.main;
        if (camera == null) return;
        if (_cam == camera && text.transform.parent == camera.transform) return;

        _cam = camera;
        text.transform.SetParent(camera.transform, false);

        Vector3 target = AspectPosition.ComputeWorldPosition(
            camera,
            AspectPosition.EdgeAlignments.Top,
            new Vector3(0f, 0.3f, camera.nearClipPlane + 0.1f));

        text.transform.localPosition = camera.transform.InverseTransformPoint(target);
    }

    private static string Pick(out int index)
    {
        index = -1;
        int count = Tips.Length;
        if (count == 0) return null;

        int start = WeightedIndex();
        for (int attempt = 0; attempt < count; attempt++)
        {
            int candidate = (start + attempt) % count;
            string key = Tips[candidate];
            string tip = AmethystText.T(key);
            if (string.IsNullOrWhiteSpace(tip)) continue;
            if (string.Equals(tip, key, StringComparison.Ordinal)) continue;

            index = candidate;
            return tip;
        }

        return null;
    }

    private static int WeightedIndex()
    {
        int count = Tips.Length;
        if (count <= 1) return 0;

        float total = 0f;
        for (int i = 0; i < count; i++) total += WeightOf(i);

        if (total <= 0f)
        {
            int start = _lastIndex + 1;
            if (start < 0 || start >= count) start = 0;
            return start;
        }

        float roll = UnityEngine.Random.Range(0f, total);
        for (int i = 0; i < count; i++)
        {
            float weight = WeightOf(i);
            if (weight <= 0f) continue;
            if (roll < weight) return i;
            roll -= weight;
        }

        for (int i = count - 1; i >= 0; i--)
        {
            if (WeightOf(i) > 0f) return i;
        }

        return 0;
    }

    private static float WeightOf(int index)
    {
        if (index == _lastIndex) return 0f;
        int shown = Shown[index];
        return shown == 0 ? 1f + 0.05f * Rotations : Mathf.Pow(0.7f, shown);
    }

    private static void Display(TextMeshPro text, string tip, int index, float now)
    {
        _current = tip;
        text.text = Wrap(tip);

        if (index >= 0 && index < Shown.Length)
        {
            Shown[index]++;
            Rotations++;
            _lastIndex = index;
        }

        _lastShownAt = now;
        _fadeStart = now;
        _fade = Fade.In;
        ApplyColor(text, 0f);
    }

    private static string Wrap(string tip)
    {
        if (string.IsNullOrEmpty(tip)) return tip;

        var wrapped = new StringBuilder(tip.Length + tip.Length / MaxCharsPerLine + 1);
        int built = 0;
        for (int i = 0; i < tip.Length; i++)
        {
            char c = tip[i];
            bool pair = char.IsHighSurrogate(c) && i + 1 < tip.Length && char.IsLowSurrogate(tip[i + 1]);

            if (built >= MaxCharsPerLine)
            {
                wrapped.Append('\n');
                built = 0;
            }

            wrapped.Append(c);
            if (pair)
            {
                i++;
                wrapped.Append(tip[i]);
            }

            built++;
        }

        return wrapped.ToString();
    }

    private static void ApplyColor(TextMeshPro text, float alpha)
    {
        Color accent = AmethystStyle.Accent;
        text.color = new Color(accent.r, accent.g, accent.b, Mathf.Clamp01(alpha));
    }

    private static TextMeshPro Live()
    {
        try
        {
            TextMeshPro text = _text;
            if (text == null) return null;
            if (text.gameObject == null)
            {
                _text = null;
                return null;
            }

            return text;
        }
        catch
        {
            _text = null;
            return null;
        }
    }
}

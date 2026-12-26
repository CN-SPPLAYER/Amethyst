using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace Amethyst;

public enum AmethystNotifyKind { Info, Success, Warning, Danger }

public sealed class AmethystToast : MonoBehaviour
{
    private sealed class Entry
    {
        internal string Title;
        internal string Detail;
        internal float CreatedAt;
        internal float Duration;
        internal AmethystNotifyKind Kind;
        internal int Count;
    }

    private const int MaxEntries = 4;
    private const float Top = 56f;
    private const float Gap = 8f;
    private const float MinWidth = 220f;
    private const float MaxWidth = 560f;
    private const float SlideInOffset = 14f;
    private const float SlideInSeconds = 0.18f;
    private const float FadeOutSeconds = 0.24f;

    private static readonly List<Entry> Entries = new List<Entry>(MaxEntries);

    private GUIStyle _title;
    private GUIStyle _detail;
    private GUIStyle _badge;
    private GUIStyle _compact;

    internal static void Push(string text, float life = 3.0f)
    {
        Push(text, null, life, AmethystNotifyKind.Info);
    }

    internal static void Push(string title, string detail, float life, AmethystNotifyKind kind)
    {
        if (!AmethystConfig.Toasts.Value) return;

        string t = Clean(title, 120);
        string d = Clean(detail, 160);
        if (string.IsNullOrEmpty(t) && string.IsNullOrEmpty(d)) return;

        while (Entries.Count >= MaxEntries) Entries.RemoveAt(0);

        float now = Time.unscaledTime;
        for (int i = 0; i < Entries.Count; i++)
        {
            Entry ex = Entries[i];
            if (ex == null || ex.Title != t || ex.Detail != d) continue;
            if (now - ex.CreatedAt > ex.Duration) continue;
            ex.CreatedAt = now;
            ex.Duration = Mathf.Clamp(life, 1.25f, 15f);
            ex.Count++;
            return;
        }

        Entries.Add(new Entry
        {
            Title = t,
            Detail = d,
            CreatedAt = now,
            Duration = Mathf.Clamp(life, 1.25f, 15f),
            Kind = kind,
            Count = 1,
        });
    }

    public void Update()
    {
    int __p = AmethystPerfProbe.Begin(Section.S_Toast);
    try { UpdateInner(); }
    finally { AmethystPerfProbe.End(__p, Section.S_Toast); }
    }

    public void UpdateInner()
    {
            float now = Time.unscaledTime;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                if (Entries[i] == null || now - Entries[i].CreatedAt > Entries[i].Duration)
                    Entries.RemoveAt(i);
            }
    
    }

    [HideFromIl2Cpp]
    internal void DrawGui()
    {
        if (Entries.Count == 0) return;   
        int __p = AmethystPerfProbe.Begin(Section.S_Toast);
        try { DrawGuiInner(); }
        finally { AmethystPerfProbe.End(__p, Section.S_Toast); }
    }

    private void DrawGuiInner()
    {
        EnsureStyles();
        if (_title == null) return;   

        int prevDepth = GUI.depth;
        Color prevColor = GUI.color;
        Color prevContent = GUI.contentColor;
        GUI.depth = -12000;
        float now = Time.unscaledTime;
        float maxAllowed = Mathf.Min(MaxWidth, Screen.width - 48f);
        float y = Top;

        try
        {
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                Entry e = Entries[i];
                if (e == null) continue;

                float age = now - e.CreatedAt;
                float alpha = FadeAlpha(age, e.Duration);
                bool compact = i < Entries.Count - 1;

                float cardWidth = MeasureWidth(e, compact, maxAllowed);
                float height = MeasureHeight(e, compact, cardWidth);

                float slideT = EaseOutCubic(age / SlideInSeconds);
                float slideY = -(1f - slideT) * SlideInOffset;
                float dx = (Screen.width - cardWidth) * 0.5f;
                float dy = y + slideY;

                if (compact) DrawCompact(new Rect(dx, dy, cardWidth, height), e, alpha);
                else DrawCard(new Rect(dx, dy, cardWidth, height), e, alpha, now);
                y += height + Gap;
            }
        }
        finally
        {
            GUI.color = prevColor;
            GUI.contentColor = prevContent;
            GUI.depth = prevDepth;
        }
    }

    [HideFromIl2Cpp]
    private float MeasureWidth(Entry e, bool compact, float maxAllowed)
    {
        if (compact)
        {
            string text = e.Count > 1 ? e.Title + " ×" + e.Count : e.Title;
            float raw = _compact.CalcSize(new GUIContent(text)).x + 34f;
            return Mathf.Clamp(raw, 160f, maxAllowed);
        }

        float badgeSpace = e.Count > 1 ? 36f : 0f;
        float titleW = _title.CalcSize(new GUIContent(e.Title)).x + badgeSpace;
        float detailW = string.IsNullOrEmpty(e.Detail) ? 0f : _detail.CalcSize(new GUIContent(e.Detail)).x;
        float contentW = Mathf.Max(Mathf.Min(titleW, maxAllowed - 36f), Mathf.Min(detailW, maxAllowed - 36f));
        return Mathf.Clamp(contentW + 36f, MinWidth, maxAllowed);
    }

    [HideFromIl2Cpp]
    private float MeasureHeight(Entry e, bool compact, float cardWidth)
    {
        if (compact)
        {
            string text = e.Count > 1 ? e.Title + " ×" + e.Count : e.Title;
            float innerCompactW = Mathf.Max(16f, cardWidth - 34f);
            float ch = _compact.CalcHeight(new GUIContent(text), innerCompactW);
            return Mathf.Max(28f, ch + 12f);
        }

        float innerW = Mathf.Max(16f, cardWidth - 36f);
        float badgeSpace = e.Count > 1 ? 36f : 0f;
        float titleH = Mathf.Max(20f, _title.CalcHeight(new GUIContent(e.Title), Mathf.Max(16f, innerW - badgeSpace)));
        float detailH = string.IsNullOrEmpty(e.Detail)
            ? 0f
            : _detail.CalcHeight(new GUIContent(e.Detail), innerW);
        return detailH > 0f ? 11f + titleH + 4f + detailH + 12f : 10f + titleH + 11f;
    }

    [HideFromIl2Cpp]
    private void DrawCard(Rect rect, Entry e, float alpha, float now)
    {
        AmethystPalette p = AmethystStyle.Current;
        const int r = 6;

        Color tone = KindColor(e.Kind, p);
        Color card = new Color(0.07f, 0.07f, 0.08f, 0.93f * alpha);
        AmethystStyle.FillRounded(rect, card, r);
        AmethystStyle.StrokeRounded(rect, A(Color.white, 0.12f * alpha), r, 1);
        AmethystStyle.Fill(new Rect(rect.x + 1f, rect.y + 8f, 2f, Mathf.Max(4f, rect.height - 16f)), A(tone, 0.9f * alpha));

        bool hasDetail = !string.IsNullOrEmpty(e.Detail);
        float textX = rect.x + 16f;
        float innerW = Mathf.Max(16f, rect.xMax - 16f - textX);
        float badgeW = e.Count > 1 ? 30f : 0f;
        float titleW = e.Count > 1 ? Mathf.Max(16f, innerW - badgeW - 6f) : innerW;
        float titleH = Mathf.Max(20f, _title.CalcHeight(new GUIContent(e.Title), titleW));

        GUI.color = Color.white;
        GUI.contentColor = Color.white;

        _title.normal.textColor = new Color(0.95f, 0.96f, 0.98f, alpha);
        GUI.Label(new Rect(textX, rect.y + 10f, titleW, titleH), e.Title, _title);

        if (e.Count > 1)
        {
            Rect badge = new Rect(rect.xMax - 16f - badgeW, rect.y + 11f, badgeW, 17f);
            AmethystStyle.FillRounded(badge, A(Color.white, 0.08f * alpha), 4);
            _badge.normal.textColor = A(tone, 0.95f * alpha);
            GUI.Label(badge, "×" + e.Count, _badge);
        }

        if (hasDetail)
        {
            float detailY = rect.y + 11f + titleH + 4f;
            float detailH = Mathf.Max(0f, rect.yMax - 10f - detailY);
            _detail.normal.textColor = new Color(0.76f, 0.78f, 0.84f, alpha);
            GUI.Label(new Rect(textX, detailY, innerW, detailH), e.Detail, _detail);
        }
    }

    [HideFromIl2Cpp]
    private void DrawCompact(Rect rect, Entry e, float alpha)
    {
        AmethystPalette p = AmethystStyle.Current;
        Color tone = KindColor(e.Kind, p);

        Color card = new Color(0.07f, 0.07f, 0.08f, 0.88f * alpha);
        AmethystStyle.FillRounded(rect, card, 6);
        AmethystStyle.StrokeRounded(rect, A(Color.white, 0.09f * alpha), 6, 1);
        AmethystStyle.Fill(new Rect(rect.x + 1f, rect.y + 6f, 2f, Mathf.Max(4f, rect.height - 12f)), A(tone, 0.85f * alpha));

        GUI.color = Color.white;
        GUI.contentColor = Color.white;

        string text = e.Count > 1 ? e.Title + " ×" + e.Count : e.Title;
        _compact.normal.textColor = new Color(0.86f, 0.88f, 0.92f, alpha);
        GUI.Label(new Rect(rect.x + 14f, rect.y, rect.width - 28f, rect.height), text, _compact);
    }

    private static Color KindColor(AmethystNotifyKind kind, AmethystPalette p)
    {
        return kind switch
        {
            AmethystNotifyKind.Success => new Color(0.22f, 0.82f, 0.38f),
            AmethystNotifyKind.Danger => new Color(0.95f, 0.30f, 0.30f),
            AmethystNotifyKind.Warning => new Color(0.98f, 0.75f, 0.16f),
            _ => p.Accent,
        };
    }

    private static string StripTags(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0) return s;
        try
        {
            var sb = new System.Text.StringBuilder(s.Length);
            int at = 0;
            while (at < s.Length)
            {
                int open = s.IndexOf('<', at);
                if (open < 0) { sb.Append(s, at, s.Length - at); break; }
                if (open > at) sb.Append(s, at, open - at);
                int close = s.IndexOf('>', open);
                if (close < 0) break;
                at = close + 1;
            }
            return sb.ToString();
        }
        catch { return s; }
    }

    private void EnsureStyles()
    {
        if (_title != null && _detail != null && _badge != null && _compact != null) return;

        try
        {
            GUIStyle baseLabel = null;
            try { if (GUI.skin != null) baseLabel = GUI.skin.label; } catch { }
            if (baseLabel == null) baseLabel = new GUIStyle();

            _title = new GUIStyle(baseLabel)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                richText = true,
                wordWrap = true,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleLeft,
            };
            AmethystFont.ApplyTo(_title);

            _detail = new GUIStyle(baseLabel)
            {
                fontSize = 12,
                richText = true,
                wordWrap = true,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.UpperLeft,
            };
            AmethystFont.ApplyTo(_detail);

            _badge = new GUIStyle(baseLabel)
            {
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleCenter,
            };
            AmethystFont.ApplyTo(_badge);

            _compact = new GUIStyle(baseLabel)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                richText = true,
                wordWrap = true,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleLeft,
            };
            AmethystFont.ApplyTo(_compact);
        }
        catch
        {
            _title = null;
            _detail = null;
            _badge = null;
            _compact = null;
        }
    }

    private static float FadeAlpha(float age, float duration)
    {
        float fadeIn = Mathf.Clamp01(age / 0.14f);
        float fadeOut = Mathf.Clamp01((duration - age) / FadeOutSeconds);
        return Mathf.SmoothStep(0f, 1f, Mathf.Min(fadeIn, fadeOut));
    }

    private static float EaseOutCubic(float t)
    {
        t = Mathf.Clamp01(t);
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

    private static string Clean(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        string s = value.Replace("\r", " ").Replace("\n", " ").Trim();

        s = StripTags(s);
        if (string.IsNullOrEmpty(s)) return string.Empty;

        return s;
    }
}

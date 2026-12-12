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
    private const float Width = 388f;
    private const float Top = 78f;
    private const float Gap = 10f;
    private const float SlideInDistance = 56f;
    private const float SlideInSeconds = 0.30f;

    private static readonly List<Entry> Entries = new List<Entry>(MaxEntries);

    private GUIStyle _title;
    private GUIStyle _detail;
    private GUIStyle _tag;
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
        float width = Mathf.Min(Width, Screen.width - 24f);
        float x = (Screen.width - width) * 0.5f;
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

                float height;
                if (compact)
                {
                    height = 32f;
                }
                else
                {
                    float textWidth = Mathf.Max(16f, width - 24f - 58f);
                    float titleNeeded = AmethystLayoutMetrics.TextHeight(_title, e.Title, textWidth);
                    float detailNeeded = string.IsNullOrEmpty(e.Detail)
                        ? 0f
                        : AmethystLayoutMetrics.TextHeight(_detail, e.Detail, textWidth);
                    height = detailNeeded > 0f
                        ? Mathf.Max(98f, 22f + titleNeeded + 6f + detailNeeded + 12f)
                        : Mathf.Max(68f, 24f + titleNeeded + 16f);
                }

                float slideT = EaseOutCubic(age / SlideInSeconds);
                float slideY = y - (1f - slideT) * SlideInDistance;
                float scale = Mathf.Lerp(0.96f, 1f, slideT);
                float sw = width * scale;
                float sh = height * scale;
                float dx = x + (width - sw) * 0.5f;
                float dy = slideY + (height - sh) * 0.5f;

                if (compact) DrawCompact(new Rect(dx, dy, sw, sh), e, alpha, now);
                else DrawCard(new Rect(dx, dy, sw, sh), e, alpha, now);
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
    private void DrawCard(Rect rect, Entry e, float alpha, float now)
    {
        AmethystPalette p = AmethystStyle.Current;
        const int r = 12;

        Color bar = KindColor(e.Kind, p);

        if (e.Kind == AmethystNotifyKind.Danger || e.Kind == AmethystNotifyKind.Warning)
        {
            AmethystStyle.Halo(
                new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f),
                A(bar, 0.09f * alpha), r + 2, 18);
        }

        Color card = Color.Lerp(p.Panel, Color.black, 0.12f);
        card.a = 0.97f * alpha;
        AmethystStyle.FillRounded(rect, card, r);
        AmethystStyle.StrokeRounded(rect, A(bar, 0.34f * alpha), r, 1);

        AmethystStyle.FillRounded(
            new Rect(rect.x + 1f, rect.y + 14f, 3f, Mathf.Max(4f, rect.height - 28f)),
            A(bar, 0.95f * alpha), 2);

        DrawBrackets(rect, A(bar, 0.50f * alpha));

        bool hasDetail = !string.IsNullOrEmpty(e.Detail);
        float textX = rect.x + 58f;
        float textW = Mathf.Max(16f, rect.xMax - 24f - textX);
        float titleW = e.Count > 1 ? Mathf.Max(16f, textW - 42f) : textW;
        float titleH = Mathf.Max(24f, AmethystLayoutMetrics.TextHeight(_title, e.Title, titleW));
        float detailY = 22f + titleH + 6f;

        if (hasDetail)
            AmethystStyle.Fill(new Rect(rect.x + 58f, detailY - 4f, rect.width - 76f, 1f), A(bar, 0.12f * alpha));

        Rect iconRect = new Rect(rect.x + 16f, rect.y + 20f, 30f, 30f);
        AmethystStyle.FillRounded(iconRect, A(bar, 0.14f * alpha), 9);
        AmethystStyle.StrokeRounded(iconRect, A(bar, 0.30f * alpha), 9, 1);
        AmethystIcons.Draw(IconFor(e.Kind), new Rect(iconRect.x + 7f, iconRect.y + 7f, 16f, 16f), A(bar, alpha));

        GUI.color = Color.white;
        GUI.contentColor = Color.white;

        _tag.normal.textColor = A(bar, 0.88f * alpha);
        GUI.Label(new Rect(textX, rect.y + 8f, textW - 34f, 14f), "AMETHYST", _tag);

        if (e.Count > 1)
        {
            Rect badge = new Rect(rect.xMax - 46f, rect.y + 9f, 32f, 16f);
            AmethystStyle.FillRounded(badge, A(bar, 0.16f * alpha), 8);
            _badge.normal.textColor = A(bar, alpha);
            GUI.Label(badge, "×" + e.Count, _badge);
        }

        _title.normal.textColor = new Color(1f, 1f, 1f, alpha);
        GUI.Label(new Rect(textX, rect.y + 22f, titleW, titleH), e.Title, _title);

        if (hasDetail)
        {
            float detailH = Mathf.Max(0f, rect.height - detailY - 12f);
            _detail.normal.textColor = A(Color.Lerp(p.Muted, Color.white, 0.76f), alpha);
            GUI.Label(new Rect(textX, rect.y + detailY, textW, detailH), e.Detail, _detail);
        }

        float trackX = rect.x + 18f;
        float trackY = rect.yMax - 7f;
        float trackW = rect.width - 36f;
        AmethystStyle.FillRounded(new Rect(trackX, trackY, trackW, 2f), A(Color.white, 0.10f * alpha), 1);
        float fillW = trackW * (1f - Mathf.Clamp01((now - e.CreatedAt) / e.Duration));
        if (fillW > 1f)
            AmethystStyle.FillRounded(new Rect(trackX, trackY, fillW, 2f), A(bar, 0.95f * alpha), 1);
    }

    [HideFromIl2Cpp]
    private void DrawCompact(Rect rect, Entry e, float alpha, float now)
    {
        AmethystPalette p = AmethystStyle.Current;
        Color bar = KindColor(e.Kind, p);

        Color card = Color.Lerp(p.Panel, Color.black, 0.10f);
        card.a = 0.94f * alpha;
        AmethystStyle.FillRounded(rect, card, 9);
        AmethystStyle.StrokeRounded(rect, A(bar, 0.24f * alpha), 9, 1);

        AmethystStyle.FillRounded(
            new Rect(rect.x + 1f, rect.y + 8f, 2.5f, Mathf.Max(3f, rect.height - 16f)),
            A(bar, 0.85f * alpha), 1);

        AmethystIcons.Draw(IconFor(e.Kind), new Rect(rect.x + 12f, rect.y + 9f, 14f, 14f), A(bar, 0.90f * alpha));

        GUI.color = Color.white;
        GUI.contentColor = Color.white;

        string text = e.Count > 1 ? e.Title + " ×" + e.Count : e.Title;
        _compact.normal.textColor = A(Color.Lerp(p.Muted, Color.white, 0.82f), alpha);
        GUI.Label(new Rect(rect.x + 32f, rect.y, rect.width - 42f, rect.height), text, _compact);

        float trackX = rect.x + 12f;
        float trackY = rect.yMax - 4f;
        float trackW = rect.width - 24f;
        AmethystStyle.FillRounded(new Rect(trackX, trackY, trackW, 1f), A(Color.white, 0.08f * alpha), 1);
        float fillW = trackW * (1f - Mathf.Clamp01((now - e.CreatedAt) / e.Duration));
        if (fillW > 1f)
            AmethystStyle.FillRounded(new Rect(trackX, trackY, fillW, 1f), A(bar, 0.85f * alpha), 1);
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

    private static AmethystIcon IconFor(AmethystNotifyKind kind)
    {
        return kind switch
        {
            AmethystNotifyKind.Danger => AmethystIcon.Shield,
            AmethystNotifyKind.Warning => AmethystIcon.Shield,
            AmethystNotifyKind.Success => AmethystIcon.Star,
            _ => AmethystIcon.Bell,
        };
    }

    private static void DrawBrackets(Rect rect, Color color)
    {
        const float length = 9f;
        const float offset = 3f;

        AmethystStyle.Fill(new Rect(rect.x + offset, rect.y + offset, length, 1f), color);
        AmethystStyle.Fill(new Rect(rect.x + offset, rect.y + offset, 1f, length), color);
        AmethystStyle.Fill(new Rect(rect.xMax - offset - length, rect.y + offset, length, 1f), color);
        AmethystStyle.Fill(new Rect(rect.xMax - offset - 1f, rect.y + offset, 1f, length), color);
        AmethystStyle.Fill(new Rect(rect.x + offset, rect.yMax - offset - 1f, length, 1f), color);
        AmethystStyle.Fill(new Rect(rect.x + offset, rect.yMax - offset - length, 1f, length), color);
        AmethystStyle.Fill(new Rect(rect.xMax - offset - length, rect.yMax - offset - 1f, length, 1f), color);
        AmethystStyle.Fill(new Rect(rect.xMax - offset - 1f, rect.yMax - offset - length, 1f, length), color);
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
        if (_title != null && _detail != null && _tag != null && _badge != null && _compact != null) return;

        try
        {
            GUIStyle baseLabel = null;
            try { if (GUI.skin != null) baseLabel = GUI.skin.label; } catch { }
            if (baseLabel == null) baseLabel = new GUIStyle();

            _title = new GUIStyle(baseLabel)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                richText = true,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft,
            };
            AmethystFont.ApplyTo(_title);

            _detail = new GUIStyle(baseLabel)
            {
                fontSize = 13,
                richText = true,
                wordWrap = true,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.UpperLeft,
            };
            AmethystFont.ApplyTo(_detail);

            _tag = new GUIStyle(baseLabel)
            {
                fontSize = 9,
                fontStyle = FontStyle.Bold,
                richText = false,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft,
            };
            AmethystFont.ApplyTo(_tag);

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
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                richText = true,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft,
            };
            AmethystFont.ApplyTo(_compact);
        }
        catch
        {
            _title = null;
            _detail = null;
            _tag = null;
            _badge = null;
            _compact = null;
        }
    }

    private static float FadeAlpha(float age, float duration)
    {
        float fadeIn = Mathf.Clamp01(age / 0.22f);
        float fadeOut = Mathf.Clamp01((duration - age) / 0.45f);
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

        if (s.Length <= max) return s;
        int cut = Math.Max(0, max - 1);
        if (cut > 0 && char.IsHighSurrogate(s[cut - 1])) cut--; 
        return s.Substring(0, cut) + "…";
    }
}

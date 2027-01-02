using System.Collections.Generic;
using System.Text;
using AmongUs.Data;
using UnityEngine;

namespace Amethyst;

internal static class AmethystRecapWindow
{
    private static Transform parent;
    private static bool visible;
    private static int version = -1;
    private static string language;
    private static List<(bool Winner, int ColorId, string[] Cells)> rows;
    private static readonly float[] Columns = { 42, 240, 393, 645, 770, 888, 1120 };
    private static GUIStyle label;
    private static float openedAt;
    private static readonly Color Muted = new(.68f, .69f, .79f);
    internal static bool IsOpen => visible && parent != null;
    private static void Show() { visible = true; openedAt = Time.unscaledTime; }
    internal static void Hide() => visible = false;
    internal static void ToggleVisible() { if (visible) Hide(); else Show(); }
    internal static void Attach(Transform owner) { parent = owner; openedAt = Time.unscaledTime; }
    internal static void Detach() { parent = null; rows = null; }

    private static string Room()
    {
        string code = AmethystRecap.ResultRoomCode ?? string.Empty;
        if (DataManager.Settings?.Gameplay?.StreamerMode != false) code = new string('*', code.Length);
        return (AmethystRecap.ResultServer + "   " + code).Trim();
    }

    private static void Refresh()
    {
        string title = AmethystText.T("RecapInfo");
        if (rows != null && version == AmethystRecap.Version && language == title) return;
        rows = AmethystRecap.Rows();
        version = AmethystRecap.Version;
        language = title;
    }

    internal static bool CopyToClipboard()
    {
        if (!AmethystRecap.CanUse || !AmethystRecap.HasData) return false;
        Refresh();
        var body = new StringBuilder(language).Append("  ").AppendLine(AmethystRecap.ResultFaction).AppendLine(Room());
        if (!string.IsNullOrEmpty(AmethystRecap.ResultReason))
            body.Append(AmethystText.T("RecapWinReason")).Append(": ").AppendLine(AmethystRecap.ResultReason);
        foreach (var row in rows)
            body.Append(row.Winner ? "\u2605 " : "").AppendLine(string.Join("\t", row.Cells));
        GUIUtility.systemCopyBuffer = AmethystRecap.StripTags(body.ToString()).TrimEnd();
        return true;
    }

    private static void Text(Rect rect, string text, int size, Color color, bool bold = false, bool right = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        label.normal.textColor = color;
        label.fontSize = size;
        var content = new GUIContent(text);
        float width = label.CalcSize(content).x;
        if (width > rect.width) label.fontSize = Mathf.Max(12, Mathf.FloorToInt(size * rect.width / width));
        GUI.Label(rect, content, label);
    }

    internal static void DrawGui()
    {
        if (!IsOpen || Event.current?.type != EventType.Repaint || !parent.gameObject.activeInHierarchy || !AmethystRecap.CanUse || AmethystMenu.Opened) return;
        Refresh();
        if (rows.Count == 0) return;
        if (label == null)
        {
            label = new GUIStyle { richText = true, wordWrap = false, clipping = TextClipping.Clip };
            AmethystFont.ApplyTo(label);
        }
        const float firstRow = 76f;
        const float rowStep = 27f;
        const float rowHeight = rowStep - 1f;
        float height = firstRow + rows.Count * rowStep + 10f;
        float scale = Mathf.Min(Screen.width * .88f / 1140, Screen.height * .60f / (firstRow + Mathf.Max(15, rows.Count) * rowStep + 10f));
        if (scale <= 0) return;
        float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / .16f);
        float ease = 1 - (1 - t) * (1 - t);
        GUI.color = new Color(1, 1, 1, ease);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1140 * scale) / 2, (Screen.height - height * scale) / 2 + 10 * (1 - ease), 0), Quaternion.identity, new Vector3(scale, scale, 1));
        var panel = new Rect(0, 0, 1140, height);
        Color accent = Color.Lerp(AmethystStyle.Accent, Color.white, .35f);
        Color team = AmethystRecap.ResultCrew ? new Color(.48f, .93f, .84f) : new Color(1, .51f, .58f);
        AmethystStyle.FillRounded(new Rect(0, 7, 1140, height), new Color(0, 0, 0, .32f), 22);
        AmethystStyle.FillRounded(panel, new Color(.052f, .055f, .099f, .98f), 22);
        AmethystStyle.StrokeRounded(panel, new Color(accent.r, accent.g, accent.b, .32f), 22, 1);
        AmethystStyle.FillRounded(new Rect(22, 14, 4, 22), accent, 2);
        Text(new Rect(36, 8, 175, 34), language, 21, Color.white, true);
        Text(new Rect(454, 9, 388, 32), AmethystRecap.ResultReason, 17, Muted);
        Text(new Rect(852, 9, 266, 32), Room(), 18, accent, true, true);
        if (!string.IsNullOrEmpty(AmethystRecap.ResultFaction))
        {
            AmethystStyle.FillRounded(new Rect(218, 11, 222, 28), new Color(team.r, team.g, team.b, .12f), 12);
            Text(new Rect(230, 11, 198, 28), AmethystRecap.ResultFaction, 17, team, true);
        }
        AmethystStyle.Fill(new Rect(24, 47, 1092, 1), new Color(1, 1, 1, .12f));
        for (int c = 0; c < Columns.Length - 1; c++)
            Text(new Rect(Columns[c], 48, Columns[c+1] - Columns[c] - 10, 27), AmethystText.T("RecapColumn" + c), 15, Muted, true);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            float y = firstRow + i * rowStep;
            Color fill = row.Winner ? new Color(.97f, .76f, .36f, .085f) : new Color(1, 1, 1, i % 2 == 0 ? .052f : .022f);
            AmethystStyle.FillRounded(new Rect(16, y, 1108, rowHeight), fill, 5);
            if (row.Winner) Text(new Rect(21, y, 20, rowHeight), "\u2605", 17, new Color(1, .81f, .42f));
            var chip = new Rect(44, y + (rowHeight - 12) / 2, 12, 12);
            AmethystStyle.FillRounded(chip, AmethystColors.ColorOf(row.ColorId), 6);
            AmethystStyle.StrokeRounded(chip, new Color(1, 1, 1, .48f), 6, 1);
            for (int c = 0; c < row.Cells.Length; c++)
            {
                float x = c == 0 ? 66 : Columns[c];
                Text(new Rect(x, y, Columns[c+1] - x - 10, rowHeight), row.Cells[c], 17, Color.white, c == 0);
            }
        }
    }
}

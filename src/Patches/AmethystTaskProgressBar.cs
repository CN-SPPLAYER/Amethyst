using AmongUs.GameOptions;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(ProgressTracker))]
internal static class AmethystTaskProgressBar
{
    private static readonly int FullColor = Shader.PropertyToID("_FullColor");
    private static string _title;
    private static float _frozen = -1f;

    [HarmonyPatch(nameof(ProgressTracker.Start))]
    [HarmonyPostfix]
    private static void Start_Postfix(ProgressTracker __instance)
    {
        _frozen = -1f;
        try
        {
            Transform node = __instance.transform.Find("TitleText_TMP");
            TextMeshPro text = node != null ? node.GetComponent<TextMeshPro>() : null;
            if (text != null) _title = text.text;
        }
        catch { }
    }

    [HarmonyPatch(nameof(ProgressTracker.FixedUpdate))]
    [HarmonyPostfix]
    private static void FixedUpdate_Postfix(ProgressTracker __instance)
    {
        if (__instance == null) return;

        try
        {
            if (__instance.TileParent != null)
                __instance.TileParent.material.SetColor(FullColor, AmethystStyle.Accent);

            TaskBarMode mode = TaskBarMode.Normal;
            try
            {
                GameManager gm = GameManager.Instance;
                if (gm != null && gm.LogicOptions != null) mode = gm.LogicOptions.GetTaskBarMode();
            }
            catch { }

            if (mode == TaskBarMode.Invisible) return;

            GameData data = GameData.Instance;
            if (data == null || data.TotalTasks <= 0) return;

            float live = Mathf.Clamp01((float)data.CompletedTasks / data.TotalTasks) * 100f;
            float shown;

            if (mode == TaskBarMode.MeetingOnly)
            {
                if (MeetingHud.Instance != null)
                {
                    _frozen = live;
                    shown = live;
                }
                else if (_frozen >= 0f)
                {
                    shown = _frozen;
                }
                else
                {
                    _frozen = live;
                    shown = live;
                }
            }
            else
            {
                _frozen = live;
                shown = live;
            }

            Transform node = __instance.transform.Find("TitleText_TMP");
            TextMeshPro text = node != null ? node.GetComponent<TextMeshPro>() : null;
            if (text == null) return;

            string title = string.IsNullOrEmpty(_title) ? text.text : _title;
            int cut = title.IndexOf('(');
            if (cut > 0) title = title.Substring(0, cut);

            text.text = title + "(" + shown.ToString("F1") + "%)";
            text.fontStyle = FontStyles.Bold;
            text.color = Color.white;
        }
        catch { }
    }
}

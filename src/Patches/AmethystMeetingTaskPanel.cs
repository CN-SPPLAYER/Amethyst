using HarmonyLib;
using UnityEngine;
using Amethyst;

namespace Amethyst.Patches;

internal static class AmethystMeetingTaskPanel
{
    internal static bool Enabled =>
        AmethystConfig.MeetingTaskPanel != null && AmethystConfig.MeetingTaskPanel.Value;

    private const float OverlayZ = -20f;

    private static TaskPanelBehaviour _zAdjustedTo;

    private static float _originalZ;

    internal static void Restore()
    {
        TaskPanelBehaviour panel = _zAdjustedTo;
        if (panel != null)
        {
            Vector3 position = panel.openPosition;
            position.z = _originalZ;
            panel.openPosition = position;
        }
        _zAdjustedTo = null;
    }

    internal static void Apply(HudManager hud)
    {
        try
        {
            TaskPanelBehaviour panel = Enabled && hud != null && MeetingHud.Instance != null
                ? hud.TaskPanel : null;
            if (panel == null)
            {
                if (!ReferenceEquals(_zAdjustedTo, null)) Restore();
                return;
            }

            if (_zAdjustedTo != panel)
            {
                Restore();
                Vector3 position = panel.openPosition;
                _originalZ = position.z;
                position.z = OverlayZ;
                panel.openPosition = position;
                _zAdjustedTo = panel;
            }

            if (panel.gameObject != null && !panel.gameObject.activeSelf)
                panel.gameObject.SetActive(true);

            AmethystRolePanel.ShowDuringMeeting();
        }
        catch { }
    }
}

[HarmonyPatch(typeof(HudManager), "SetHudActive",
    typeof(PlayerControl), typeof(RoleBehaviour), typeof(bool))]
internal static class AmethystMeetingTaskPanelPatch
{
    private static void Postfix(HudManager __instance)
    {
        AmethystMeetingTaskPanel.Apply(__instance);
    }
}

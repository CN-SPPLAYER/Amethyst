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

    internal static void Apply(HudManager hud)
    {
        if (!Enabled || hud == null) return;

        try
        {
            if (MeetingHud.Instance == null) { _zAdjustedTo = null; return; }

            TaskPanelBehaviour panel = hud.TaskPanel;
            if (panel == null) return;

            if (!ReferenceEquals(_zAdjustedTo, panel))
            {
                _zAdjustedTo = panel;
                try
                {
                    Vector3 openPos = panel.openPosition;
                    openPos.z = OverlayZ;
                    panel.openPosition = openPos;
                }
                catch { }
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

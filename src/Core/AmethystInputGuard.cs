using UnityEngine;

namespace Amethyst;

internal static class AmethystInputGuard
{
    internal static bool TextInputActive()
    {
        if (GUIUtility.keyboardControl != 0) return true;

        try
        {
            HudManager hud = HudManager.Instance;
            if (hud == null || hud.Chat == null) return false;

            FreeChatInputField free = hud.Chat.freeChatField;
            return free != null && free.textArea != null && free.textArea.hasFocus;
        }
        catch { return false; }
    }
}

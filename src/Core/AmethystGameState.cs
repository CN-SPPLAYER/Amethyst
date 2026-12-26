using AmongUs.GameOptions;

namespace Amethyst;

internal static class AmethystGameState
{
    internal static bool IsImpostor(PlayerControl player)
    {
        try
        {
            return player != null && player.Data != null && player.Data.Role != null && player.Data.Role.IsImpostor;
        }
        catch
        {
            return false;
        }
    }

    internal static bool IsHideAndSeek()
    {
        try
        {
            GameOptionsManager manager = GameOptionsManager.Instance;
            if (manager == null || manager.CurrentGameOptions == null) return false;

            GameModes mode = manager.CurrentGameOptions.GameMode;
            return mode == GameModes.HideNSeek || mode == GameModes.SeekFools;
        }
        catch
        {
            return false;
        }
    }

    internal static bool ShowCrewmateNames()
    {
        try
        {
            GameManager manager = GameManager.Instance;
            LogicOptions options = manager != null ? manager.LogicOptions : null;
            return options == null || options.GetShowCrewmateNames();
        }
        catch
        {
            return true;
        }
    }

    internal static bool MeetingActive()
    {
        try
        {
            return MeetingHud.Instance != null;
        }
        catch
        {
            return false;
        }
    }

    internal static int MapId()
    {
        try
        {
            GameOptionsManager manager = GameOptionsManager.Instance;
            if (manager == null || manager.CurrentGameOptions == null) return -1;
            return manager.CurrentGameOptions.MapId;
        }
        catch
        {
            return -1;
        }
    }
}

using BepInEx.Configuration;
using System;

namespace Amethyst.Anticheat;

internal static class AnticheatSettings
{
    internal static void Apply()
    {
        Anticheat.Enabled = Read(AmethystConfig.AntiCheat, true);
        Anticheat.punishment = Parse(AmethystConfig.AntiCheatAction);
        Anticheat.sendNotification = Read(AmethystConfig.AntiCheatNotify, true);
        Anticheat.discardRpc = Read(AmethystConfig.AntiCheatDiscard, true);
        Anticheat.CheckSpoofedPlatforms = Read(AmethystConfig.AntiCheatPlatform, true);

        AnticheatProtections.AntiCrashEnabled = Read(AmethystConfig.AntiCrashProtect, true);
        AnticheatProtections.AntiKickEnabled = Read(AmethystConfig.AntiKickProtect, true);
        AnticheatProtections.AntiOverloadEnabled = Read(AmethystConfig.AntiOverloadProtect, true);
        AnticheatProtections.BlockServerTeleportsEnabled = Read(AmethystConfig.BlockServerTeleportsProtect, true);
        AnticheatProtections.BlockUnauthorizedUpdatesEnabled = Read(AmethystConfig.BlockUnauthorizedUpdatesProtect, true);
        AnticheatProtections.BypassDisconnectPenaltyEnabled = Read(AmethystConfig.BypassDisconnectPenaltyProtect, true);
        AnticheatProtections.ForceDtlsEnabled = Read(AmethystConfig.ForceDtlsProtect, true);
    }

    private static bool Read(ConfigEntry<bool> entry, bool fallback)
        => entry == null ? fallback : entry.Value;

    private static Anticheat.Punishments Parse(ConfigEntry<string> entry)
    {
        string value = entry != null ? entry.Value : null;
        if (string.Equals(value, "Kick", StringComparison.OrdinalIgnoreCase)) return Anticheat.Punishments.Kick;
        if (string.Equals(value, "ErrorKick", StringComparison.OrdinalIgnoreCase)) return Anticheat.Punishments.ErrorKick;
        if (string.Equals(value, "Ban", StringComparison.OrdinalIgnoreCase)) return Anticheat.Punishments.Ban;
        return Anticheat.Punishments.None;
    }
}

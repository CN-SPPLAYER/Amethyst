using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppList = Il2CppSystem.Collections.Generic.List<NetworkedPlayerInfo>;

namespace Amethyst;

internal static class AmethystRoleAlgorithm
{
    internal static int Mode
    {
        get
        {
            try { return AmethystConfig.RoleAlgorithm != null ? AmethystConfig.RoleAlgorithm.Value : 0; }
            catch { return 0; }
        }
    }

    private interface IRng
    {
        int Next(int minValue, int maxValue);
    }

    private static IRng NewRng() => new SystemRng();

    internal static void Shuffle(Il2CppList players)
    {
        if (players == null || Mode <= 0 || players.Count < 2) return;
        try
        {
            var temp = new List<NetworkedPlayerInfo>();
            for (int i = 0; i < players.Count; i++)
            {
                var p = players[i];
                if (p != null) temp.Add(p);
            }
            if (temp.Count < 2) return;

            IRng rng = NewRng();
            for (int i = temp.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                var t = temp[i];
                temp[i] = temp[j];
                temp[j] = t;
            }

            players.Clear();
            for (int i = 0; i < temp.Count; i++)
            {
                players.Add(temp[i]);
            }
        }
        catch { }
    }

    private static void Shuffle(List<PlayerControl> players)
    {
        if (players == null || players.Count < 2) return;
        IRng rng = NewRng();
        for (int i = players.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            if (i == j) continue;
            PlayerControl tmp = players[i];
            players[i] = players[j];
            players[j] = tmp;
        }
    }

    internal static bool IsImp(PlayerControl p)
    {
        try { return p != null && p.Data != null && p.Data.Role != null && p.Data.Role.IsImpostor; }
        catch { return false; }
    }

    private sealed class SystemRng : IRng
    {
        private readonly System.Random _rng = new System.Random();
        public int Next(int minValue, int maxValue) => maxValue <= minValue ? minValue : _rng.Next(minValue, maxValue);
    }

}

[HarmonyPatch(typeof(LogicRoleSelectionNormal), "AssignRolesFromList")]
internal static class AmethystRoleAlgorithmShufflePatch
{
    private static void Prefix(Il2CppList players)
    {
        try
        {
            if (players == null) return;
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;
            AmethystRoleAlgorithm.Shuffle(players);
        }
        catch { }
    }
}

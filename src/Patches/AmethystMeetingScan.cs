using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystMeetingScan
{
    internal const int Max = 64;

    private static readonly int[] Ids = new int[Max];
    private static readonly bool[] Dead = new bool[Max];
    private static readonly bool[] Gone = new bool[Max];

    private static int _count;
    private static int _signature;
    private static int _frame = -1;
    private static int _hudId;

    internal static int Count => _count;
    internal static int Signature => _signature;
    internal static int IdAt(int i) => Ids[i];
    internal static bool DeadAt(int i) => Dead[i];
    internal static bool GoneAt(int i) => Gone[i];

    internal static void Refresh(MeetingHud hud)
    {
        if (hud == null)
        {
            Invalidate();
            return;
        }

        int instance = hud.GetInstanceID();
        if (instance != _hudId)
        {
            _hudId = instance;
            _frame = -1;
        }

        if (_frame == Time.frameCount) return;
        _frame = Time.frameCount;
        Build(hud);
    }

    private static void Build(MeetingHud hud)
    {
        _signature = 17 + AmethystMeetingDepartures.Signature(hud);
        int prev = _count;

        try
        {
            var states = hud.playerStates;
            if (states == null)
            {
                _signature = int.MinValue;
                return;
            }

            GameData data = GameData.Instance;
            int total = states.Count;
            _signature = _signature * 31 + total;
            int n = total > Max ? Max : total;

            for (int i = 0; i < n; i++)
            {
                PlayerVoteArea pva = states[i];
                if (pva == null)
                {
                    _signature = _signature * 31 + 7;
                    Ids[i] = -1;
                    Dead[i] = false;
                    Gone[i] = false;
                    continue;
                }

                int id = pva.PlayerId.Value;
                NetworkedPlayerInfo info = null;
                try { if (data != null) info = data.GetPlayerById((byte)id); } catch { }

                bool left = IsLeft(info);
                bool dead = IsDead(pva, info);
                bool active = false;
                bool activeKnown = true;
                try { active = pva.gameObject.activeSelf; } catch { activeKnown = false; }

                _signature = _signature * 31 + id;
                _signature = _signature * 31 + (left ? 13 : 1);
                _signature = _signature * 31 + (dead ? 3 : 1);
                if (activeKnown) _signature = _signature * 31 + (active ? 5 : 11);

                Ids[i] = id;
                Dead[i] = dead;
                Gone[i] = info != null && info.Disconnected;
            }

            for (int i = n; i < prev; i++)
            {
                Ids[i] = -1;
                Dead[i] = false;
                Gone[i] = false;
            }

            _count = n;
        }
        catch
        {
            _signature = int.MinValue;
            _count = 0;
        }
    }

    private static bool IsDead(PlayerVoteArea pva, NetworkedPlayerInfo info)
    {
        try { if (info != null && (info.IsDead || info.Disconnected)) return true; } catch { }
        try { if (pva.AmDead) return true; } catch { }
        return false;
    }

    private static bool IsLeft(NetworkedPlayerInfo info)
    {
        try { if (info == null) return true; } catch { return false; }
        try { return info.Disconnected; } catch { return false; }
    }

    internal static void Invalidate()
    {
        _frame = -1;
        _count = 0;
        _signature = 0;
        _hudId = 0;
    }
}

[HarmonyPatch(typeof(MeetingHud), "OnDestroy")]
internal static class AmethystMeetingScanCleanupPatch
{
    private static void Finalizer() => AmethystMeetingScan.Invalidate();
}

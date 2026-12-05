using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Amethyst.Patches;

internal static class AmethystMeetingRelayout
{
    private static readonly float[] Scale = { 1f, 0.95f, 0.76f };
    private static readonly int[] Columns = { 3, 3, 4 };
    private static readonly Vector3[] OriginOffset =
    {
        Vector3.zero,
        new Vector3(0.1f, 0.145f, 0f),
        new Vector3(-0.355f, 0f, 0f),
    };
    private static readonly Vector2[] Multiplier =
    {
        new Vector2(1f, 1f),
        new Vector2(1f, 0.89f),
        new Vector2(0.974f, 1f),
    };

    private const int RankOffset = 256;

    private static readonly List<PlayerVoteArea> Ordered = new List<PlayerVoteArea>(18);
    private static readonly List<int> OrderKeys = new List<int>(18);

    private static MeetingHud _boundHud;
    private static int _signature = int.MinValue;

    internal static int DisplayType(int players) => players > 18 ? 2 : (players > 15 ? 1 : 0);

    private static Vector3 ConvertPos(int index, int type, Vector3 origin, Vector3 contentsOffset)
    {
        int cols = Columns[type];
        int col = index % cols;
        int row = index / cols;
        float scale = Scale[type];
        Vector2 multiplier = Multiplier[type];
        return origin + OriginOffset[type] + new Vector3(
            contentsOffset.x * scale * multiplier.x * col,
            contentsOffset.y * scale * multiplier.y * row,
            -row * 0.01f);
    }

    internal static void Tick(MeetingHud hud)
    {
        if (hud == null) return;
        if (hud.playerStates == null) return;

        if (!ReferenceEquals(_boundHud, hud))
        {
            _boundHud = hud;
            _signature = int.MinValue;
            Ordered.Clear();
            OrderKeys.Clear();
        }

        AmethystMeetingScan.Refresh(hud);
        int signature = AmethystMeetingScan.Signature;
        if (signature == _signature) return;
        _signature = signature;

        try { Apply(hud); }
        catch { }
    }

    private static void Apply(MeetingHud hud)
    {
        var states = hud.playerStates;
        if (states == null) return;

        Ordered.Clear();
        OrderKeys.Clear();

        int n = AmethystMeetingScan.Count;
        for (int i = 0; i < n; i++)
        {
            PlayerVoteArea pva = states[i];
            if (pva == null) continue;

            byte id = (byte)AmethystMeetingScan.IdAt(i);
            bool left = AmethystMeetingDepartures.IsDeparted(hud, id);
            bool dead = AmethystMeetingScan.DeadAt(i);
            int key = id + (left ? RankOffset : 0) + (dead ? RankOffset : 0);
            OrderKeys.Add(key);
            Ordered.Add(pva);
        }

        int count = Ordered.Count;
        if (count == 0) return;

        SortOrdered();

        int type = DisplayType(count);
        float scale = Scale[type];
        Vector3 origin = hud.VoteOrigin;
        Vector3 offsets = hud.VoteButtonOffsets;

        for (int i = 0; i < count; i++)
        {
            PlayerVoteArea pva = Ordered[i];
            if (pva == null) continue;
            Transform t = pva.transform;
            t.localScale = new Vector3(scale, scale, 1f);
            t.localPosition = ConvertPos(i, type, origin, offsets);
        }
    }

    private static void SortOrdered()
    {
        int n = Ordered.Count;
        if (n < 2) return;

        for (int i = 1; i < n; i++)
        {
            PlayerVoteArea pva = Ordered[i];
            int key = OrderKeys[i];
            int j = i - 1;
            while (j >= 0 && OrderKeys[j] > key)
            {
                OrderKeys[j + 1] = OrderKeys[j];
                Ordered[j + 1] = Ordered[j];
                j--;
            }
            OrderKeys[j + 1] = key;
            Ordered[j + 1] = pva;
        }
    }
}

[HarmonyPatch(typeof(MeetingHud), "PopulateButtons")]
internal static class AmethystMeetingRelayoutPopulatePatch
{
    private static void Postfix(MeetingHud __instance)
    {
        if (AmethystConfig.MeetingRelayout == null || !AmethystConfig.MeetingRelayout.Value) return;
        AmethystMeetingRelayout.Tick(__instance);
    }
}

[HarmonyPatch(typeof(MeetingHud), "Update")]
internal static class AmethystMeetingRelayoutPatch
{
    private static void Postfix(MeetingHud __instance)
    {
        if (AmethystConfig.MeetingRelayout == null || !AmethystConfig.MeetingRelayout.Value) return;
        MeetingHud.MeetingStates state = __instance.state;
        if (state != MeetingHud.MeetingStates.Discussion &&
            state != MeetingHud.MeetingStates.NotVoted &&
            state != MeetingHud.MeetingStates.Voted) return;
        AmethystMeetingRelayout.Tick(__instance);
    }
}

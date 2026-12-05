using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch]
internal static class AmethystLiveVoteReveal
{
    private const byte NoPlayer = 255;

    private static readonly Dictionary<byte, byte> Votes = new Dictionary<byte, byte>(16);
    private static readonly List<byte> Order = new List<byte>(16);

    private static GUIStyle _title;
    private static GUIStyle _line;

    internal static void Reset()
    {
        Votes.Clear();
        Order.Clear();
    }

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.CmdCastVote))]
    [HarmonyPrefix]
    private static void CmdCastVote_Prefix(MeetingHud __instance, [HarmonyArgument(0)] byte voterId, [HarmonyArgument(1)] byte suspectIdx)
    {
        try
        {
            byte target = suspectIdx;

            Il2CppReferenceArray<PlayerVoteArea> states = __instance != null ? __instance.playerStates : null;
            if (states != null && suspectIdx < states.Length)
            {
                PlayerVoteArea area = states[suspectIdx];
                if (area != null) target = area.PlayerId;
            }

            if (!Votes.ContainsKey(voterId)) Order.Add(voterId);
            Votes[voterId] = target;
        }
        catch (Exception)
        {
        }
    }

    private static bool AnyoneVoted(MeetingHud hud)
    {
        try
        {
            Il2CppReferenceArray<PlayerVoteArea> states = hud.playerStates;
            if (states == null) return false;

            for (int i = 0; i < states.Length; i++)
            {
                PlayerVoteArea area = states[i];
                if (area == null) continue;
                if (area.DidVote) return true;
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    internal static bool IsSoul()
    {
        try
        {
            PlayerControl local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) return false;
            if (!local.Data.IsDead) return false;

            RoleTypes role = local.Data.RoleType;
            if (role == RoleTypes.GuardianAngel || role == RoleTypes.SpiritGuide) return false;

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string NameOf(byte id)
    {
        if (id == NoPlayer) return AmethystText.T("LiveVoteNone");

        try
        {
            GameData data = GameData.Instance;
            if (data != null)
            {
                NetworkedPlayerInfo info = data.GetPlayerById(id);
                if (info != null && !string.IsNullOrEmpty(info.PlayerName)) return info.PlayerName;
            }
        }
        catch (Exception)
        {
        }

        return AmethystText.T("LiveVoteNone");
    }

    private static void EnsureStyles()
    {
        if (_title != null && _line != null) return;

        _title = new GUIStyle(GUI.skin.label);
        _title.fontSize = 13;
        _title.fontStyle = FontStyle.Bold;
        _title.alignment = TextAnchor.MiddleLeft;
        AmethystFont.ApplyTo(_title);

        _line = new GUIStyle(_title);
        _line.fontSize = 12;
        _line.fontStyle = FontStyle.Normal;
        AmethystFont.ApplyTo(_line);
    }

    internal static void DrawGui()
    {
        MeetingHud hud = MeetingHud.Instance;
        if (hud == null)
        {
            if (Votes.Count > 0) Reset();
            return;
        }

        try
        {
            if (Votes.Count > 0 && !AnyoneVoted(hud)) Reset();
        }
        catch (Exception)
        {
        }

        if (Votes.Count == 0) return;
        if (!AmethystConfig.LiveVoteReveal.Value) return;
        if (!IsSoul()) return;

        try
        {
            EnsureStyles();

            AmethystPalette p = AmethystStyle.Current;

            float rowH = 19f;
            float width = 236f;
            float height = 26f + Order.Count * rowH + 8f;
            float x = 22f;
            float y = Mathf.Max(70f, Screen.height * 0.5f - height * 0.5f);

            Rect panel = new Rect(x, y, width, height);
            AmethystStyle.FillRounded(panel, new Color(p.Window.r, p.Window.g, p.Window.b, 0.9f), 10);
            AmethystStyle.StrokeRounded(panel, new Color(p.Accent.r, p.Accent.g, p.Accent.b, 0.45f), 10, 1);

            Color keep = GUI.color;
            GUI.color = Color.white;

            _title.normal.textColor = p.Accent;
            GUI.Label(new Rect(panel.x + 10f, panel.y + 5f, width - 20f, 18f), AmethystText.T("LiveVoteTitle"), _title);

            float row = panel.y + 24f;
            for (int i = 0; i < Order.Count; i++)
            {
                byte voter = Order[i];
                if (!Votes.TryGetValue(voter, out byte target)) continue;

                _line.normal.textColor = p.Text;
                GUI.Label(new Rect(panel.x + 10f, row, width - 20f, rowH),
                    NameOf(voter) + "  \u2192  " + NameOf(target), _line);

                row += rowH;
            }

            GUI.color = keep;
        }
        catch (Exception)
        {
            GUI.color = Color.white;
        }
    }
}

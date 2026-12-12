using System;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amethyst.Api;

internal readonly struct PlayerSnapshot
{
    internal readonly bool Valid;
    internal readonly byte Id;
    internal readonly int InstanceId;
    internal readonly string Name;
    internal readonly int ColorId;
    internal readonly Color Color;
    internal readonly RoleTypes RoleType;
    internal readonly bool IsImpostor;
    internal readonly bool IsDead;
    internal readonly bool IsLocal;
    internal readonly bool TasksKnown;
    internal readonly int TasksTotal;
    internal readonly int TasksDone;
    internal readonly bool InVent;
    internal readonly bool IsShapeshifting;
    internal readonly byte ShapeshiftTarget;
    internal readonly bool IsVanished;
    internal readonly string Room;
    internal readonly string FriendCodeHash;
    internal readonly string PuidHash;

    internal PlayerSnapshot(
        bool valid, byte id, int instanceId, string name, int colorId, Color color,
        RoleTypes roleType, bool isImpostor, bool isDead, bool isLocal,
        bool tasksKnown, int tasksTotal, int tasksDone,
        bool inVent, bool isShapeshifting, byte shapeshiftTarget, bool isVanished,
        string room, string friendCodeHash, string puidHash)
    {
        Valid = valid;
        Id = id;
        InstanceId = instanceId;
        Name = name;
        ColorId = colorId;
        Color = color;
        RoleType = roleType;
        IsImpostor = isImpostor;
        IsDead = isDead;
        IsLocal = isLocal;
        TasksKnown = tasksKnown;
        TasksTotal = tasksTotal;
        TasksDone = tasksDone;
        InVent = inVent;
        IsShapeshifting = isShapeshifting;
        ShapeshiftTarget = shapeshiftTarget;
        IsVanished = isVanished;
        Room = room;
        FriendCodeHash = friendCodeHash;
        PuidHash = puidHash;
    }

    internal static readonly PlayerSnapshot Empty = new PlayerSnapshot(
        false, byte.MaxValue, 0, string.Empty, -1, Color.white,
        RoleTypes.Crewmate, false, false, false, false, 0, 0,
        false, false, byte.MaxValue, false,
        string.Empty, string.Empty, string.Empty);

    internal bool IsGhostRole
        => RoleType == RoleTypes.CrewmateGhost || RoleType == RoleTypes.ImpostorGhost;

    internal bool IsGuardianAngel
        => RoleType == RoleTypes.GuardianAngel || RoleType == RoleTypes.SpiritGuide;

    internal float TaskRatio
        => TasksKnown && TasksTotal > 0 ? (float)TasksDone / TasksTotal : 0f;
}

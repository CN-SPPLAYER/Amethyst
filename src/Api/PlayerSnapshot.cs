using System;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amethyst.Api;

public readonly struct PlayerSnapshot
{
    public readonly bool Valid;
    public readonly byte Id;
    public readonly int InstanceId;
    public readonly string Name;
    public readonly int ColorId;
    public readonly Color Color;
    public readonly RoleTypes RoleType;
    public readonly bool IsImpostor;
    public readonly bool IsDead;
    public readonly bool IsLocal;
    public readonly bool TasksKnown;
    public readonly int TasksTotal;
    public readonly int TasksDone;
    public readonly bool InVent;
    public readonly bool IsShapeshifting;
    public readonly byte ShapeshiftTarget;
    public readonly bool IsVanished;
    public readonly string Room;
    public readonly string FriendCodeHash;
    public readonly string PuidHash;

    public PlayerSnapshot(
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

    public static readonly PlayerSnapshot Empty = new PlayerSnapshot(
        false, byte.MaxValue, 0, string.Empty, -1, Color.white,
        RoleTypes.Crewmate, false, false, false, false, 0, 0,
        false, false, byte.MaxValue, false,
        string.Empty, string.Empty, string.Empty);

    public bool IsGhostRole
        => RoleType == RoleTypes.CrewmateGhost || RoleType == RoleTypes.ImpostorGhost;

    public bool IsGuardianAngel
        => RoleType == RoleTypes.GuardianAngel || RoleType == RoleTypes.SpiritGuide;

    public float TaskRatio
        => TasksKnown && TasksTotal > 0 ? (float)TasksDone / TasksTotal : 0f;
}

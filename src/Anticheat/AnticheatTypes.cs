namespace Amethyst.Anticheat;

internal enum OwnerIds
{
    Everyone = -1,
    Host = -2,
    Self = -3,
    Server = -4
}

internal enum SpawnType
{
    SkeldShipStatus = 0,
    MeetingHud = 1,
    LobbyBehavior = 2,
    PlayerControl = 4,
    MiraShipStatus = 5,
    PolusShipStatus = 6,
    DleksShipStatus = 7,
    AirshipShipStatus = 8,
    GameManager = 10,
    NetworkedPlayerInfo = 11,
    VoteBanSystem = 12,
    FungleShipStatus = 13
}

[System.Flags]
internal enum HudOverrideSystemOperation
{
    Sabotage = 128
}

[System.Flags]
internal enum LifeSuppSystemOperation
{
    Fix = 16,
    RepairConsole = 64,
    Sabotage = 128
}

[System.Flags]
internal enum ReactorSystemOperation
{
    Fix = 16,
    UnrepairConsole = 32,
    RepairConsole = 64,
    Sabotage = 128
}

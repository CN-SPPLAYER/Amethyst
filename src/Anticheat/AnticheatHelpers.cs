using AmongUs.GameOptions;
using InnerNet;
using System;
using System.Collections.Generic;

namespace Amethyst.Anticheat;

internal static class AnticheatHelpers
{
    private static readonly Dictionary<string, SystemTypes> SkeldSabotages = new Dictionary<string, SystemTypes>
    {
        { "Reactor", SystemTypes.Reactor },
        { "Oxygen", SystemTypes.LifeSupp },
        { "Lights", SystemTypes.Electrical },
        { "Communications", SystemTypes.Comms }
    };

    private static readonly Dictionary<string, SystemTypes> MiraSabotages = new Dictionary<string, SystemTypes>
    {
        { "Reactor", SystemTypes.Reactor },
        { "Oxygen", SystemTypes.LifeSupp },
        { "Lights", SystemTypes.Electrical },
        { "Communications", SystemTypes.Comms }
    };

    private static readonly Dictionary<string, SystemTypes> PolusSabotages = new Dictionary<string, SystemTypes>
    {
        { "Reactor", SystemTypes.Laboratory },
        { "Lights", SystemTypes.Electrical },
        { "Communications", SystemTypes.Comms }
    };

    private static readonly Dictionary<string, SystemTypes> AirshipSabotages = new Dictionary<string, SystemTypes>
    {
        { "Reactor", SystemTypes.HeliSabotage },
        { "Lights", SystemTypes.Electrical },
        { "Communications", SystemTypes.Comms }
    };

    private static readonly Dictionary<string, SystemTypes> FungleSabotages = new Dictionary<string, SystemTypes>
    {
        { "Reactor", SystemTypes.Reactor },
        { "Communications", SystemTypes.Comms },
        { "Mushroom Mixup", SystemTypes.MushroomMixupSabotage }
    };

    private static readonly Dictionary<int, string> PlatformNames = new Dictionary<int, string>
    {
        { 0, "Unknown" },
        { 1, "Epic Games" },
        { 2, "Steam" },
        { 3, "MacOS" },
        { 4, "Microsoft Store" },
        { 5, "Itch.io" },
        { 6, "iOS" },
        { 7, "Android" },
        { 8, "Nintendo Switch" },
        { 9, "Xbox" },
        { 10, "PlayStation" },
        { 112, "Starlight" }
    };

    internal static string PlatformName(Platforms platform)
        => PlatformNames.TryGetValue((int)platform, out string name) ? name : "Unknown " + (int)platform;

    internal static MapNames GetCurrentMap()
    {
        if (AmongUsClient.Instance == null) return MapNames.Skeld;

        if (ShipStatus.Instance == null)
        {
            if (AmongUsClient.Instance.NetworkMode == NetworkModes.FreePlay)
                return (MapNames)AmongUsClient.Instance.TutorialMapId;

            GameOptionsManager manager = GameOptionsManager.Instance;
            if (manager == null || manager.CurrentGameOptions == null) return MapNames.Skeld;
            return (MapNames)manager.CurrentGameOptions.MapId;
        }

        return (SpawnType)ShipStatus.Instance.SpawnId switch
        {
            SpawnType.SkeldShipStatus => MapNames.Skeld,
            SpawnType.DleksShipStatus => MapNames.Dleks,
            SpawnType.MiraShipStatus => MapNames.MiraHQ,
            SpawnType.PolusShipStatus => MapNames.Polus,
            SpawnType.AirshipShipStatus => MapNames.Airship,
            SpawnType.FungleShipStatus => MapNames.Fungle,
            _ => MapNames.Skeld
        };
    }

    internal static bool IsAnticheatPresent()
    {
        if (Constants.IsVersionModded() || PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null)
            return false;

        return PlayerControl.LocalPlayer.Data.OwnerId != (int)OwnerIds.Host;
    }

    internal static Dictionary<string, SystemTypes> GetSabotages()
    {
        MapNames map = GetCurrentMap();
        return map switch
        {
            MapNames.Skeld or MapNames.Dleks => SkeldSabotages,
            MapNames.MiraHQ => MiraSabotages,
            MapNames.Polus => PolusSabotages,
            MapNames.Airship => AirshipSabotages,
            MapNames.Fungle => FungleSabotages,
            _ => SkeldSabotages
        };
    }

    internal static bool IsSabotageActive(SystemTypes system)
    {
        try
        {
            ShipStatus ship = ShipStatus.Instance;
            if (ship == null || ship.Systems == null) return false;
            if (!ship.Systems.TryGetValue(system, out ISystemType systemType) || systemType == null) return false;

            IActivatable activatable = systemType.TryCast<IActivatable>();
            return activatable != null && activatable.IsActive;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

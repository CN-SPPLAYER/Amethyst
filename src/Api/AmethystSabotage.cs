using System;
using AmongUs.GameOptions;
using UnityEngine;

namespace Amethyst.Api;

internal static class AmethystSabotage
{
    private static readonly SystemTypes[] Comms = { SystemTypes.Comms };
    private static readonly SystemTypes[] Lights = { SystemTypes.Electrical };
    private static readonly SystemTypes[] Oxygen = { SystemTypes.LifeSupp };
    private static readonly SystemTypes[] Reactor = { SystemTypes.Reactor, SystemTypes.Laboratory };
    private static readonly SystemTypes[] Seismic = { SystemTypes.HeliSabotage, SystemTypes.Laboratory, SystemTypes.Reactor };
    private static readonly SystemTypes[] Drill = { SystemTypes.Reactor, SystemTypes.HeliSabotage, SystemTypes.Laboratory };

    internal static readonly SystemTypes[] Critical =
    {
        SystemTypes.Reactor,
        SystemTypes.Laboratory,
        SystemTypes.LifeSupp,
    };

    internal static bool IsCriticalActive()
    {
        for (int i = 0; i < Critical.Length; i++)
            if (Active(Critical[i])) return true;

        return false;
    }

    internal static bool IsAnyActive()
    {
        try
        {
            ShipStatus ship = ShipStatus.Instance;
            if (ship == null || ship.Systems == null) return false;

            foreach (var pair in ship.Systems)
            {
                if (Active(pair.Key)) return true;
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    internal static bool IsSabotageTask(int taskType)
        => RepairSystems(taskType, out _);

    internal static bool RepairSystems(int taskType, out SystemTypes[] systems)
    {
        systems = null;
        if (taskType < 0) return false;

        switch ((TaskTypes)taskType)
        {
            case TaskTypes.FixComms: systems = Comms; return true;
            case TaskTypes.FixLights: systems = Lights; return true;
            case TaskTypes.ResetReactor: systems = Reactor; return true;
            case TaskTypes.RestoreOxy: systems = Oxygen; return true;
            case TaskTypes.ResetSeismic: systems = Seismic; return true;
            case TaskTypes.RepairDrill: systems = Drill; return true;
            default: return false;
        }
    }

    internal static bool RepairActive(int taskType)
        => RepairSystems(taskType, out SystemTypes[] systems) && AnyActive(systems);

    internal static bool AnyActive(SystemTypes[] systems)
    {
        if (systems == null) return false;

        for (int i = 0; i < systems.Length; i++)
            if (Active(systems[i])) return true;

        return false;
    }

    internal static bool Active(SystemTypes type)
    {
        try
        {
            ShipStatus ship = ShipStatus.Instance;
            if (ship == null || ship.Systems == null) return false;
            if (!ship.Systems.TryGetValue(type, out var raw) || raw == null) return false;

            if (type == SystemTypes.Electrical)
            {
                SwitchSystem power = raw.TryCast<SwitchSystem>();
                return power != null && power.IsActive;
            }

            if (type == SystemTypes.Comms)
            {
                HudOverrideSystemType hud = raw.TryCast<HudOverrideSystemType>();
                if (hud != null) return hud.IsActive;

                HqHudSystemType hq = raw.TryCast<HqHudSystemType>();
                return hq != null && hq.IsActive;
            }

            if (type == SystemTypes.Reactor || type == SystemTypes.Laboratory)
            {
                ReactorSystemType reactor = raw.TryCast<ReactorSystemType>();
                return reactor != null && reactor.IsActive;
            }

            if (type == SystemTypes.LifeSupp)
            {
                LifeSuppSystemType oxygen = raw.TryCast<LifeSuppSystemType>();
                return oxygen != null && oxygen.IsActive;
            }

            if (type == SystemTypes.HeliSabotage)
            {
                HeliSabotageSystem heli = raw.TryCast<HeliSabotageSystem>();
                return heli != null && heli.IsActive;
            }

            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }
}

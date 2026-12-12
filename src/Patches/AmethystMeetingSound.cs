using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Amethyst.Patches;

internal static class AmethystMeetingSoundCatalog
{
    internal const int Vanilla = 0;
    internal const int Max = 5;

    private static readonly int[] PrefabIds =
    {
        -1,
        (int)MapNames.Skeld,
        (int)MapNames.MiraHQ,
        (int)MapNames.Polus,
        (int)MapNames.Airship,
        (int)MapNames.Fungle
    };

    private static readonly string[] MapNamesByOption =
    {
        null,
        "The Skeld",
        "Mira HQ",
        "Polus",
        "The Airship",
        "The Fungle"
    };

    internal static int Selected()
    {
        var entry = AmethystConfig.MeetingSound;
        if (entry == null) return Vanilla;
        return Mathf.Clamp(entry.Value, Vanilla, Max);
    }

    internal static int PrefabId(int option)
    {
        if (option <= Vanilla || option > Max) return -1;
        return PrefabIds[option];
    }

    internal static string Name(int option)
    {
        if (option <= Vanilla || option > Max)
        {
            string vanilla = AmethystText.T("MeetingSoundVanilla");
            if (string.IsNullOrEmpty(vanilla) || vanilla == "MeetingSoundVanilla") return "Vanilla";
            return vanilla;
        }

        return MapNamesByOption[option];
    }
}

[HarmonyPatch(typeof(MeetingCalledAnimation), nameof(MeetingCalledAnimation.CoShow))]
internal static class AmethystMeetingSound
{
    private sealed class MapSound
    {
        internal AudioClip Call;
        internal AudioClip Report;
        internal float Volume;
    }

    private static readonly Dictionary<int, MapSound> Sounds = new Dictionary<int, MapSound>();
    private static AsyncOperationHandle<GameObject> _handle;
    private static int _loadedPrefab = -1;

    internal static void Preload()
    {
        int prefab = AmethystMeetingSoundCatalog.PrefabId(AmethystMeetingSoundCatalog.Selected());
        if (prefab < 0)
        {
            Release();
            return;
        }

        if (Sounds.ContainsKey(prefab)) return;

        if (_loadedPrefab == prefab && _handle.IsValid() && _handle.Status != AsyncOperationStatus.Failed)
        {
            Harvest(prefab);
            return;
        }

        Load(prefab);
    }

    internal static void Refresh()
    {
        Release();
        if (ShipStatus.Instance == null && LobbyBehaviour.Instance == null) return;
        Preload();
    }

    private static void Prefix(MeetingCalledAnimation __instance)
    {
        if (__instance == null) return;

        int prefab = AmethystMeetingSoundCatalog.PrefabId(AmethystMeetingSoundCatalog.Selected());
        if (prefab < 0) return;

        ShipStatus ship = ShipStatus.Instance;
        if (ship == null) return;
        if (PrefabOf(ship) == prefab) return;

        MapSound sound = Resolve(prefab);
        if (sound == null) return;

        AudioClip current = __instance.Stinger;
        if (current == null) return;

        if (Matches(ship.EmergencyOverlay, current))
        {
            if (sound.Call == null) return;
            __instance.Stinger = sound.Call;
            __instance.StingerVolume = sound.Volume;
            return;
        }

        if (Matches(ship.ReportOverlay, current) && sound.Report != null)
            __instance.Stinger = sound.Report;
    }

    private static MapSound Resolve(int prefab)
    {
        if (Sounds.TryGetValue(prefab, out MapSound cached)) return cached;

        Harvest(prefab);
        if (Sounds.TryGetValue(prefab, out cached)) return cached;

        if (_loadedPrefab != prefab) Load(prefab);
        return null;
    }

    private static void Load(int prefab)
    {
        Release();

        AmongUsClient client = AmongUsClient.Instance;
        if (client == null) return;

        Il2CppSystem.Collections.Generic.List<AssetReference> prefabs = client.ShipPrefabs;
        if (prefabs == null || prefabs.Count <= prefab) return;

        AssetReference reference = prefabs[prefab];
        if (reference == null || !reference.RuntimeKeyIsValid()) return;

        _handle = reference.LoadAssetAsync<GameObject>();
        _loadedPrefab = prefab;
    }

    private static void Release()
    {
        if (_loadedPrefab >= 0) Sounds.Remove(_loadedPrefab);

        try
        {
            if (_handle.IsValid()) _handle.Release();
        }
        catch { }

        _handle = default;
        _loadedPrefab = -1;
    }

    private static void Harvest(int prefab)
    {
        if (_loadedPrefab != prefab) return;
        if (!_handle.IsValid() || _handle.Status != AsyncOperationStatus.Succeeded) return;

        GameObject prefabObject = _handle.Result;
        if (prefabObject == null) return;

        ShipStatus ship = prefabObject.GetComponent<ShipStatus>();
        if (ship == null) return;
        if (PrefabOf(ship) != prefab) return;

        MeetingCalledAnimation emergency = ship.EmergencyOverlay;
        MeetingCalledAnimation report = ship.ReportOverlay;
        if (emergency == null || report == null) return;

        AudioClip call = emergency.Stinger;
        AudioClip reportClip = report.Stinger;
        if (call == null && reportClip == null) return;

        Sounds[prefab] = new MapSound
        {
            Call = call,
            Report = reportClip,
            Volume = emergency.StingerVolume
        };
    }

    private static int PrefabOf(ShipStatus ship)
    {
        if (ship == null) return -1;

        int mapId = (int)ShipMap(ship.SpawnId);
        if (mapId == (int)MapNames.Dleks) mapId = (int)MapNames.Skeld;
        return mapId;
    }

    private static MapNames ShipMap(uint spawnId)
    {
        switch ((Amethyst.Anticheat.SpawnType)spawnId)
        {
            case Amethyst.Anticheat.SpawnType.SkeldShipStatus: return MapNames.Skeld;
            case Amethyst.Anticheat.SpawnType.MiraShipStatus: return MapNames.MiraHQ;
            case Amethyst.Anticheat.SpawnType.PolusShipStatus: return MapNames.Polus;
            case Amethyst.Anticheat.SpawnType.DleksShipStatus: return MapNames.Dleks;
            case Amethyst.Anticheat.SpawnType.AirshipShipStatus: return MapNames.Airship;
            case Amethyst.Anticheat.SpawnType.FungleShipStatus: return MapNames.Fungle;
            default: return (MapNames)(-1);
        }
    }

    private static bool Matches(MeetingCalledAnimation overlay, AudioClip current)
    {
        if (overlay == null) return false;

        AudioClip clip = overlay.Stinger;
        return clip != null && clip.Pointer == current.Pointer;
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
internal static class AmethystMeetingSoundJoinPatch
{
    private static void Postfix()
    {
        AmethystMeetingSound.Preload();
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
internal static class AmethystMeetingSoundLobbyPatch
{
    private static void Postfix()
    {
        AmethystMeetingSound.Preload();
    }
}

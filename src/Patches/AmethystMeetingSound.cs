using HarmonyLib;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(MeetingCalledAnimation), nameof(MeetingCalledAnimation.CoShow))]
internal static class AmethystMeetingSound
{
    private const int AirshipMapId = 4;

    private static AudioClip _call;
    private static AudioClip _report;
    private static float _volume;
    private static AsyncOperationHandle<GameObject> _handle;

    private static bool Enabled => AmethystConfig.ForceAirshipMeetingSound != null && AmethystConfig.ForceAirshipMeetingSound.Value;

    internal static void Preload()
    {
        if (!Enabled || (_call != null && _report != null)) return;

        try
        {
            Harvest();
            if (_call != null && _report != null) return;

            EnsureHandle();
        }
        catch { }
    }

    private static void Prefix(MeetingCalledAnimation __instance)
    {
        if (!Enabled || __instance == null) return;

        try
        {
            if (_call == null || _report == null)
            {
                Harvest();
                if (_call == null || _report == null)
                {
                    EnsureHandle();
                    return;
                }
            }

            AudioClip current = __instance.Stinger;
            if (current == null) return;

            ShipStatus ship = ShipStatus.Instance;
            if (ship == null) return;

            if (Matches(ship.EmergencyOverlay, current))
            {
                __instance.Stinger = _call;
                __instance.StingerVolume = _volume;
                return;
            }

            if (Matches(ship.ReportOverlay, current))
            {
                __instance.Stinger = _report;
            }
        }
        catch { }
    }

    private static bool Matches(MeetingCalledAnimation overlay, AudioClip current)
    {
        if (overlay == null) return false;

        AudioClip clip = overlay.Stinger;
        return clip != null && clip.Pointer == current.Pointer;
    }

    private static void Harvest()
    {
        AsyncOperationHandle<GameObject> handle = _handle;
        if (handle == null) return;

        Cache(handle);
    }

    private static void EnsureHandle()
    {
        AsyncOperationHandle<GameObject> current = _handle;
        if (current != null && current.IsValid() && current.Status != AsyncOperationStatus.Failed) return;

        AmongUsClient client = AmongUsClient.Instance;
        if (client == null) return;

        Il2CppSystem.Collections.Generic.List<AssetReference> prefabs = client.ShipPrefabs;
        if (prefabs == null || prefabs.Count <= AirshipMapId) return;

        AssetReference reference = prefabs[AirshipMapId];
        if (reference == null || !reference.RuntimeKeyIsValid()) return;

        _handle = reference.LoadAssetAsync<GameObject>();
    }

    private static void Cache(AsyncOperationHandle<GameObject> handle)
    {
        if (handle == null || !handle.IsValid() || handle.Status != AsyncOperationStatus.Succeeded) return;

        GameObject prefab = handle.Result;
        if (prefab == null) return;

        ShipStatus ship = prefab.GetComponent<ShipStatus>();
        if (ship == null) return;

        MeetingCalledAnimation emergency = ship.EmergencyOverlay;
        MeetingCalledAnimation report = ship.ReportOverlay;
        if (emergency == null || report == null) return;

        AudioClip call = emergency.Stinger;
        AudioClip reportClip = report.Stinger;
        if (call == null || reportClip == null) return;

        _volume = emergency.StingerVolume;
        _report = reportClip;
        _call = call;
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

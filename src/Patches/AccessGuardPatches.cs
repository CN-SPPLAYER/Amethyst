using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst.Patches;

[HarmonyPatch(typeof(AmongUsClient), "OnPlayerJoined")]
internal static class AmethystAccessJoinPatch
{
    public static void Postfix(AmongUsClient __instance, [HarmonyArgument(0)] ClientData client)
        => AmethystAccess.Enforce((InnerNetClient)__instance, client);
}

[HarmonyPatch(typeof(InnerNetClient), "KickPlayer")]
internal static class AmethystKickSelfGuardPatch
{
    public static bool Prefix(InnerNetClient __instance, int clientId)
    {
        if (__instance == null || !__instance.AmHost) return true;
        return clientId != __instance.ClientId && clientId != __instance.HostId;
    }
}

public sealed class AmethystAccessGuard : MonoBehaviour
{
    private float _next;

    public void Update()
    {
        int probe = AmethystPerfProbe.Begin(Section.S_AccessGuard);
        try { UpdateInner(); }
        finally { AmethystPerfProbe.End(probe, Section.S_AccessGuard); }
    }

    public void UpdateInner()
    {
        if (Time.realtimeSinceStartup < _next) return;
        _next = Time.realtimeSinceStartup + 0.6f;

        if (AmongUsClient.Instance == null || LobbyBehaviour.Instance == null) return;
        var net = (InnerNetClient)AmongUsClient.Instance;
        if (!net.AmHost || net.allClients == null) return;

        bool banEnabled = (AmethystConfig.AccessBanEnabled != null && AmethystConfig.AccessBanEnabled.Value)
            || (AmethystConfig.CloudBanEnabled != null && AmethystConfig.CloudBanEnabled.Value);
        if (!banEnabled
            && !AmethystConfig.MinLevelEnabled.Value
            && !AmethystConfig.MaxLevelEnabled.Value) return;

        try
        {
            var e = net.allClients.GetEnumerator();
            while (e.MoveNext())
            {
                ClientData client = e.Current;
                if (client == null) continue;
                AmethystAccess.Enforce(net, client);
            }
        }
        catch
        {
        }
    }
}

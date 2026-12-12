using System;
using System.Collections;
using System.Collections.Generic;
using Amethyst.Api;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Hazel;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace Amethyst;

internal static class AmethystModClientDetection
{
    private const RpcCalls TransportRpc = RpcCalls.CancelPet;
    internal const string Marker = "AMETHYST_MOD_CLIENT_V1";
    private const string Probe = "P";
    private const string Reply = "R";
    private const float ProbeInterval = 8f;

    private static readonly Dictionary<byte, string> Versions = new Dictionary<byte, string>();
    private static readonly HashSet<byte> Detected = new HashSet<byte>();

    internal static bool IsDetectedId(byte id)
    {
        try
        {
            if (id == AmethystPlayerCacheStore.LocalId)
                return AmethystConfig.ModClientDetection != null && AmethystConfig.ModClientDetection.Value;
            return Detected.Contains(id);
        }
        catch { return false; }
    }

    internal static string GetVersion(byte id)
    {
        try
        {
            if (id == AmethystPlayerCacheStore.LocalId) return AmethystPlugin.PluginVersion;
            if (Versions.TryGetValue(id, out string v)) return v;
        }
        catch { }
        return null;
    }

    internal static void Reset()
    {
        Detected.Clear();
        Versions.Clear();
        ModList.ResetRemote();
    }

    internal static void Forget(byte id)
    {
        try { Detected.Remove(id); } catch { }
        try { Versions.Remove(id); } catch { }
        ModList.ForgetRemote(id);
    }

    private static void ReadRemoteMods(byte playerId, MessageReader reader)
    {
        try
        {
            IReadOnlyList<Mod> mods = AmethystApiProtocol.ReadModList(reader);
            ModList.SetRemote(playerId, mods);
        }
        catch (Exception)
        {
        }
    }

    private static bool Enabled => AmethystConfig.ModClientDetection != null && AmethystConfig.ModClientDetection.Value;

    internal static void SendProbe()
    {
        if (!Enabled || PlayerControl.LocalPlayer == null || AmongUsClient.Instance == null) return;
        try
        {
            var writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.MyPhysics.NetId, (byte)TransportRpc, SendOption.Reliable, -1);
            writer.Write(Marker);
            writer.Write(Probe);
            writer.Write(PlayerControl.LocalPlayer.PlayerId);
            writer.Write(AmethystPlugin.PluginVersion);
            AmethystApiProtocol.WriteModList(writer);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        catch { }
    }

    private static void SendReply(PlayerControl target)
    {
        if (target == null || PlayerControl.LocalPlayer == null) return;
        try
        {
            var writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.MyPhysics.NetId, (byte)TransportRpc, SendOption.Reliable, target.OwnerId);
            writer.Write(Marker);
            writer.Write(Reply);
            writer.Write(PlayerControl.LocalPlayer.PlayerId);
            writer.Write(AmethystPlugin.PluginVersion);
            AmethystApiProtocol.WriteModList(writer);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        catch { }
    }

    internal static bool HandlePacket(PlayerControl sender, MessageReader reader)
    {
        if (sender == null || reader == null || sender == PlayerControl.LocalPlayer) return false;
        int position = reader.Position;
        try
        {
            if (reader.ReadString() != Marker) { reader.Position = position; return false; }
            string kind = reader.ReadString();
            byte claimedId = reader.ReadByte();
            string version = reader.ReadString();
            if (claimedId != sender.PlayerId) return true;
            Detected.Add(sender.PlayerId);
            Versions[sender.PlayerId] = version;
            ReadRemoteMods(sender.PlayerId, reader);
            if (kind == Probe && Enabled) SendReply(sender);
            return true;
        }
        catch
        {
            try { reader.Position = position; } catch { }
            return false;
        }
    }

    private static bool _probing;

    internal static void StartProbe()
    {
        if (_probing) return;
        AmongUsClient client = AmongUsClient.Instance;
        if (client == null) return;
        _probing = true;
        try { client.StartCoroutine(ProbeLoop().WrapToIl2Cpp()); }
        catch { _probing = false; }
    }

    private static IEnumerator ProbeLoop()
    {
        try
        {
            while (true)
            {
                if (Enabled && AmongUsClient.Instance != null && PlayerControl.LocalPlayer != null) SendProbe();
                yield return new WaitForSeconds(ProbeInterval);
            }
        }
        finally
        {
            _probing = false;
        }
    }

    [HarmonyPatch(typeof(PlayerPhysics), "HandleRpc")]
    private static class PhysicsPatch
    {
        private static bool Prefix(PlayerPhysics __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
        {
            if (callId != (byte)TransportRpc) return true;
            PlayerControl sender = __instance != null ? __instance.myPlayer : null;
            return !HandlePacket(sender, reader);
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "OnGameJoined")]
    private static class JoinedPatch
    {
        private static void Postfix()
        {
            Reset();
            StartProbe();
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "OnPlayerLeft")]
    private static class LeftPatch
    {
        private static void Postfix(ClientData data)
        {
            try
            {
                PlayerControl pc = data != null ? data.Character : null;
                if (pc == null) return;
                Forget(pc.PlayerId);
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(AmongUsClient), "OnPlayerJoined")]
    private static class JoinedPlayerPatch
    {
        private static void Postfix(ClientData data)
        {
            try
            {
                PlayerControl pc = data != null ? data.Character : null;
                if (pc == null) return;
                Forget(pc.PlayerId);
            }
            catch { }
        }
    }
}

using AmongUs.Data.Player;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using System;
using System.Collections.Generic;

namespace Amethyst.Anticheat;

internal static class AnticheatProtections
{
    internal static bool AntiCrashEnabled = true;
    internal static bool AntiKickEnabled = true;
    internal static bool BlockVotekicks = true;
    internal static bool BlockHostOnlyRpcExploit = true;
    internal static bool AntiOverloadEnabled = true;
    internal static bool BlockLargeGameMessages = true;
    internal static bool BlockInvalidGameDataMessages = true;
    internal static bool HardenedPacketUIntDeserializer = true;
    internal static bool BlockVotingCompleteOverload = true;
    internal static bool BlockServerTeleportsEnabled = true;
    internal static bool BlockUnauthorizedUpdatesEnabled = true;
    internal static bool BypassDisconnectPenaltyEnabled = true;
    internal static bool ForceDtlsEnabled = true;

    internal static bool GameFullyLoaded;

    [HarmonyLib.HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoStartGame))]
    private static class GameStartPatch
    {
        private static void Prefix()
        {
            GameFullyLoaded = false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(GameManager), nameof(GameManager.StartGame))]
    private static class GameLoadPatch
    {
        private static void Postfix()
        {
            GameFullyLoaded = true;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ReportDeadBody))]
    private static class AntiCrashPatch
    {
        private static bool Prefix(PlayerControl __instance)
        {
            if (!AntiCrashEnabled || GameFullyLoaded) return true;

            Anticheat.Flag(__instance, "lobby crash exploit", false);
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.HandleRpc))]
    private static class AntiKickVentPatch
    {
        private static bool Prefix(byte callId, MessageReader reader)
        {
            if (!AntiKickEnabled || !BlockHostOnlyRpcExploit || callId != (byte)RpcCalls.UpdateSystem) return true;

            int oldReadPosition = reader.Position;
            SystemTypes system = (SystemTypes)reader.ReadByte();
            PlayerControl player = reader.ReadNetObject<PlayerControl>();

            bool shouldBlock = system == SystemTypes.Ventilation && !AmongUsClient.Instance.AmHost;
            if (shouldBlock && player != null && player.Data != null)
            {
                Anticheat.Flag(player, "kick exploit", false);
            }

            reader.Position = oldReadPosition;
            return !shouldBlock;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(VoteBanSystem), nameof(VoteBanSystem.AddVote))]
    private static class VoteKickGuardPatch
    {
        private static void Postfix(VoteBanSystem __instance, int srcClient, int clientId)
        {
            if (!AntiKickEnabled || !BlockVotekicks) return;
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;
            if (clientId != AmongUsClient.Instance.ClientId) return;

            try { __instance.Votes[AmongUsClient.Instance.ClientId] = new Il2CppStructArray<int>(0); } catch { }
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(MessageReader), nameof(MessageReader.ReadPackedUInt32))]
    private static class HardenedReadPackedUIntPatch
    {
        private static bool Prefix(MessageReader __instance, ref uint __result)
        {
            if (!AntiOverloadEnabled || !HardenedPacketUIntDeserializer) return true;

            bool readMore = true;
            int shift = 0;
            uint output = 0;

            while (readMore)
            {
                if (__instance.BytesRemaining < 1) break;

                byte b = __instance.ReadByte();
                if (b >= 0x80)
                {
                    readMore = true;
                    b ^= 0x80;
                }
                else
                {
                    readMore = false;
                }

                output |= (uint)(b << shift);
                shift += 7;
            }

            __result = output;
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.HandleRpc))]
    private static class VotingCompleteOverloadPatch
    {
        private static bool Prefix(byte callId, MessageReader reader)
        {
            if (!AntiOverloadEnabled || !BlockVotingCompleteOverload || callId != (byte)RpcCalls.VotingComplete) return true;

            int oldReadPosition = reader.Position;
            int arrayLength = reader.ReadPackedInt32();

            if (arrayLength > 1024 || arrayLength > reader.BytesRemaining)
            {
                return false;
            }

            reader.Position = oldReadPosition;
            return true;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(CustomNetworkTransform), nameof(CustomNetworkTransform.HandleRpc))]
    private static class BlockServerTeleportsPatch
    {
        private static bool Prefix(CustomNetworkTransform __instance, byte callId)
        {
            if (!BlockServerTeleportsEnabled || callId != (byte)RpcCalls.SnapTo) return true;
            if (__instance.myPlayer != PlayerControl.LocalPlayer) return true;

            AmethystPlugin.Logger?.LogInfo("Received SnapTo RPC for our player, block server teleports is enabled.");
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.HandleRpc))]
    private static class BlockUnauthorizedUpdatesPatch
    {
        private static bool Prefix(byte callId)
        {
            if (!BlockUnauthorizedUpdatesEnabled) return true;
            if (AmongUsClient.Instance == null || AmongUsClient.Instance.AmHost) return true;

            return callId != (byte)RpcCalls.UpdateSystem && callId != (byte)RpcCalls.CloseDoorsOfType;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(PlayerBanData), nameof(PlayerBanData.BanMinutesLeft), HarmonyLib.MethodType.Getter)]
    private static class BypassDisconnectPenaltyPatch
    {
        private static bool Prefix(PlayerBanData __instance, ref int __result)
        {
            if (!BypassDisconnectPenaltyEnabled) return true;

            __instance.banPoints = 0.0f;
            __result = 0;
            return false;
        }
    }

    [HarmonyLib.HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.SetEndpoint))]
    private static class ForceDtlsPatch
    {
        private static void Prefix(ref bool dtls)
        {
            if (ForceDtlsEnabled) dtls = true;
        }
    }
}

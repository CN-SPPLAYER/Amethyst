using AmongUs.InnerNet.GameDataMessages;
using HarmonyLib;
using Hazel;
using InnerNet;

namespace Amethyst.Anticheat;

internal static class AnticheatGameDataPatch
{
    private const int MaxMessageLength = 1400;

    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HandleGameData))]
    private static class HandleGameDataPrefix
    {
        private static bool Prefix(InnerNetClient __instance, MessageReader parentReader)
        {
            if (AnticheatProtections.AntiOverloadEnabled
                && AnticheatProtections.BlockLargeGameMessages
                && parentReader.Length > MaxMessageLength)
            {
                parentReader.Recycle();
                return false;
            }

            try
            {
                while (parentReader.BytesRemaining > 0)
                {
                    MessageReader reader = parentReader.ReadMessageAsNewBuffer();
                    HandleInner(__instance, reader, ++__instance.msgNum);
                }
            }
            finally
            {
                parentReader.Recycle();
            }

            return false;
        }
    }

    private static void HandleInner(InnerNetClient client, MessageReader reader, int msgNum)
    {
        GameDataTypes type = (GameDataTypes)reader.Tag;

        if (AnticheatProtections.AntiOverloadEnabled
            && AnticheatProtections.BlockInvalidGameDataMessages
            && (type == GameDataTypes.Invalid || type == (GameDataTypes)3 || type > GameDataTypes.ReadyFlag))
        {
            reader.Recycle();
            return;
        }

        bool isValid = Anticheat.HandleGameData(type, reader);
        if (!isValid)
        {
            reader.Recycle();
            return;
        }

        client.StartCoroutine(client.HandleGameDataInner(reader, msgNum));
    }
}

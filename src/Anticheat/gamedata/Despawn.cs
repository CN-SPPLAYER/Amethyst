using AmongUs.InnerNet.GameDataMessages;
using Hazel;
using InnerNet;

namespace Amethyst.Anticheat.gamedata
{
	internal class Despawn : GameDataCheck
	{
		public override bool Validate(MessageReader reader)
		{
			uint netId = reader.ReadPackedUInt32();
			InnerNetObject netObject = AmongUsClient.Instance.FindObjectByNetId<InnerNetObject>(netId);
			if(netObject == null || netObject.SpawnId == (uint)SpawnType.NetworkedPlayerInfo) return true;

			
			if(AmongUsClient.Instance.AmHost)
			{
				Anticheat.Flag($"Received despawn for net object {(SpawnType)netObject.SpawnId} (net id: {netObject.NetId}) while host.");
				return false;
			}

			
			bool isVanilla = AnticheatHelpers.IsAnticheatPresent();
			if(isVanilla && netObject.AmOwner)
			{
				Anticheat.Flag($"Received despawn for net object {(SpawnType)netObject.SpawnId} (net id: {netObject.NetId}) which we own.");
				return false;
			}

			
			if(isVanilla && netObject.SpawnId != (uint)SpawnType.LobbyBehavior)
			{
				Anticheat.Flag($"Received despawn for unexpected net object {(SpawnType)netObject.SpawnId} (net id: {netObject.NetId}).");
				return false;
			}

			return true;
		}
	}
}
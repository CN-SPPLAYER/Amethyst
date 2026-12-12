using Hazel;

namespace Amethyst.Anticheat.rpc
{
	internal class SetName : RpcCheck
	{
		
		public readonly int MAX_NAME_LENGTH = 12;

		public override bool Validate(PlayerControl player, MessageReader reader)
		{
			
			if(!AnticheatHelpers.IsAnticheatPresent()) return true;

			uint netId = reader.ReadUInt32();
			string requestedName = reader.ReadString();

			if(netId != GetExpectedNetId(player))
			{
				Anticheat.Flag(player, $"SetName RPC sent for {requestedName} includes an invalid net id, received {netId}, expected {GetExpectedNetId(player)}.");
				return false;
			}

			if(requestedName.Length > MAX_NAME_LENGTH)
			{
				Anticheat.Flag(player, $"{requestedName} tried setting their name to something too long ({requestedName.Length}).");
				return false;
			}

			if(requestedName.Contains('<'))
			{
				Anticheat.Flag(player, $"{requestedName} requested a name with invalid characters.");
				return false;
			}

			return true;
		}

		private uint GetExpectedNetId(PlayerControl player)
		{
			
			
			
			return AnticheatHelpers.IsAnticheatPresent() ? player.NetId : player.Data.NetId;
		}
		public override bool IsHostOnly()
		{
			return !AnticheatHelpers.IsAnticheatPresent();
		}
	}
}
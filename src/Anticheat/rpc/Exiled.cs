using Hazel;

namespace Amethyst.Anticheat.rpc
{
	internal class Exiled : RpcCheck
	{
		public override bool Validate(PlayerControl player, MessageReader reader)
		{
			
			Anticheat.Flag(player, $"{player.Data.PlayerName} sent an invalid Exiled RPC.");
			return false;
		}
	}
}
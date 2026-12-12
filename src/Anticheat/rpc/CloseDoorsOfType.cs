using Hazel;
using System;

namespace Amethyst.Anticheat.rpc
{
	internal class CloseDoorsOfType : RpcCheck
	{
		
		public override bool Validate(PlayerControl player, MessageReader reader)
		{
			
			
			if(GameManager.Instance.IsHideAndSeek())
			{
				Anticheat.Flag("Someone attempted to close doors while in Hide and Seek.");
				return false;
			}

			return true;
		}
		public override Type GetExpectedNetObject()
		{
			return typeof(ShipStatus);
		}
	}
}
using AmongUs.InnerNet.GameDataMessages;
using Hazel;

namespace Amethyst.Anticheat
{
	internal abstract class GameDataCheck : ICheck
	{
		public bool Enabled { get; set; } = true;

		public virtual bool Validate(MessageReader reader)
		{
			return true;
		}
	}
}
using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class NearbyCharacter
{
	public long PlayerId;
	public bool Connected;
	public Position Position = new Position();
}

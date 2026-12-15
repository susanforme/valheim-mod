using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class Member
{
	public long PlayerId;
	public string Name = "";
	public bool Connected;
	public bool Present;
	public bool Dead;
	public bool Ready;
	public long RespawnAtMs;
	public long DeathSerial;
	public Position DeathPosition;
	public Position ReturnPosition = new Position();
	public List<string> RewardClaims = new List<string>();
}

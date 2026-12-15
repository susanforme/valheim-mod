using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class GateState
{
	public string Id = "";
	public string GuardianNetworkId = "";
	public string RunId = "";
	public Position Position = new Position();
	public bool Unlocked;
	public bool GuardianAlive;
	public int GuardianGeneration;
	public long RecallAvailableAtMs;
	public long GuardianSpawnAtMs;
	public List<string> IssuedGuardianDeaths = new List<string>();
	public List<KeyGrant> KeyGrants = new List<KeyGrant>();
}

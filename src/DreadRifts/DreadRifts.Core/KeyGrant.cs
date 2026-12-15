using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class KeyGrant
{
	public string Id = "";
	public string GateId = "";
	public string DropNetworkId = "";
	public long CountedPlayerId;
	public int GuardianGeneration;
	public bool SpawnConfirmed;
}
